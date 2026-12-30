#!/usr/bin/env bash
# Stops a deploy when the server's .env lacks a setting, so that a new version never goes live half-configured.
# Usage: check-settings.sh <path to .env> <NAME>...
set -euo pipefail

env_file=$1
shift

missing=()
for name in "$@"; do
  grep -qE "^${name}=[\"']?[^\"'[:space:]]" "$env_file" || missing+=("$name")
done

if [ ${#missing[@]} -gt 0 ]; then
  echo "::error::Not deployed. Add to $env_file on the server: ${missing[*]}"
  exit 1
fi
