# Digital Defender

A web application for monitoring and analyzing social media content.

## Features

- Social media embed handling for various platforms (Facebook, Instagram, Twitter, etc.)
- Content moderation and analysis
- Post review and management
- Responsive design for all devices

## Getting Started

### Prerequisites

- .NET 8.0 SDK
- Visual Studio, Visual Studio Code, or other preferred IDE

### Installation

1. Clone the repository
   ```
   git clone [repository-url]
   cd dd
   ```

2. Restore dependencies
   ```
   dotnet restore
   ```

3. Build the solution
   ```
   dotnet build
   ```

4. Run the application
   ```
   dotnet run --project DigitalDefender.Frontend
   ```

The application will be available at http://localhost:5143

### Using Visual Studio Code

The repository includes VS Code configuration files:
- `.vscode/launch.json` - Debug configuration
- `.vscode/tasks.json` - Build tasks
- `.editorconfig` - Code style settings

To debug:
1. Open the project in VS Code
2. Press F5 or select "Run and Debug" from the sidebar

## Project Structure

- **DigitalDefender.Frontend** - Web application and user interface
- **DigitalDefender.Infrastructure** - Core services and data access
- **DigitalDefender.Models** - Shared data models

## Social Media Embed Handling

The application supports multiple social media platforms:
- Facebook: Posts and videos
- Instagram: Posts and reels
- Twitter: Tweets
- YouTube: Videos

### Troubleshooting Embeds

If social media embeds are not displaying correctly:
1. Check that the URL format is correct and accessible
2. Verify that the content is public and not restricted
3. Ensure your browser allows iframes from the respective domains

## Development

### Running in Development Mode

```
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="http://localhost:5143" dotnet run --project DigitalDefender.Frontend
```

### Watch Mode

For automatic rebuilding when files change:
```
dotnet watch run --project DigitalDefender.Frontend
```

## Server Access Information

SSH access to the EC2 instance is managed through a private key file.

### Connection Details
- **Server**: ec2-13-60-121-217.eu-north-1.compute.amazonaws.com
- **Username**: ec2-user
- **Key Location**: Downloads/dd2Key.pem
- **Connection Command**:
  ```bash
  ssh -i /path/to/dd2Key.pem ec2-user@ec2-13-60-121-217.eu-north-1.compute.amazonaws.com
  ```

### Important Notes
1. The key file must have proper permissions:
   ```bash
   chmod 600 /path/to/dd2Key.pem
   ```

2. For diagnosing 502 error issues, use these commands:
   ```bash
   # Check Docker container status
   sudo docker ps

   # Check Nginx configuration
   sudo cat /etc/nginx/conf.d/digitaldefender.conf

   # Check Nginx status
   sudo systemctl status nginx

   # View Nginx error logs
   sudo tail -n 50 /var/log/nginx/error.log

   # View Docker container logs
   sudo docker logs dd-frontend
   ```

### Fix Scripts
The repository includes fix scripts in the `scripts/` directory:
- `fix-502-error.sh`: Quick fix for 502 errors
- `dd-server-fix.sh`: Comprehensive diagnostic and fix tool

To run these scripts:
```bash
git clone https://github.com/alsiratapp/dd.git -b social-by-config
cd dd
chmod +x scripts/fix-502-error.sh
sudo ./scripts/fix-502-error.sh
```
