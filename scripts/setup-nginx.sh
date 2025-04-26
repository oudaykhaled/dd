#!/bin/bash

# Exit on error
set -e

echo "Setting up Nginx as SSL termination proxy for Digital Defender..."

# Install Nginx if not already installed
if ! command -v nginx &> /dev/null; then
    echo "Installing Nginx..."
    sudo amazon-linux-extras install nginx1 -y || sudo yum install nginx -y
fi

# Create Nginx configuration directory if it doesn't exist
sudo mkdir -p /etc/nginx/conf.d/

# Copy our Nginx configuration
echo "Configuring Nginx for Digital Defender..."
sudo cp nginx/digitaldefender.conf /etc/nginx/conf.d/

# Ensure Nginx user can access Docker network
echo "Configuring Nginx to access Docker network..."
# Add Nginx to the docker group if necessary
sudo usermod -aG docker nginx 2>/dev/null || true

# Ensure Docker network is accessible to Nginx
# Add Docker network bridge interface to Nginx config
echo "Configuring Docker network resolution..."
if ! grep -q "resolver" /etc/nginx/conf.d/digitaldefender.conf; then
    # Add resolver to use Docker's DNS (127.0.0.11)
    sudo sed -i '/server {/a \    resolver 127.0.0.11 valid=30s;' /etc/nginx/conf.d/digitaldefender.conf
fi

# Verify the Nginx configuration
echo "Verifying Nginx configuration..."
sudo nginx -t

# Check if Let's Encrypt certificates exist
if [ ! -d "/etc/letsencrypt/live/digitaldefender.army" ]; then
    echo "Let's Encrypt certificates not found. Installing certbot..."
    
    # Install certbot if not already installed
    if ! command -v certbot &> /dev/null; then
        sudo amazon-linux-extras install epel -y || sudo yum install epel-release -y
        sudo yum install certbot python3-certbot-nginx -y
    fi
    
    # Stop Nginx temporarily to free up port 80
    sudo systemctl stop nginx || true
    
    # Obtain Let's Encrypt certificate using certbot
    echo "Obtaining Let's Encrypt certificates..."
    sudo certbot certonly --standalone -d digitaldefender.army -d www.digitaldefender.army --non-interactive --agree-tos --email admin@digitaldefender.army
fi

# Ensure proper permissions for certificate files and directories
echo "Setting proper permissions for Let's Encrypt certificates..."
sudo chmod -R 755 /etc/letsencrypt
sudo find /etc/letsencrypt -type d -exec chmod 755 {} \;

# Make sure certificate files have the right permissions
if [ -d "/etc/letsencrypt/live/digitaldefender.army" ]; then
    sudo chmod 755 /etc/letsencrypt/archive
    sudo chmod 755 /etc/letsencrypt/live
    sudo chmod -R 644 /etc/letsencrypt/archive/digitaldefender.army/*.pem || true
    sudo chmod 640 /etc/letsencrypt/archive/digitaldefender.army/privkey*.pem || true
fi

# Make sure Nginx can read the certificates
sudo chown -R root:nginx /etc/letsencrypt/live
sudo chown -R root:nginx /etc/letsencrypt/archive

# Start or restart Nginx
echo "Starting Nginx..."
sudo systemctl enable nginx
sudo systemctl restart nginx

# Setup auto-renewal of Let's Encrypt certificates
echo "Setting up automatic certificate renewal..."
echo "0 3 * * * /usr/bin/certbot renew --quiet && sudo systemctl reload nginx" | sudo tee /etc/cron.d/certbot-renew

echo "Nginx setup complete! SSL termination is now handled by Nginx." 