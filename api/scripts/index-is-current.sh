#!/usr/bin/env bash
# Compares the commits the live index was built from (GET /api/ask/meta) with the head of each indexed
# repository's default branch, and looks only at the files the index reads: the repository's `include`
# globs in corpus.json, plus, for this site, the sources of its generated project data and the indexer.
# A commit that touches only code leaves the index current. Prints what changed and exits 1 when the index
# is stale, or when the live site or a repository can't say; exits 0 when no indexed file has moved. The
# nightly run in .github/workflows/ask.yml uses it to rebuild only when some repository's docs changed.
set -euo pipefail

here="$(cd "$(dirname "$0")/.." && pwd)"
meta_url="${1:-https://nathanzimmerman.com/api/ask/meta}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

if ! meta="$(curl -fsS --max-time 20 "$meta_url")"; then
  echo "The live index can't be read from $meta_url; rebuilding."
  exit 1
fi

# api/generated/portfolio.md is written at build time from these files, and the indexer decides how
# documents are chunked and embedded, so a change to either changes the index.
site_extra=(
  src/data/portfolioData.ts
  scripts/export-site-data.mjs
  scripts/site-data.mjs
  api/corpus.json
  api/models/manifest.json
  api/src/PortfolioAsk.Indexer
)

stale=0
while IFS=$'\t' read -r key github; do
  indexed="$(jq -r --arg key "$key" '.repos[] | select(.key == $key) | .commit' <<<"$meta")"
  head="$(git ls-remote "https://github.com/$github" HEAD | cut -f1)"
  if [ -z "$indexed" ]; then
    echo "$key is not in the live index."
    stale=1
    continue
  fi
  if [ "$indexed" = "$head" ]; then
    echo "$key is current at ${head:0:7}."
    continue
  fi

  mapfile -t paths < <(jq -r --arg key "$key" '.repos[] | select(.key == $key) | .include[]' "$here/corpus.json")
  if [ "$key" = nathanzimmerman.com ]; then
    paths+=("${site_extra[@]}")
  fi

  # A clone without file contents is enough to list which files changed between two commits.
  dir="$work/$key"
  if ! git clone --quiet --filter=blob:none --no-checkout "https://github.com/$github" "$dir" 2>/dev/null ||
    ! git -C "$dir" cat-file -e "$indexed^{commit}" 2>/dev/null; then
    echo "$key moved from ${indexed:0:7} to ${head:0:7}, and the indexed commit can't be compared."
    stale=1
    continue
  fi

  changed="$(git -C "$dir" diff --name-only "$indexed" "$head" -- "${paths[@]}")"
  if [ -n "$changed" ]; then
    echo "$key moved from ${indexed:0:7} to ${head:0:7}, changing indexed files:"
    sed 's/^/  /' <<<"$changed"
    stale=1
  else
    echo "$key moved from ${indexed:0:7} to ${head:0:7}; no indexed file changed."
  fi
done < <(jq -r '.repos[] | [.key, .gitHub] | @tsv' "$here/corpus.json")

exit "$stale"
