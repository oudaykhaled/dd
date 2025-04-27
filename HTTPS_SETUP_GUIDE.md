# HTTPS Setup Guide for Digital Defender

This guide explains how to set up HTTPS for the Digital Defender application running in Docker.

## Quick Setup with Self-Signed Certificate (Testing Only)

1. **Generate a self-signed certificate** (for testing only):

```bash
# Run the included script
./generate-cert.sh
```

2. **Update the certificate password** in your docker-compose.yml:

```yaml
environment:
  - CERTIFICATE_PASSWORD=SecurePassword123!  # Use the password shown by the script
```

3. **Build and start your containers**:

```bash
docker-compose down
docker-compose build
docker-compose up -d
```

## Setup with a Production Certificate

For production use, follow these steps to set up a proper SSL certificate:

### 1. Obtain an SSL Certificate

You need a valid SSL certificate for your domain (digitaldefender.army):

- **Purchase a certificate** from a Certificate Authority (CA) 
- **Get a free certificate** from Let's Encrypt (recommended)

### 2. Convert Your Certificate to PFX Format

ASP.NET Core requires the certificate in PFX (PKCS#12) format.

If you have a certificate and private key in PEM format:

```bash
openssl pkcs12 -export \
  -out certificate.pfx \
  -inkey privatekey.key \
  -in certificate.crt \
  -certfile ca-bundle.crt
```

You'll be prompted to create a password for the PFX file. Remember this password.

### 3. Place the Certificate in the certs Directory

```bash
# Create the directory if it doesn't exist
mkdir -p certs

# Copy your certificate
cp /path/to/your/certificate.pfx certs/certificate.pfx

# Set proper permissions
chmod 644 certs/certificate.pfx
```

### 4. Update docker-compose.yml with the Certificate Password

Edit your docker-compose.yml file to include the certificate password:

```yaml
environment:
  - CERTIFICATE_PASSWORD=your_actual_certificate_password
```

### 5. Deploy Your Application

```bash
docker-compose down
docker-compose build
docker-compose up -d
```

## How It Works

Our setup now:

1. **Kestrel Configuration**: The application directly configures Kestrel to listen on ports 80 and 443.
2. **Certificate Mounting**: The certificate is mounted from the host's `./certs` directory to `/app/certs` in the container.
3. **Root User**: The container runs as root to allow binding to privileged ports (80/443).
4. **Graceful Fallback**: If the certificate isn't found or has issues, the application will fall back to HTTP-only mode.

## Troubleshooting

### Certificate Not Working

Check your logs with:

```bash
docker-compose logs dd-frontend
```

Look for messages like:
- "HTTPS configured with certificate: /app/certs/certificate.pfx" (success)
- "Certificate not found at path: /app/certs/certificate.pfx" (missing certificate)
- "Error loading certificate" (password or format issues)

### Common Issues

1. **Wrong certificate path**: Make sure your certificate is named `certificate.pfx` and is in the `certs` directory.

2. **Incorrect password**: Double-check that the password in docker-compose.yml matches your certificate's password.

3. **Permission issues**: Run the following to fix permissions:
   ```bash
   chmod 644 certs/certificate.pfx
   ```

4. **Certificate format issues**: Ensure you're using a valid PFX file with both the certificate and private key.

5. **Port conflicts**: Make sure ports 80 and 443 aren't being used by other services on your host.

## Production Recommendations

1. Set up automatic certificate renewal if using Let's Encrypt
2. Configure a stronger HSTS policy
3. Consider a reverse proxy (like Nginx or Traefik) for more advanced configurations
4. Set up redirects from HTTP to HTTPS
5. Regularly audit and update your TLS configuration 