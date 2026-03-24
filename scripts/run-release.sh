#!/usr/bin/env bash
set -euo pipefail

read -rp "Image tag [release_latest]: " IMAGE_TAG
IMAGE_TAG="${IMAGE_TAG:-release_latest}"

read -rsp "Bot token: " BOT_TOKEN
echo
BOT_TOKEN="$(printf '%s' "$BOT_TOKEN" | tr -d '\r\n')"
if [[ -z "$BOT_TOKEN" ]]; then
  echo "Error: Bot token cannot be empty." >&2
  exit 1
fi
if ! [[ "$BOT_TOKEN" =~ ^[0-9]+:[A-Za-z0-9_-]{35,}$ ]]; then
  echo "Error: Bot token format is invalid. Expected: <digits>:<35+ alphanumeric chars>, e.g. 123456789:AABBccDDeeFFggHHiiJJkkLLmmNNooP" >&2
  exit 1
fi

read -rsp "API key [my-secret]: " API_KEY
echo
API_KEY="${API_KEY:-my-secret}"

read -rsp "Postgres password: " POSTGRES_PASSWORD
echo

COMPOSE_FILE="$(dirname "$0")/../docker-compose.release-test.yml"
LOGS_DIR="$(dirname "$0")/../logs"
mkdir -p "$LOGS_DIR/api" "$LOGS_DIR/bot"

read -rp "Remove old volumes (fresh DB)? [y/N]: " REMOVE_VOLUMES
if [[ "${REMOVE_VOLUMES:-n}" =~ ^[Yy]$ ]]; then
  docker compose -f "$COMPOSE_FILE" down -v
fi

IMAGE_TAG="$IMAGE_TAG" BOT_TOKEN="$BOT_TOKEN" API_KEY="$API_KEY" POSTGRES_PASSWORD="$POSTGRES_PASSWORD" \
  docker compose -f "$COMPOSE_FILE" up
