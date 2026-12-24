#!/bin/bash
# Fills in where sign-in, the game service and the website live: in the page, its links and its security policy.
# Usage: scripts/set-addresses.sh https://auth.example.com https://scores.example.com https://example.com [index.html]
# Without a file it changes the template, which the next build uses.
set -euo pipefail
cd "$(dirname "$0")/.."
sign_in=${1:-} service=${2:-} site=${3:-} page=${4:-Assets/WebGLTemplates/Swarm/index.html}
for address in "$sign_in" "$service" "$site"; do
  [[ "$address" =~ ^https://[a-z0-9.-]+(:[0-9]+)?$ ]] || { echo "not an https address without a path: '$address'" >&2; exit 2; }
done
sed -i '' -E \
  -e "s#(data-sign-in=\")[^\"]*#\\1$sign_in#" \
  -e "s#(data-service=\")[^\"]*#\\1$service#" \
  -e "s#(<a [^>]*href=\")(https://[^/\"]*)?/#\\1$site/#" \
  -e "s#connect-src 'self'[^;]*#connect-src 'self' $sign_in $service#" "$page"
[ "$(grep -c "connect-src 'self' $sign_in $service;" "$page")" = 1 ] &&
  ! grep -qE '<a [^>]*href="/' "$page" &&
  grep -q "data-sign-in=\"$sign_in\" data-service=\"$service\"" "$page" || { echo "$page was not changed as expected" >&2; exit 1; }
