#!/bin/bash
# Daily startup script - starts existing containers
# Handles port conflicts from stale containers

set -e

echo "🚀 Starting Warehouse Management System..."

DOCKER_COMPOSE="docker compose"
if ! docker compose version &> /dev/null; then
    DOCKER_COMPOSE="docker-compose"
fi

# Clean up any stale containers using our ports
echo "🔍 Checking for port conflicts..."
for port in 5000 5001 5432; do
    pid=$(lsof -ti :$port 2>/dev/null || true)
    if [ -n "$pid" ]; then
        echo "⚠️  Port $port is in use by PID $pid. Checking if it's a stale container..."
        container=$(docker ps --filter "publish=$port" --format "{{.Names}}" 2>/dev/null | head -1)
        if [ -n "$container" ] && [[ ! "$container" =~ ^warehouse- ]]; then
            echo "   Stopping stale container: $container"
            docker stop "$container" >/dev/null 2>&1 || true
            docker rm "$container" >/dev/null 2>&1 || true
        fi
    fi
done

# Start services
$DOCKER_COMPOSE up -d

echo ""
echo "✅ Started! Access the application at:"
echo "   🌐 Web (Blazor UI):  http://localhost:5000"
echo "   🔧 API (Swagger):    http://localhost:5001/swagger"
echo ""
echo "📋 Check status: $DOCKER_COMPOSE ps"
echo "📋 View logs:    $DOCKER_COMPOSE logs -f"