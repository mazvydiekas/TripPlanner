#!/usr/bin/env bash
# Update the server to the latest main and rebuild: ./deploy.sh
set -euo pipefail          # stop at the first error
cd "$(dirname "$0")"       # run from the repo folder, wherever it's called from

git pull --ff-only
docker compose -f docker-compose.prod.yml up -d --build
docker image prune -f      # delete old images so the SD card doesn't fill up