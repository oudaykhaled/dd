#!/bin/bash

# Exit on error
set -e

echo "=== Applying Nginx fixes for Digital Defender ==="

# Create backup of current config
echo "Creating backup of current Nginx config..."
sudo cp /etc/nginx/conf.d/digitaldefender.conf /etc/nginx/conf.d/digitaldefender.conf.backup

# Update Nginx config to use Docker container name instead of localhost
echo "Updating proxy_pass to use Docker container name..."
sudo sed -i 's|proxy_pass http://localhost:80;|proxy_pass http://dd-frontend:80;|g' /etc/nginx/conf.d/digitaldefender.conf

# Add DNS resolver for Docker networks if not already present
echo "Adding Docker DNS resolver if needed..."
if ! grep -q "resolver" /etc/nginx/conf.d/digitaldefender.conf; then
    sudo sed -i '/server {/a \    resolver 127.0.0.11 valid=30s;' /etc/nginx/conf.d/digitaldefender.conf
fi

# Increase timeouts
echo "Increasing proxy timeouts..."
sudo sed -i 's|proxy_connect_timeout 90;|proxy_connect_timeout 300;|g' /etc/nginx/conf.d/digitaldefender.conf
sudo sed -i 's|proxy_send_timeout 90;|proxy_send_timeout 300;|g' /etc/nginx/conf.d/digitaldefender.conf
sudo sed -i 's|proxy_read_timeout 90;|proxy_read_timeout 300;|g' /etc/nginx/conf.d/digitaldefender.conf

# Make sure Nginx can access certificates
echo "Fixing certificate permissions..."
sudo chown -R root:nginx /etc/letsencrypt/live || true
sudo chown -R root:nginx /etc/letsencrypt/archive || true

# Add nginx to docker group
echo "Adding nginx user to docker group..."
sudo usermod -aG docker nginx || true

# Test if Nginx config is valid
echo "Testing Nginx configuration..."
sudo nginx -t

# Restart Nginx
echo "Restarting Nginx..."
sudo systemctl restart nginx

# Verify Docker containers are running
echo "Checking Docker container status..."
sudo docker ps

# Test connection from Nginx to Docker container
echo "Testing connection from Nginx to container..."
sudo docker exec -it dd-frontend curl -v http://localhost:80/health || echo "Cannot test container health directly"

echo "Testing Nginx HTTP to HTTPS redirect..."
curl -v -L http://localhost/ | head -n 20

echo "Testing HTTPS through Nginx..."
curl -vk https://localhost/ | head -n 20

echo "=== Nginx fixes applied ===" 