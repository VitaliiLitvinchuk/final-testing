#!/bin/bash

# Ensure we are in the script directory
cd "$(dirname "$0")"

# Guaranteed cleanup on exit
trap 'echo "Cleaning up containers..."; docker-compose down -v' EXIT

echo "=========================================="
echo "🚀 1. Starting Infrastructure (DB + API)..."
echo "=========================================="
docker compose up -d --build db api

echo "⏳ Waiting 30 seconds for server startup and database migration..."
sleep 30

echo "=========================================="
echo "⚡ 2. Running k6 load tests..."
echo "=========================================="
docker compose run --rm -e API_URL=http://api:8080 k6 run /scripts/all-endpoints.js

echo "=========================================="
echo "🧹 3. Cleaning up containers..."
echo "=========================================="
docker compose down -v

echo "=========================================="
echo "✅ Done! k6-tests/k6-report.html generated."
echo "=========================================="

