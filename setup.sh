#!/bin/bash
# One-time setup script for Warehouse Management System
# Run this once to build images, start containers, and initialize the database

set -e

echo "🚀 Setting up Warehouse Management System..."

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker first."
    exit 1
fi

# Check if docker-compose is available
if ! command -v docker-compose &> /dev/null && ! docker compose version &> /dev/null; then
    echo "❌ Docker Compose is not available."
    exit 1
fi

# Use docker compose (v2) or docker-compose (v1)
DOCKER_COMPOSE="docker compose"
if ! docker compose version &> /dev/null; then
    DOCKER_COMPOSE="docker-compose"
fi

echo "📦 Building Docker images..."
$DOCKER_COMPOSE build

echo "🐘 Starting PostgreSQL..."
$DOCKER_COMPOSE up -d postgres

echo "⏳ Waiting for PostgreSQL to be healthy..."
until $DOCKER_COMPOSE exec -T postgres pg_isready -U postgres -d WarehouseManagement > /dev/null 2>&1; do
    echo "   Waiting for database..."
    sleep 2
done
echo "✅ PostgreSQL is ready!"

echo "🔧 Starting API (will run migrations)..."
$DOCKER_COMPOSE up -d api

echo "⏳ Waiting for API to be healthy..."
for i in {1..30}; do
    if curl -s http://localhost:5001/health > /dev/null 2>&1; then
        echo "✅ API is ready!"
        break
    fi
    echo "   Waiting for API... ($i/30)"
    sleep 2
done

echo "🌐 Starting Web (Blazor)..."
$DOCKER_COMPOSE up -d web

echo "⏳ Waiting for Web to be healthy..."
for i in {1..30}; do
    if curl -s http://localhost:5000/health > /dev/null 2>&1; then
        echo "✅ Web is ready!"
        break
    fi
    echo "   Waiting for Web... ($i/30)"
    sleep 2
done

echo ""
echo "✨ Setup complete! The application is now running:"
echo "   🌐 Web (Blazor UI):  http://localhost:5000"
echo "   🔧 API (Swagger):    http://localhost:5001/swagger"
echo "   🐘 PostgreSQL:       localhost:5432"
echo ""
echo "📋 Useful commands:"
echo "   Stop all:     $DOCKER_COMPOSE down"
echo "   Start all:    $DOCKER_COMPOSE up -d"
echo "   View logs:    $DOCKER_COMPOSE logs -f"
echo "   Restart API:  $DOCKER_COMPOSE restart api"
echo "   Clean up:     $DOCKER_COMPOSE down -v  (⚠️ deletes database data)"