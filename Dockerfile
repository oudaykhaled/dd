#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER root
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["DigitalDefender.Frontend/DigitalDefender.Frontend.csproj", "DigitalDefender.Frontend/"]
COPY ["DigitalDefender.Application/DigitalDefender.Application.csproj", "DigitalDefender.Application/"]
COPY ["DigitalDefender.Domain/DigitalDefender.Domain.csproj", "DigitalDefender.Domain/"]
COPY ["DigitalDefender.Infrastracture.Core/DigitalDefender.Infrastracture.Core.csproj", "DigitalDefender.Infrastracture.Core/"]
COPY ["DigitalDefender.Infrastructure/DigitalDefender.Infrastructure.csproj", "DigitalDefender.Infrastructure/"]
RUN dotnet restore "./DigitalDefender.Frontend/DigitalDefender.Frontend.csproj"
COPY . .
WORKDIR "/src/DigitalDefender.Frontend"
RUN dotnet build "./DigitalDefender.Frontend.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./DigitalDefender.Frontend.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Ensure we have access to Let's Encrypt certificates
RUN mkdir -p /etc/letsencrypt && chmod 755 /etc/letsencrypt

# Stay as root because app user doesn't have permissions to bind to ports < 1024
# This is safe inside a container

ENTRYPOINT ["dotnet", "DigitalDefender.Frontend.dll"]