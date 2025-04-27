# Using Let's Encrypt Certificates with Digital Defender

This guide explains how Let's Encrypt certificates are configured with your Digital Defender application.

## Certificate Configuration

Your application now uses Let's Encrypt certificates located at:
```
/etc/letsencrypt/live/digitaldefender.army/
```

The specific files used are:
- `fullchain.pem` - The full certificate chain (your certificate + intermediate certificates)
- `privkey.pem` - Your private key

## How It Works

1. **Docker Volume Mount**:
   The `/etc/letsencrypt` directory from the host is mounted into the container at the same path:
   ```yaml
   volumes:
     - /etc/letsencrypt:/etc/letsencrypt:ro
   ```

2. **Kestrel Configuration**:
   The application directly loads the PEM certificate files:
   ```csharp
   listenOptions.UseHttps(certPath, keyPath);
   ```
   
3. **Permissions**:
   The Docker container runs as `root` to:
   - Access certificates in `/etc/letsencrypt`
   - Bind to privileged ports 80 and 443

## Maintenance

Let's Encrypt certificates expire after 90 days. You need to ensure certificate renewal.

### Automatic Renewal

On your host system, Certbot can be configured to automatically renew certificates:
```bash
# Add to crontab to run twice a day
0 0,12 * * * certbot renew --quiet
```

### Manual Renewal

If needed, you can manually renew:
```bash
certbot renew
```

After renewal, you should restart your containers:
```bash
docker-compose down
docker-compose up -d
```

## Troubleshooting

If HTTPS is not working:

1. **Check Certificate Files**:
   ```bash
   ls -la /etc/letsencrypt/live/digitaldefender.army/
   ```

2. **Check Certificate Expiration**:
   ```bash
   certbot certificates
   ```

3. **Check Application Logs**:
   ```bash
   docker-compose logs dd-frontend | grep -i "certificate\|https"
   ```

4. **Verify Domain**:
   The code assumes your domain is `digitaldefender.army`. If different, update in Program.cs.

5. **Permission Issues**:
   Ensure the Docker user can read the certificate files:
   ```bash
   chmod -R 755 /etc/letsencrypt/archive
   chmod -R 755 /etc/letsencrypt/live
   ``` 