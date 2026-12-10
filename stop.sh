#!/bin/bash
# Stop all containers (preserves data)

set -e

DOCKER_COMPOSE="docker compose"
if ! docker compose version &> /dev/null; then
    DOCKER_COMPOSE="docker-compose"
fi

echo "🛑 Stopping Warehouse Management System..."
$DOCKER_COMPOSE down

echo "✅ Stopped. Data is preserved in Docker volumes."
echo "🚀 Start again with: ./start.sh"
