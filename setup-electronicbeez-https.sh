#!/bin/bash

# Script to set up HTTPS for electronicbeez.com on DD2 EC2 instance
DOMAIN="electronicbeez.com"
EC2_INSTANCE_ID="i-0dfd170a037575207"
IP_ADDRESS="13.60.121.217"
EC2_HOST="ec2-user@ec2-13-60-121-217.eu-north-1.compute.amazonaws.com"
SSH_KEY="/Users/oudaykhaled/Downloads/dd2Key.pem"
EMAIL="admin@$DOMAIN"  # Change to your real email

echo "====================================================="
echo "SETTING UP HTTPS FOR $DOMAIN ON EC2 INSTANCE $EC2_INSTANCE_ID"
echo "====================================================="
echo "Target IP: $IP_ADDRESS"
echo "EC2 Host: $EC2_HOST"
echo

# Check DNS propagation before proceeding
echo "Verifying DNS propagation..."
RESOLVED_IP=$(dig +short A $DOMAIN)
if [ "$RESOLVED_IP" != "$IP_ADDRESS" ]; then
    echo "ERROR: DNS has not properly propagated yet."
    echo "Expected IP: $IP_ADDRESS"
    echo "Resolved IP: $RESOLVED_IP"
    echo "Please wait longer for DNS propagation or check your DNS settings."
    exit 1
fi
echo "DNS propagation confirmed: $DOMAIN resolves to $IP_ADDRESS"

# Create a setup script to be executed on the EC2 instance
cat > setup-https-on-ec2.sh << EOF
#!/bin/bash

# Ensure Nginx is running
echo "Checking Nginx status..."
sudo systemctl status nginx || sudo systemctl start nginx

# Check existing configuration
echo "Checking existing configuration..."
if [ ! -f "/etc/nginx/conf.d/$DOMAIN.conf" ]; then
    echo "Creating Nginx configuration for $DOMAIN..."
    cat > /tmp/$DOMAIN.conf << 'NGINX'
server {
    listen 80;
    listen [::]:80;
    
    server_name $DOMAIN www.$DOMAIN;
    
    location / {
        proxy_pass http://127.0.0.1:8080;
        proxy_http_version 1.1;
        proxy_set_header Host \$host;
        proxy_set_header X-Real-IP \$remote_addr;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto \$scheme;
        proxy_set_header Upgrade \$http_upgrade;
        proxy_set_header Connection "upgrade";
        proxy_connect_timeout 300;
        proxy_send_timeout 300;
        proxy_read_timeout 300;
        proxy_buffers 16 32k;
        proxy_buffer_size 64k;
    }
}
NGINX
    sudo cp /tmp/$DOMAIN.conf /etc/nginx/conf.d/
    
    # Test and reload Nginx
    echo "Testing Nginx configuration..."
    sudo nginx -t
    if [ \$? -eq 0 ]; then
        echo "Nginx configuration test passed"
        sudo systemctl reload nginx
    else
        echo "Nginx configuration test failed"
        exit 1
    fi
else
    echo "Nginx config for $DOMAIN already exists"
fi

# Verify that Certbot is installed
if ! command -v certbot &> /dev/null; then
    echo "Installing Certbot..."
    sudo yum install -y certbot python3-certbot-nginx
fi

# Create a test file to verify web server access
echo "Creating test file..."
sudo mkdir -p /usr/share/nginx/html/.well-known/acme-challenge/
echo "Test file for $DOMAIN" | sudo tee /usr/share/nginx/html/.well-known/acme-challenge/test.txt > /dev/null

# Check if we can access the test file
echo "Testing web server access..."
curl -s http://$DOMAIN/.well-known/acme-challenge/test.txt
if [ \$? -ne 0 ]; then
    echo "WARNING: Cannot access test file. There may be connectivity issues."
    echo "Proceeding anyway..."
fi

# Run Certbot to obtain SSL certificate
echo "Obtaining SSL certificate for $DOMAIN and www.$DOMAIN..."
sudo certbot --nginx -d $DOMAIN -d www.$DOMAIN --non-interactive --agree-tos --email $EMAIL --redirect

# Check if certificate was issued
if sudo ls -la /etc/letsencrypt/live/$DOMAIN/ &> /dev/null; then
    echo "SSL certificate successfully issued for $DOMAIN!"
    
    # Verify HTTPS is working
    echo "Testing HTTPS configuration..."
    curl -k -s -o /dev/null -w "%{http_code}" https://$DOMAIN/
    if [ \$? -eq 0 ]; then
        echo "HTTPS is working properly!"
    else
        echo "WARNING: HTTPS test failed. Please check Nginx configuration."
    fi
else
    echo "ERROR: Failed to obtain SSL certificate for $DOMAIN."
    echo "Check /var/log/letsencrypt/letsencrypt.log for details."
fi

# Set up automatic renewal
echo "Setting up automatic certificate renewal..."
sudo systemctl status certbot-renew.timer &> /dev/null || sudo systemctl enable --now certbot-renew.timer

echo "HTTPS setup for $DOMAIN is complete!"
EOF

# Make the script executable
chmod +x setup-https-on-ec2.sh

echo "Copying setup script to EC2 instance..."
scp -i "$SSH_KEY" setup-https-on-ec2.sh $EC2_HOST:/tmp/

echo "Running setup script on EC2 instance..."
ssh -i "$SSH_KEY" $EC2_HOST "chmod +x /tmp/setup-https-on-ec2.sh && /tmp/setup-https-on-ec2.sh"

echo
echo "====================================================="
echo "HTTPS SETUP PROCESS COMPLETED FOR $DOMAIN"
echo "====================================================="
echo "You can now access your website at:"
echo "   https://$DOMAIN"
echo "   https://www.$DOMAIN"
echo
echo "To verify the SSL certificate, visit:"
echo "   https://www.ssllabs.com/ssltest/analyze.html?d=$DOMAIN"
echo "=====================================================" 