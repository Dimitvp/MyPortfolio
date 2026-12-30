#!/usr/bin/env bash
# The only thing the GitHub Actions deploy key may run on the server.
#
# The deploy user is in the docker group, which equals root on the host, so its key is tied to this script:
#   /usr/local/bin/portfolio-deploy   root:root, mode 755 (a copy of this file)
#   ~deploy/.ssh/authorized_keys      command="/usr/local/bin/portfolio-deploy",restrict ssh-ed25519 AAAA... portfolio
# docker-compose.yml is never taken from the caller, because a compose file can mount the whole host.
#
# Usage: portfolio-deploy ping | check <sha256 of docker-compose.yml> | load < image.tar.gz | up | revision
set -euo pipefail

APP_DIR=${PORTFOLIO_APP_DIR:-/opt/portfolio}
IMAGE=portfolio:latest
CONTAINER=portfolio

fail() {
  echo "::error::$1"
  exit 1
}

# Settings that the compose file takes from .env with no real default: the ones written as ${NAME:-}.
required_settings() {
  { grep -oE '\$\{[A-Z0-9_]+:-\}' "$APP_DIR/docker-compose.yml" || true; } | tr -d '${}:-' | sort -u
}

check() {
  local expected=${1:-} actual name missing=()

  actual=$(sha256sum < "$APP_DIR/docker-compose.yml" | cut -d' ' -f1)
  [ "$expected" = "$actual" ] ||
    fail "Not deployed. docker-compose.yml differs from the one on the server; copy it to $APP_DIR by hand first."

  for name in $(required_settings); do
    grep -qE "^${name}=[\"']?[^\"'[:space:]]" "$APP_DIR/.env" || missing+=("$name")
  done
  [ ${#missing[@]} -eq 0 ] || fail "Not deployed. Add to $APP_DIR/.env on the server: ${missing[*]}"
}

# An image archive can carry any tag, including those of the other sites on this server. Put such tags back.
load() {
  local before output ref previous foreign=()

  before=$(docker images --no-trunc --format '{{.Repository}}:{{.Tag}} {{.ID}}')
  output=$(gunzip | docker load)

  while read -r ref; do
    [ "$ref" = "$IMAGE" ] && continue
    foreign+=("$ref")
    previous=$(awk -v ref="$ref" '$1 == ref { print $2; exit }' <<< "$before")
    if [ -n "$previous" ]; then
      docker tag "$previous" "$ref"
    else
      docker rmi "$ref" > /dev/null
    fi
  done < <(sed -n 's/^Loaded image: //p' <<< "$output")

  [ ${#foreign[@]} -eq 0 ] || fail "Not deployed. The archive also holds other images: ${foreign[*]}"
}

up() {
  cd "$APP_DIR"
  docker compose up -d --no-build
}

revision() {
  docker inspect "$CONTAINER" --format '{{.Config.Labels.revision}}'
}

# With a forced command the caller's own command line arrives here instead of as arguments. It is only split, never evaluated.
if [ -n "${SSH_ORIGINAL_COMMAND:-}" ]; then
  read -r -a request <<< "$SSH_ORIGINAL_COMMAND"
  [ "${request[0]##*/}" = portfolio-deploy ] || fail "Not allowed."
  set -- "${request[@]:1}"
fi

case "${1:-}" in
  ping) ;;
  check) check "${2:-}" ;;
  load) load ;;
  up) up ;;
  revision) revision ;;
  *) fail "Not allowed." ;;
esac
