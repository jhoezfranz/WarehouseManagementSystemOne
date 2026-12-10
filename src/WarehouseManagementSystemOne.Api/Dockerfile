# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project files
COPY WarehouseManagementSystemOne.slnx .
COPY src/WarehouseManagementSystemOne.Web/WarehouseManagementSystemOne.Web.csproj src/WarehouseManagementSystemOne.Web/
COPY src/WarehouseManagementSystemOne.Api/WarehouseManagementSystemOne.Api.csproj src/WarehouseManagementSystemOne.Api/

# Restore dependencies
RUN dotnet restore WarehouseManagementSystemOne.slnx

# Copy all source code
COPY src/ src/

# Build and publish
WORKDIR /src/src/WarehouseManagementSystemOne.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Use non-root user (already exists in base image)
USER app

# Copy published app
COPY --from=build /app/publish .

# Expose ports
EXPOSE 8080
EXPOSE 8081

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Run
ENTRYPOINT ["dotnet", "WarehouseManagementSystemOne.Api.dll"]