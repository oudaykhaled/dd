#!/bin/bash

# Exit on errors
set -e

echo "============================================================"
echo "Digital Defender Server - Comprehensive Diagnosis & Fix Tool"
echo "Date: $(date)"
echo "============================================================"

# Function to print section headers
section() {
    echo
    echo "===== $1 ====="
}

# Function to check if a command exists
command_exists() {
    command -v "$1" >/dev/null 2>&1
}

section "System Information"
echo "Hostname: $(hostname)"
echo "Kernel: $(uname -r)"
echo "Public IP: $(curl -s http://169.254.169.254/latest/meta-data/public-ipv4)"

section "Step 1: Checking Docker Status"
if command_exists docker; then
    echo "Docker is installed: $(docker --version)"
    echo "Docker containers:"
    docker ps -a
else
    echo "Docker is not installed. Installing..."
    sudo yum update -y
    sudo yum install -y docker
    sudo systemctl enable docker
    sudo systemctl start docker
    sudo usermod -aG docker ec2-user
    echo "Docker installed successfully."
fi

section "Step 2: Checking Docker Compose"
if command_exists docker-compose; then
    echo "Docker Compose is installed: $(docker-compose --version)"
else
    echo "Docker Compose is not installed. Installing..."
    sudo curl -L "https://github.com/docker/compose/releases/download/v2.20.3/docker-compose-$(uname -s)-$(uname -m)" -o /usr/local/bin/docker-compose
    sudo chmod +x /usr/local/bin/docker-compose
    sudo ln -sf /usr/local/bin/docker-compose /usr/bin/docker-compose
    echo "Docker Compose installed successfully."
fi

section "Step 3: Checking Nginx"
if command_exists nginx; then
    echo "Nginx is installed: $(nginx -v 2>&1)"
    if systemctl is-active --quiet nginx; then
        echo "Nginx is running"
    else
        echo "Nginx is installed but not running. Starting..."
        sudo systemctl start nginx
    fi
else
    echo "Nginx is not installed. Installing..."
    sudo amazon-linux-extras install nginx1 -y || sudo yum install nginx -y
    sudo systemctl enable nginx
    sudo systemctl start nginx
    echo "Nginx installed successfully."
fi

section "Step 4: Checking Let's Encrypt Certificates"
if [ -d "/etc/letsencrypt/live/digitaldefender.army" ]; then
    echo "Let's Encrypt certificates exist"
    ls -la /etc/letsencrypt/live/digitaldefender.army
    echo "Certificate validity:"
    sudo openssl x509 -in /etc/letsencrypt/live/digitaldefender.army/fullchain.pem -text -noout | grep -A 2 "Validity" || echo "Could not read certificate"
else
    echo "Let's Encrypt certificates don't exist. Setting up..."
    # Install certbot if needed
    if ! command_exists certbot; then
        sudo amazon-linux-extras install epel -y || sudo yum install epel-release -y
        sudo yum install certbot -y
    fi
    
    echo "Stopping any services using port 80..."
    sudo fuser -k 80/tcp || true
    sudo systemctl stop nginx || true
    
    echo "Obtaining certificates..."
    sudo certbot certonly --standalone -d digitaldefender.army -d www.digitaldefender.army --non-interactive --agree-tos --email admin@digitaldefender.army || echo "Certificate creation failed but continuing with fixes"
fi

section "Step 5: Fixing Certificate Permissions"
if [ -d "/etc/letsencrypt/live/digitaldefender.army" ]; then
    echo "Setting proper permissions for certificates..."
    sudo chmod -R 755 /etc/letsencrypt
    sudo find /etc/letsencrypt -type d -exec chmod 755 {} \;
    
    # Create Nginx group if it doesn't exist
    getent group nginx || sudo groupadd nginx
    
    # Make sure certificate files have the right permissions
    sudo chmod 755 /etc/letsencrypt/archive || true
    sudo chmod 755 /etc/letsencrypt/live || true
    sudo find /etc/letsencrypt/archive/digitaldefender.army -name "*.pem" -exec chmod 644 {} \; || true
    sudo find /etc/letsencrypt/archive/digitaldefender.army -name "privkey*.pem" -exec chmod 640 {} \; || true
    
    # Make sure Nginx can read the certificates
    sudo chown -R root:nginx /etc/letsencrypt/live || true
    sudo chown -R root:nginx /etc/letsencrypt/archive || true
    
    echo "Certificate permissions fixed."
else
    echo "Certificate directory doesn't exist yet. Continuing..."
fi

section "Step 6: Creating/Updating Nginx Configuration"
echo "Creating Nginx config directory..."
sudo mkdir -p /etc/nginx/conf.d/

# Backup existing config if it exists
if [ -f "/etc/nginx/conf.d/digitaldefender.conf" ]; then
    sudo cp /etc/nginx/conf.d/digitaldefender.conf /etc/nginx/conf.d/digitaldefender.conf.backup.$(date +%s)
fi

echo "Creating new Nginx configuration..."
sudo tee /etc/nginx/conf.d/digitaldefender.conf > /dev/null << 'EOF'
server {
    listen 80;
    server_name digitaldefender.army www.digitaldefender.army;
    
    # Redirect all HTTP requests to HTTPS
    location / {
        return 301 https://$host$request_uri;
    }
}

