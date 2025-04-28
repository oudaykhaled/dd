#!/bin/bash

# Exit on error
set -e

echo "Fixing Nginx upload size limit..."

# Check all Nginx config locations and update them
echo "Checking for existing client_max_body_size settings..."
sudo find /etc/nginx -name "*.conf" -type f -exec grep -l "client_max_body_size" {} \; || echo "No existing client_max_body_size found"

# Update nginx.conf
if [ -f /etc/nginx/nginx.conf ]; then
  echo "Updating main nginx.conf..."
  sudo cp /etc/nginx/nginx.conf /etc/nginx/nginx.conf.bak
  
  # Add client_max_body_size directive to http section if not already present
  if ! sudo grep -q "client_max_body_size" /etc/nginx/nginx.conf; then
    sudo sed -i '/http {/a \ \ \ \ client_max_body_size 100M;' /etc/nginx/nginx.conf
    echo "Added client_max_body_size to main nginx.conf"
  else
    sudo sed -i 's/client_max_body_size [0-9]*[mMkKgG]\?;/client_max_body_size 100M;/g' /etc/nginx/nginx.conf
    echo "Updated existing client_max_body_size in nginx.conf"
  fi
fi

# Update all server blocks in conf.d
for conf_file in /etc/nginx/conf.d/*.conf; do
  if [ -f "$conf_file" ]; then
    echo "Checking $conf_file..."
    
    # Add client_max_body_size to all server blocks if not already present
    if sudo grep -q "server {" "$conf_file"; then
      if ! sudo grep -q "client_max_body_size" "$conf_file"; then
        sudo sed -i '/server {/a \ \ \ \ client_max_body_size 100M;' "$conf_file"
        echo "Added client_max_body_size to $conf_file"
      else
        sudo sed -i 's/client_max_body_size [0-9]*[mMkKgG]\?;/client_max_body_size 100M;/g' "$conf_file"
        echo "Updated existing client_max_body_size in $conf_file"
      fi
    fi
  fi
done

# Test the configuration
echo "Testing Nginx configuration..."
sudo nginx -t

# If test is successful, restart Nginx
if [ $? -eq 0 ]; then
  echo "Restarting Nginx to apply changes..."
  sudo systemctl restart nginx
  echo "✅ Nginx configuration updated with client_max_body_size 100M"
else
  echo "❌ Nginx configuration test failed. Check the error messages above."
  exit 1
fi

# Verify the update
echo "Verifying configuration..."
sudo grep -r "client_max_body_size" /etc/nginx/ || echo "No client_max_body_size directive found"

# Check Nginx status
sudo systemctl status nginx

echo "Fix complete! The upload size limit has been increased to 100M." 