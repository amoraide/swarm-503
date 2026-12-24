#!/bin/bash
# Moves the page to another domain: sign-in (auth.), the game service (scores.), the menu's and
# footer's links, the support address and the security policy.
# Usage: scripts/set-addresses.sh example.com [index.html]
# Without a file it changes the template, which the next build uses.
set -euo pipefail
cd "$(dirname "$0")/.."
domain=${1:-} page=${2:-Assets/WebGLTemplates/Swarm/index.html}
[[ "$domain" =~ ^[a-z0-9-]+(\.[a-z0-9-]+)+$ ]] || { echo "not a domain: '$domain'" >&2; exit 2; }
old=$(sed -nE 's#.*data-sign-in="https://auth\.([a-z0-9.-]+)".*#\1#p' "$page")
[ -n "$old" ] || { echo "$page has no sign-in address to replace" >&2; exit 1; }
sed -i '' -E "s#(https://((auth|scores|recipes|game)\.)?|support@)${old//./\\.}([/\"; <]|\$)#\1$domain\4#g" "$page"
if [ "$old" != "$domain" ] && grep -qF "$old" "$page"; then echo "$page still names $old" >&2; exit 1; fi
