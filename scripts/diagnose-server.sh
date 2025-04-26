#!/bin/bash

# Exit on error
set -e

echo "========== Digital Defender Diagnostic Report =========="
echo "Date: $(date)"
echo "Server: $(hostname)"
echo "=============================================="

echo -e "\n>> System Info:"
uname -a
echo "Public IP: $(curl -s http://169.254.169.254/latest/meta-data/public-ipv4)"

echo -e "\n>> Disk Space:"
df -h

echo -e "\n>> Memory Usage:"
free -h

echo -e "\n>> Process Status (ports 80, 443):"
sudo lsof -i:80
sudo lsof -i:443

echo -e "\n>> Nginx Status:"
systemctl status nginx

echo -e "\n>> Nginx Config Test:"
sudo nginx -t

echo -e "\n>> Let's Encrypt Certificate Status:"
if [ -d "/etc/letsencrypt/live/digitaldefender.army" ]; then
    echo "Certificate directory exists"
    sudo ls -la /etc/letsencrypt/live/digitaldefender.army
    # Check certificate expiration
    echo "Certificate details:"
    sudo openssl x509 -in /etc/letsencrypt/live/digitaldefender.army/fullchain.pem -text -noout | grep -A 2 "Validity"
else
    echo "Certificate directory does not exist"
fi

echo -e "\n>> Nginx Configuration:"
if [ -f "/etc/nginx/conf.d/digitaldefender.conf" ]; then
    echo "Nginx config exists:"
    cat /etc/nginx/conf.d/digitaldefender.conf
else
    echo "Nginx config does not exist at /etc/nginx/conf.d/digitaldefender.conf"
    # Try to find it elsewhere
    find /etc/nginx -name "digitaldefender.conf"
fi

echo -e "\n>> Docker Container Status:"
sudo docker ps -a

echo -e "\n>> Docker Container Logs (dd-frontend):"
sudo docker logs dd-frontend --tail 50

echo -e "\n>> Nginx Error Logs:"
sudo tail -n 50 /var/log/nginx/error.log

echo -e "\n>> Nginx Access Logs:"
sudo tail -n 20 /var/log/nginx/access.log

echo -e "\n>> Testing Docker Container directly:"
curl -v http://localhost:80/health

echo -e "\n>> Testing Nginx directly:"
curl -v http://localhost/health
curl -vk https://localhost/health

echo -e "\n>> Network connections:"
sudo netstat -tulpn | grep -e ":80" -e ":443"

echo -e "\n>> Firewall status:"
if command -v firewall-cmd &> /dev/null; then
    sudo firewall-cmd --list-all
elif command -v iptables &> /dev/null; then
    sudo iptables -L -n
else
    echo "No firewall command found"
fi

echo -e "\n>> SELinux status:"
if command -v getenforce &> /dev/null; then
    getenforce
else
    echo "SELinux command not found"
fi

echo -e "\n==================== End of Report ====================" 