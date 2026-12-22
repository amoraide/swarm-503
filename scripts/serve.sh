#!/bin/bash
# Serves one build to every device on this network, until stopped with Ctrl-C.
# Usage: scripts/serve.sh [fast|release] [port]
set -euo pipefail
cd "$(dirname "$0")/.."
folder="Build/${1:-fast}"
port="${2:-8503}"
[ -f "$folder/index.html" ] || { echo "No build in $folder. Run scripts/unity.sh first." >&2; exit 1; }
address=$(ipconfig getifaddr en0 || ipconfig getifaddr en1 || echo localhost)
echo "http://$address:$port/"
exec python3 -m http.server "$port" --directory "$folder"
