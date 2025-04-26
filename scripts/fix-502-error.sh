#!/bin/bash

# Exit on errors
set -e

echo "========== Digital Defender 502 Error Fix =========="
echo "Running Quick Fixes for 502 Bad Gateway Error"
echo "Date: $(date)"
echo "==================================================="

# Make a backup of Nginx config
NGINX_CONF="/etc/nginx/conf.d/digitaldefender.conf"
if [ -f "$NGINX_CONF" ]; then
    echo "Backing up Nginx config..."
    sudo cp "$NGINX_CONF" "${NGINX_CONF}.backup"
    
    # Update the Nginx config to use Docker networking
    echo "Fixing Nginx configuration..."
    
    # 1. Add Docker DNS resolver if not present
    if ! grep -q "resolver 127.0.0.11" "$NGINX_CONF"; then
        echo "Adding Docker DNS resolver..."
        sudo sed -i '/server {/a \    resolver 127.0.0.11 valid=30s;' "$NGINX_CONF"
    fi
    
    # 2. Fix the proxy_pass to use Docker container name
    echo "Updating proxy_pass to use Docker container name..."
    if grep -q "proxy_pass http://localhost:80" "$NGINX_CONF"; then
        sudo sed -i 's|proxy_pass http://localhost:80|proxy_pass http://dd-frontend:80|g' "$NGINX_CONF"
    fi
    
    # 3. Alternative approach with variable for DNS resolution
    echo "Adding variable-based proxy_pass for better DNS resolution..."
    if ! grep -q "set \$upstream dd-frontend" "$NGINX_CONF"; then
        sudo sed -i '/location \/ {/a \        set $upstream dd-frontend;\n        proxy_pass http://$upstream:80;' "$NGINX_CONF"
        sudo sed -i '/proxy_pass http:\/\/dd-frontend:80/d' "$NGINX_CONF"
    fi
    
    # 4. Increase timeouts
    echo "Increasing proxy timeouts..."
    sudo sed -i 's|proxy_connect_timeout 90;|proxy_connect_timeout 300;|g' "$NGINX_CONF"
    sudo sed -i 's|proxy_send_timeout 90;|proxy_send_timeout 300;|g' "$NGINX_CONF"
    sudo sed -i 's|proxy_read_timeout 90;|proxy_read_timeout 300;|g' "$NGINX_CONF"
else
    echo "Nginx config not found at $NGINX_CONF"
    echo "Creating new Nginx configuration..."
    sudo mkdir -p /etc/nginx/conf.d/
    
    sudo tee "$NGINX_CONF" > /dev/null << 'EOF'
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
    
    # Docker DNS resolver - critical for resolving container names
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
        # Use Docker container name with variable for better DNS resolution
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
    
    # Health check endpoint
    location /nginx-health {
        access_log off;
        return 200 "Nginx is healthy\n";
    }
}
EOF
fi

# Test the Nginx configuration
echo "Testing Nginx configuration..."
sudo nginx -t || { echo "Nginx configuration failed!"; exit 1; }

# Fix certificate permissions
if [ -d "/etc/letsencrypt/live/digitaldefender.army" ]; then
    echo "Fixing certificate permissions..."
    sudo chmod -R 755 /etc/letsencrypt
    sudo find /etc/letsencrypt -type d -exec chmod 755 {} \;
    
    # Make sure certificate files have the right permissions
    sudo chmod 755 /etc/letsencrypt/archive || true
    sudo chmod 755 /etc/letsencrypt/live || true
    
    # Make sure Nginx can read the certificates
    sudo chown -R root:nginx /etc/letsencrypt/live || true
    sudo chown -R root:nginx /etc/letsencrypt/archive || true
else
    echo "Certificate directory not found. Cannot fix permissions."
fi

# Setup Docker networking
echo "Adding Nginx user to Docker group..."
sudo usermod -aG docker nginx || true

# Create Docker network if it doesn't exist
echo "Creating shared Docker network if it doesn't exist..."
docker network create shared_network || echo "Network already exists"

# Restart Nginx to apply changes
echo "Restarting Nginx..."
sudo systemctl restart nginx || { echo "Failed to restart Nginx"; exit 1; }

# Restart Docker container
echo "Restarting Docker container..."
docker restart dd-frontend || echo "Container not running, skipping restart"

# Run quick tests
echo "Running diagnostic tests..."
echo "1. Testing direct container access:"
curl -I http://localhost:80/health || echo "Container not accessible directly"

echo "2. Testing Nginx HTTP to HTTPS redirect:"
curl -I -L http://localhost/ || echo "Redirect test failed"

echo "3. Testing HTTPS through Nginx:"
curl -I -k https://localhost/ || echo "HTTPS test failed"

echo "4. Checking Nginx error logs:"
sudo tail -n 10 /var/log/nginx/error.log || echo "No Nginx error logs found"

echo "5. Checking Docker container logs:"
docker logs dd-frontend --tail 10 || echo "Container logs not available"

echo "========== Fix Complete =========="
echo "If issues persist, run the comprehensive script: dd-server-fix.sh" 