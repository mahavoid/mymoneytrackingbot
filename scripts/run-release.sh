#!/usr/bin/env bash
set -euo pipefail

read -rp "Image tag [latest]: " IMAGE_TAG
IMAGE_TAG="${IMAGE_TAG:-latest}"

read -rsp "Bot token: " BOT_TOKEN
echo

read -rsp "API key [my-secret]: " API_KEY
echo
API_KEY="${API_KEY:-my-secret}"

IMAGE_TAG="$IMAGE_TAG" BOT_TOKEN="$BOT_TOKEN" API_KEY="$API_KEY" \
  docker compose -f "$(dirname "$0")/../docker-compose.release-test.yml" up
