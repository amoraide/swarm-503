#!/bin/bash
# Puts the current commit online: tests, builds, attaches the build to a GitHub release, and
# deploys that release to GitHub Pages. The build itself is never committed.
# Usage: scripts/publish.sh v0.1.0
set -euo pipefail
cd "$(dirname "$0")/.."
tag=${1:-}
[[ "$tag" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "usage: scripts/publish.sh v0.1.0" >&2; exit 2; }
git fetch --quiet origin main
if [ -n "$(git status --porcelain)" ] || [ "$(git rev-parse HEAD)" != "$(git rev-parse origin/main)" ]; then
  echo "commit and push to main first, so the release matches its source" >&2
  exit 1
fi

scripts/lint.sh
node --test tests/web/*.test.mjs
scripts/unity.sh test
scripts/unity.sh release
if [ -n "$(git status --porcelain)" ]; then
  echo "the build changed tracked files: commit them first" >&2
  exit 1
fi

# The footer has a placeholder until its details are complete. Visitors must never see it.
if grep -q "NOT FILLED IN" Build/release/index.html; then
  echo "the footer is not filled in: see footer.html" >&2
  exit 1
fi

# COPYFILE_DISABLE keeps macOS metadata files out of the archive.
COPYFILE_DISABLE=1 tar --no-xattrs -czf Build/web.tar.gz -C Build/release index.html design-system.css theme.js before-game.js shared-bar.js account.js start-game.js Build
gh release create "$tag" Build/web.tar.gz --target "$(git rev-parse HEAD)" --title "$tag" --notes "Web build"
gh workflow run pages.yml -f tag="$tag"
echo "started: gh run list --workflow pages.yml"
