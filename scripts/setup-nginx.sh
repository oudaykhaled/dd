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
    
    # Obtain Let's Encrypt certificate using certbot
    echo "Obtaining Let's Encrypt certificates..."
    sudo certbot --nginx -d digitaldefender.army -d www.digitaldefender.army --non-interactive --agree-tos --email your-email@example.com
fi

# Ensure proper permissions for certificate files
sudo chmod -R 755 /etc/letsencrypt
sudo chmod -R 644 /etc/letsencrypt/live/digitaldefender.army/fullchain.pem
sudo chmod -R 640 /etc/letsencrypt/live/digitaldefender.army/privkey.pem

# Start or restart Nginx
echo "Starting Nginx..."
sudo systemctl enable nginx
sudo systemctl restart nginx

# Setup auto-renewal of Let's Encrypt certificates
echo "Setting up automatic certificate renewal..."
(crontab -l 2>/dev/null; echo "0 3 * * * /usr/bin/certbot renew --quiet && sudo systemctl reload nginx") | crontab -

echo "Nginx setup complete! SSL termination is now handled by Nginx." 