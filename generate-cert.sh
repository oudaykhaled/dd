#!/bin/bash

# Create certs directory if it doesn't exist
mkdir -p certs

# Set domain
DOMAIN="digitaldefender.army"

# Set a strong password for the certificate
CERT_PASSWORD="SecurePassword123!"

echo "Generating SSL certificate for $DOMAIN..."

# Generate private key
openssl genrsa -out certs/private.key 2048

# Generate CSR (Certificate Signing Request)
openssl req -new -key certs/private.key -out certs/request.csr \
    -subj "/CN=$DOMAIN/O=Digital Defender/C=US" \
    -addext "subjectAltName = DNS:$DOMAIN,DNS:www.$DOMAIN"

# Generate self-signed certificate (valid for 1 year)
openssl x509 -req -sha256 -days 365 \
    -in certs/request.csr \
    -signkey certs/private.key \
    -out certs/certificate.crt \
    -extfile <(printf "subjectAltName=DNS:$DOMAIN,DNS:www.$DOMAIN")

# Create PFX file with the private key and certificate
openssl pkcs12 -export \
    -out certs/certificate.pfx \
    -inkey certs/private.key \
    -in certs/certificate.crt \
    -password pass:$CERT_PASSWORD

# Set secure permissions
chmod 600 certs/private.key
chmod 644 certs/certificate.crt
chmod 644 certs/certificate.pfx

# Display information
echo "---------------------------------------"
echo "Certificate generated successfully!"
echo "Domain: $DOMAIN"
echo "Password: $CERT_PASSWORD"
echo "Certificate location: $(pwd)/certs/certificate.pfx"
echo "---------------------------------------"
echo
echo "Update your docker-compose.yml with this password:"
echo "CERTIFICATE_PASSWORD=$CERT_PASSWORD"
echo
echo "Important:"
echo "1. This is a self-signed certificate for development/testing only"
echo "2. Browsers will show a security warning with this certificate"
echo "3. For production, replace with a proper SSL certificate from a trusted CA"
echo "---------------------------------------" 