server {
    listen 443 ssl;
    server_name digitaldefender.army www.digitaldefender.army;
    
    # Docker DNS resolver (critical for container name resolution)
    resolver 127.0.0.11 valid=30s;

    # SSL configuration
    ssl_certificate /etc/letsencrypt/live/digitaldefender.army/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/digitaldefender.army/privkey.pem;
    ssl_protocols TLSv1.2 TLSv1.3;
    ssl_prefer_server_ciphers on;
    ssl_ciphers 'ECDHE-ECDSA-AES128-GCM-SHA256:ECDHE-RSA-AES128-GCM-SHA256:ECDHE-ECDSA-AES256-GCM-SHA384:ECDHE-RSA-AES256-GCM-SHA384';
    ssl_session_timeout 1d;
    ssl_session_cache shared:SSL:50m;
    
    # OCSP Stapling
    ssl_stapling on;
    ssl_stapling_verify on;
    
    # Security headers
    add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;
    add_header X-Content-Type-Options nosniff;
    add_header X-Frame-Options SAMEORIGIN;
    add_header X-XSS-Protection "1; mode=block";

    # Proxy settings
    location / {
        # Use Docker container name instead of localhost
        set $upstream dd-frontend;
        proxy_pass http://$upstream:80;
        
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header X-Forwarded-Host $host;
        
        # WebSocket support
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection "upgrade";
        
        # Extended timeout settings
        proxy_connect_timeout 300;
        proxy_send_timeout 300;
        proxy_read_timeout 300;
        
        # Buffer settings for large responses
        proxy_buffers 16 32k;
        proxy_buffer_size 64k;
    }
    
    # Simple health check endpoint
    location /nginx-health {
        access_log off;
        return 200 "Nginx is healthy\n";
    }
}
EOF

echo "Testing Nginx configuration..."
sudo nginx -t || { echo "Nginx configuration failed. See errors above."; exit 1; }

# Set up auto-renewal for certificates
echo "Setting up certificate auto-renewal..."
echo "0 3 * * * root certbot renew --quiet && systemctl reload nginx" | sudo tee /etc/cron.d/certbot-renew > /dev/null

section "Step 7: Docker Network Configuration"
# Add nginx to docker group
echo "Adding nginx user to docker group..."
sudo usermod -aG docker nginx || true

# Create shared Docker network if it doesn't exist
echo "Setting up Docker network..."
docker network create shared_network || echo "Network already exists"

# Check if docker-compose.yml and override files exist
if [ ! -f "docker-compose.yml" ] || [ ! -f "docker-compose.override.yml" ]; then
    echo "Creating Docker Compose files..."
    
    # Create docker-compose.yml
    cat > docker-compose.yml << 'EOF'
version: '3.0'

services:
  dd-frontend:
    image: digital-defender/frontend:latest
    container_name: dd-frontend  
    build: 
      context: ./
      dockerfile: Dockerfile
    ports:
      - 80:80
    depends_on:
      - dd-mongodb
    environment:
        - ConnectionStrings__DigitalDefenderDBContext=mongodb://root:admin@dd-mongodb:27017/digitaldefender?authSource=admin&authMechanism=SCRAM-SHA-256
        - ASPNETCORE_ENVIRONMENT=Production
        - ASPNETCORE_URLS=http://+:80
        - ASPNETCORE_FORWARDED_HEADERS_ENABLED=true
    networks:
      - shared_network
            
  dd-mongodb:
    image: mongo:7.0-jammy
    container_name: dd-mongodb   
    environment:
      MONGO_INITDB_ROOT_USERNAME: root
      MONGO_INITDB_ROOT_PASSWORD: admin
    ports:
      - 27020:27017    
    volumes:
      - mongo7_data_7.0-jammy:/data/db
    networks:
      - shared_network

volumes:
  mongo7_data_7.0-jammy:
  keys_data:
networks:
    shared_network:
        name: shared_network
        external: true
EOF

    # Create docker-compose.override.yml
    cat > docker-compose.override.yml << 'EOF'
version: '3.0'

services:
  dd-frontend:
    volumes:
      - /home/ec2-user/app_storage/wwwroot:/app/wwwroot
EOF
fi

section "Step 8: Restarting Services"
echo "Restarting Nginx..."
sudo systemctl restart nginx

echo "Checking Docker containers..."
if docker ps | grep -q dd-frontend; then
    echo "Container dd-frontend is already running. Restarting..."
    docker restart dd-frontend
else
    echo "No running containers found. Starting docker-compose..."
    
    # Check if we need to build images first
    if ! docker images | grep -q "digital-defender/frontend"; then
        echo "No images found, need to build first."
        if [ -f "project.tar.gz" ]; then
            echo "Found project.tar.gz. Extracting..."
            tar -xzf project.tar.gz
        fi
        
        echo "Building Docker images..."
        cd /home/ec2-user/project || cd /home/ec2-user
        docker-compose -p digital-defender build
    fi
    
    echo "Starting Docker containers..."
    cd /home/ec2-user/project || cd /home/ec2-user
    docker-compose -p digital-defender up -d
fi

section "Step 9: Diagnostic Tests"
echo "Testing port 80 access..."
curl -v http://localhost:80/health || echo "Port 80 test failed"

echo "Testing Nginx HTTP to HTTPS redirect..."
curl -v -L -I http://localhost/ || echo "HTTP redirect test failed"

echo "Testing HTTPS through Nginx..."
curl -vk https://localhost/ || echo "HTTPS test failed"

echo "Checking Docker network..."
docker network inspect shared_network

section "Step 10: Final Status"
echo "Nginx status:"
systemctl status nginx --no-pager

echo "Docker containers:"
docker ps

echo "Docker logs for dd-frontend (last 10 lines):"
docker logs dd-frontend --tail 10

echo "Nginx error logs (last 10 lines):"
tail -n 10 /var/log/nginx/error.log || echo "No Nginx error logs found"

section "Complete"
echo "Diagnosis and fix process complete."
echo "If issues persist, check Nginx error logs and Docker container logs for details." 