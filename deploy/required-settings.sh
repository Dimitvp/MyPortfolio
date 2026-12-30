#!/usr/bin/env bash
# Lists the settings that a compose file expects from .env: the ones written as ${NAME:-}, with no real default.
set -euo pipefail

grep -oE '\$\{[A-Z0-9_]+:-\}' "$1" | tr -d '${}:-' | sort -u | xargs
