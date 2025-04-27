#!/bin/bash

# This is the final fix script that addresses the most likely root cause:
# The EC2 instance is in a private subnet without proper NAT configuration

EC2_HOST="ec2-user@ec2-13-60-121-217.eu-north-1.compute.amazonaws.com"
SSH_KEY="/Users/oudaykhaled/Downloads/dd2Key.pem"
REGION="eu-north-1"
INSTANCE_ID="i-0dfd170a037575207"

echo "====================================================="
echo "FINAL FIX FOR EC2 CONNECTIVITY ISSUES"
echo "====================================================="

# Create the fix script to run on the EC2 instance
cat > ec2-fix.sh << 'EOF'
#!/bin/bash

# Get the instance metadata
INSTANCE_ID=$(curl -s http://169.254.169.254/latest/meta-data/instance-id)
PRIVATE_IP=$(curl -s http://169.254.169.254/latest/meta-data/local-ipv4)
MAC=$(curl -s http://169.254.169.254/latest/meta-data/mac)
SUBNET_ID=$(curl -s http://169.254.169.254/latest/meta-data/network/interfaces/macs/$MAC/subnet-id)
VPC_ID=$(curl -s http://169.254.169.254/latest/meta-data/network/interfaces/macs/$MAC/vpc-id)

echo "Instance ID: $INSTANCE_ID"
echo "Private IP: $PRIVATE_IP"
echo "Subnet ID: $SUBNET_ID"
echo "VPC ID: $VPC_ID"

# Apply simplest possible Nginx configuration
echo "Creating simplified Nginx config..."
cat > /tmp/simple.conf << 'NGINX'
user nginx;
worker_processes 1;
error_log /var/log/nginx/error.log warn;
pid /var/run/nginx.pid;

events {
    worker_connections 1024;
}

http {
    include /etc/nginx/mime.types;
    default_type application/octet-stream;
    sendfile on;
    keepalive_timeout 65;

    server {
        listen 80 default_server;
        server_name _;
        
        # Test endpoint that will work even if container is down
        location = /server-test {
            add_header Content-Type text/plain;
            return 200 "Server is responding. Timestamp: $time_iso8601";
        }
        
        # Direct all traffic to the Docker container
        location / {
            proxy_pass http://localhost:8080;
            proxy_http_version 1.1;
            proxy_set_header Host $host;
            proxy_set_header X-Real-IP $remote_addr;
            proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
            proxy_set_header X-Forwarded-Proto $scheme;
            
            # Increase timeouts
            proxy_connect_timeout 120s;
            proxy_read_timeout 120s;
            proxy_send_timeout 120s;
            
            # Enhanced debugging
            proxy_intercept_errors off;
            proxy_redirect off;
            proxy_buffering off;
            
            # Detailed logging
            access_log /var/log/nginx/app_access.log;
            error_log /var/log/nginx/app_error.log debug;
        }
    }
}
NGINX

# Apply the configuration
sudo cp /tmp/simple.conf /etc/nginx/nginx.conf
sudo nginx -t && sudo systemctl restart nginx

# Restart Docker containers with proper network mode
echo "Restarting containers with host network mode..."
cd ~/project

# Create a new docker-compose.override.yml file
cat > docker-compose.override.yml << 'OVERRIDE'
version: '3.4'

services:
  dd-frontend:
    network_mode: "host"
    extra_hosts:
      - "host.docker.internal:host-gateway"
OVERRIDE

# Restart containers
sudo docker-compose down
sudo docker-compose up -d

# Ensure iptables is cleared
sudo iptables -F
sudo iptables -P INPUT ACCEPT
sudo iptables -P FORWARD ACCEPT
sudo iptables -P OUTPUT ACCEPT

# Explicitly open required ports
sudo iptables -A INPUT -p tcp --dport 80 -j ACCEPT
sudo iptables -A INPUT -p tcp --dport 443 -j ACCEPT
sudo iptables -A INPUT -p tcp --dport 8080 -j ACCEPT

# Create a simple test HTML file
echo "<html><body><h1>Test Page</h1><p>This test page confirms your server is accessible - $(date)</p></body></html>" | sudo tee /var/www/html/test.html
EOF

# Copy the script to the EC2 instance
echo "Copying fix script to EC2 instance..."
chmod +x ec2-fix.sh
scp -i "$SSH_KEY" ec2-fix.sh $EC2_HOST:/tmp/

# Execute the script on the EC2 instance
echo "Running fix script on EC2 instance..."
ssh -i "$SSH_KEY" $EC2_HOST "chmod +x /tmp/ec2-fix.sh && sudo /tmp/ec2-fix.sh"

# Local function to check DNS status
check_dns() {
  echo "Checking DNS resolution for electronicbeez.com..."
  host electronicbeez.com
  
  RESOLVED_IP=$(host electronicbeez.com | grep "has address" | awk '{print $4}')
  if [ "$RESOLVED_IP" = "13.60.121.217" ]; then
    echo "✅ DNS resolves to correct IP address: $RESOLVED_IP"
  else
    echo "⚠️ WARNING: DNS resolves to $RESOLVED_IP, expected 13.60.121.217"
    echo "Consider updating your DNS records"
  fi
}

# Create an AWS CLI command to make the instance public
echo
echo "====================================================="
echo "ADDITIONAL AWS VPC FIXES"
echo "====================================================="

# Run these from your local machine with AWS CLI configured
echo "# 1. Get your subnet and VPC details"
echo "SUBNET_ID=\$(aws ec2 describe-instances --instance-ids $INSTANCE_ID --region $REGION --query 'Reservations[0].Instances[0].SubnetId' --output text)"
echo "VPC_ID=\$(aws ec2 describe-instances --instance-ids $INSTANCE_ID --region $REGION --query 'Reservations[0].Instances[0].VpcId' --output text)"
echo "echo \"Subnet ID: \$SUBNET_ID, VPC ID: \$VPC_ID\""
echo
echo "# 2. Ensure subnet is a public subnet"
echo "aws ec2 modify-subnet-attribute --subnet-id \$SUBNET_ID --map-public-ip-on-launch --region $REGION"
echo
echo "# 3. Create an Internet Gateway if needed"
echo "IGW_ID=\$(aws ec2 create-internet-gateway --region $REGION --query 'InternetGateway.InternetGatewayId' --output text)"
echo "echo \"Created Internet Gateway: \$IGW_ID\""
echo
echo "# 4. Attach Internet Gateway to VPC"
echo "aws ec2 attach-internet-gateway --internet-gateway-id \$IGW_ID --vpc-id \$VPC_ID --region $REGION"
echo
echo "# 5. Get the route table for the subnet"
echo "ROUTE_TABLE_ID=\$(aws ec2 describe-route-tables --filters \"Name=association.subnet-id,Values=\$SUBNET_ID\" --region $REGION --query 'RouteTables[0].RouteTableId' --output text)"
echo "echo \"Route Table ID: \$ROUTE_TABLE_ID\""
echo
echo "# 6. Add route to Internet Gateway"
echo "aws ec2 create-route --route-table-id \$ROUTE_TABLE_ID --destination-cidr-block 0.0.0.0/0 --gateway-id \$IGW_ID --region $REGION"
echo
echo "# 7. Allocate an Elastic IP"
echo "ALLOCATION_ID=\$(aws ec2 allocate-address --domain vpc --region $REGION --query 'AllocationId' --output text)"
echo "echo \"Allocated Elastic IP with ID: \$ALLOCATION_ID\""
echo
echo "# 8. Associate Elastic IP with instance"
echo "aws ec2 associate-address --instance-id $INSTANCE_ID --allocation-id \$ALLOCATION_ID --region $REGION"
echo
echo "# 9. Stop and start instance to apply network changes"
echo "aws ec2 stop-instances --instance-ids $INSTANCE_ID --region $REGION"
echo "aws ec2 wait instance-stopped --instance-ids $INSTANCE_ID --region $REGION"
echo "aws ec2 start-instances --instance-ids $INSTANCE_ID --region $REGION"
echo "aws ec2 wait instance-running --instance-ids $INSTANCE_ID --region $REGION"

# Test connectivity
echo
echo "====================================================="
echo "TESTING CONNECTIVITY"
echo "====================================================="
check_dns

echo
echo "Testing connection to server-test endpoint:"
curl -v http://13.60.121.217/server-test || echo "Server test failed"

echo
echo "Testing connection to main application:"
curl -I http://13.60.121.217/ || echo "Application test failed"

echo
echo "====================================================="
echo "FINAL RECOMMENDATIONS"
echo "====================================================="
echo "1. Check AWS Console to verify your EC2 instance is in a PUBLIC subnet"
echo "2. Ensure there's an Internet Gateway attached to your VPC"
echo "3. Verify route tables have a route to the Internet Gateway (0.0.0.0/0 -> igw-xxx)"
echo "4. Consider using Elastic IP for a stable public IP address"
echo "5. If problems persist, consider creating a new EC2 instance in the default VPC"
echo "   which typically has public subnets with internet access configured correctly"
echo "=====================================================" 