#!/bin/bash
set -euo pipefail
umask 077
export HOME=/tmp/seal-home
export XDG_DATA_HOME=/tmp/seal-godot-data
export XDG_CONFIG_HOME=/tmp/seal-godot-config
export XDG_CACHE_HOME=/tmp/seal-godot-cache
mkdir -p "$HOME" "$XDG_DATA_HOME" "$XDG_CONFIG_HOME" "$XDG_CACHE_HOME"
store=/data/accounts.json
lock=/data/.seal.lock
export SEAL_ACCOUNT_STORE="$store"
export SEAL_PUBLIC_MODE=1
export SEAL_HEARTBEAT_PATH=/tmp/seal-heartbeat
engine=(godot --headless --path /app --max-fps 60 --script res://network/server.gd)

fail() { printf '%s\n' "$*" >&2; exit 1; }
locked() { flock -n "$lock" "$@"; }
backup_locked() {
  test -f "$store" && test ! -L "$store" || fail "No regular account store"
  test -d /backup && test -w /backup || fail "Mount a private writable /backup directory"
  local target
  target="$(mktemp "/backup/accounts-$(date -u +%Y%m%dT%H%M%SZ)-XXXXXX.json")"
  cp -- "$store" "$target"
  chmod 600 "$target"
  sha256sum "$target" | awk '{print $1}' > "$target.sha256"
  chmod 600 "$target.sha256"
  printf 'Private backup: %s\n' "$(basename "$target")"
}
restore_locked() {
  local name="${1:-}" source digest actual stage
  [[ "$name" =~ ^accounts-[0-9]{8}T[0-9]{6}Z-[A-Za-z0-9]{6}\.json$ ]] || fail "Use a generated backup basename"
  source="/backup/$name"
  test -f "$source" && test ! -L "$source" && test -f "$source.sha256" && test ! -L "$source.sha256" || fail "Backup/checksum missing"
  digest="$(cat "$source.sha256")"
  [[ "$digest" =~ ^[0-9a-f]{64}$ ]] || fail "Invalid checksum file"
  actual="$(sha256sum "$source" | awk '{print $1}')"
  test "$digest" = "$actual" || fail "Backup SHA-256 mismatch; live store untouched"
  stage="$(mktemp /data/.restore-XXXXXX)"
  trap "rm -f -- '$stage'" EXIT
  cp -- "$source" "$stage"
  chmod 600 "$stage"
  # Verify the exact staged copy before any change to live data.
  actual="$(sha256sum "$stage" | awk '{print $1}')"
  test "$digest" = "$actual" || fail "Staging SHA-256 mismatch"
  SEAL_ACCOUNT_STORE="$stage" "${engine[@]}" -- --validate-store
  if test -f "$store"; then backup_locked; fi
  mv -fT -- "$stage" "$store"
  trap - EXIT
  printf 'Restored and schema-validated. Start the server normally.\n'
}
case "${1:-serve}" in
  serve)
    test "$#" -le 1 || fail "Invalid serve arguments"
    port="${SEAL_PORT:-9080}"
    [[ "$port" =~ ^[0-9]{4,5}$ ]] || fail "Invalid loopback port"
    rm -f -- "$SEAL_HEARTBEAT_PATH"
    exec flock -n -F "$lock" "${engine[@]}" -- --port "$port"
    ;;
  provision-key)
    test "$#" -eq 1 || fail "Invalid provision-key arguments"
    exec flock -n -F "$lock" "${engine[@]}" -- --provision-key
    ;;
  validate-store)
    test "$#" -eq 1 || fail "Invalid validate-store arguments"
    exec flock -n -F "$lock" "${engine[@]}" -- --validate-store
    ;;
  backup)
    test "$#" -eq 1 || fail "Invalid backup arguments"
    exec 9>"$lock"
    flock -n 9 || fail "Stop the game service before backing up"
    backup_locked
    ;;
  restore)
    test "$#" -eq 2 || fail "Usage: restore <backup basename>"
    exec 9>"$lock"
    flock -n 9 || fail "Stop the game service before restoring"
    restore_locked "$2"
    ;;
  *) fail "Use serve, provision-key, validate-store, backup or restore" ;;
esac
