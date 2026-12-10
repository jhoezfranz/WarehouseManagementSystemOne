#!/bin/bash
# Daily startup script - starts existing containers

set -e

echo "🚀 Starting Warehouse Management System..."

DOCKER_COMPOSE="docker compose"
if ! docker compose version &> /dev/null; then
    DOCKER_COMPOSE="docker-compose"
fi

$DOCKER_COMPOSE up -d

echo ""
echo "✅ Started! Access the application at:"
echo "   🌐 Web (Blazor UI):  http://localhost:5000"
echo "   🔧 API (Swagger):    http://localhost:5001/swagger"
echo ""
echo "📋 Check status: $DOCKER_COMPOSE ps"
echo "📋 View logs:    $DOCKER_COMPOSE logs -f"