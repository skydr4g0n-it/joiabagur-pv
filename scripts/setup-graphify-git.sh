#!/usr/bin/env sh
# One-time setup per clone: shared .githooks + Graphify merge driver.
# Documented in Documentos/Guias/graphify.md
set -eu
cd "$(dirname "$0")/.."

git config --local core.hooksPath .githooks

if ! command -v graphify >/dev/null 2>&1; then
  echo "graphify not found. Run: uv tool install graphifyy" >&2
  exit 1
fi

graphify hook install
rm -f .githooks/post-commit

echo "Done. Commits that change code will run graphify update and stage graphify-out/graph.json."