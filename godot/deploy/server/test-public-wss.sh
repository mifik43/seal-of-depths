#!/bin/bash
# Isolated regression. Native mode never changes a running deployment.
# Container mode is for an isolated CI/test machine with Docker; it creates
# a unique Compose project and removes only that project's temporary volumes.
set -euo pipefail
umask 077
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT="$(cd "$HERE/../.." && pwd)"
GODOT_BIN="${GODOT_BIN:-godot}"
CADDY_BIN="${CADDY_BIN:-caddy}"
MODE="${SEAL_TEST_MODE:-native}"
D="$(mktemp -d)"
chmod 700 "$D"
HOST_PID=""
PROXY_PID=""
TEST_PROJECT="seal-deploy-test-$(basename "$D" | tr '[:upper:].' '[:lower:]-' | tr -cd 'a-z0-9-')"
cleanup() {
  local rc=$?
  test -z "$PROXY_PID" || kill "$PROXY_PID" 2>/dev/null || true
  test -z "$HOST_PID" || kill "$HOST_PID" 2>/dev/null || true
  if [ "$MODE" = container ]; then
    # Explicit unique CI project; never use the production project name.
    case "$TEST_PROJECT" in seal-deploy-test-*) docker compose -p "$TEST_PROJECT" -f "$HERE/compose.host-proxy.yml" down --volumes >/dev/null 2>&1 || true ;; esac
  fi
  if [ "$rc" -ne 0 ]; then
    for log in "$D"/godot.log "$D"/caddy.log; do test ! -f "$log" || tail -40 "$log"; done
  fi
  rm -rf "$D"
  exit "$rc"
}
trap cleanup EXIT
export XDG_DATA_HOME="$D/godot-data" XDG_CONFIG_HOME="$D/godot-config" XDG_CACHE_HOME="$D/godot-cache"
export SEAL_TEST_CERT="$D/tls.crt"
export SEAL_TEST_ENDPOINT="wss://127.0.0.1:19443/rpg"
export SEAL_WEB_ORIGIN="https://seal-of-depths-3d.maroonstoat4096.chatgpt.site"
export SEAL_DOMAIN="coop.example.org"
export SEAL_ACME_EMAIL="operator@example.org"
"$GODOT_BIN" --headless --path "$PROJECT" --editor --import --quit >"$D/import.log" 2>&1
if grep -E 'SCRIPT ERROR|Parse Error|^ERROR:' "$D/import.log"; then cat "$D/import.log"; exit 1; fi
"$CADDY_BIN" adapt --config "$HERE/Caddyfile" --adapter caddyfile --validate >/dev/null 2>"$D/caddy-config.log"

if [ "$MODE" = native ]; then
  export SEAL_ACCOUNT_STORE="$D/accounts.json" SEAL_PUBLIC_MODE=1 SEAL_HEARTBEAT_PATH="$D/heartbeat"
  export SEAL_TEST_KEY_A="$("$GODOT_BIN" --headless --path "$PROJECT" --script res://network/server.gd -- --provision-key | grep -Ex '[0-9a-f]{64}')"
  export SEAL_TEST_KEY_B="$("$GODOT_BIN" --headless --path "$PROJECT" --script res://network/server.gd -- --provision-key | grep -Ex '[0-9a-f]{64}')"
  "$GODOT_BIN" --headless --path "$PROJECT" --script res://network/server.gd -- --validate-store
  ! grep -Fq "$SEAL_TEST_KEY_A" "$SEAL_ACCOUNT_STORE"
  ! grep -Fq "$SEAL_TEST_KEY_B" "$SEAL_ACCOUNT_STORE"
  HOST_PORT=19087
  "$GODOT_BIN" --headless --path "$PROJECT" --max-fps 60 --script res://network/server.gd -- --port "$HOST_PORT" >"$D/godot.log" 2>&1 & HOST_PID=$!
  for _ in $(seq 1 30); do
    test -f "$SEAL_HEARTBEAT_PATH" && break
    kill -0 "$HOST_PID" || exit 1
    sleep 1
  done
  test "$(cat "$SEAL_HEARTBEAT_PATH")" = ok
elif [ "$MODE" = container ]; then
  # The host-proxy variant intentionally binds only runner loopback. No
  # production domain, public ports, account store or DNS is used.
  backend=(docker compose -p "$TEST_PROJECT" -f "$HERE/compose.backend.yml")
  host=(docker compose -p "$TEST_PROJECT" -f "$HERE/compose.host-proxy.yml")
  "${backend[@]}" build game
  export SEAL_TEST_KEY_A="$("${backend[@]}" run --rm --no-deps game provision-key | grep -Ex '[0-9a-f]{64}')"
  export SEAL_TEST_KEY_B="$("${backend[@]}" run --rm --no-deps game provision-key | grep -Ex '[0-9a-f]{64}')"
  "${backend[@]}" run --rm --no-deps game validate-store
  "${host[@]}" up -d --wait game
  HOST_PORT=19080
else
  echo "SEAL_TEST_MODE must be native or container" >&2; exit 1
fi
test -n "$SEAL_TEST_KEY_A" && test -n "$SEAL_TEST_KEY_B" && test "$SEAL_TEST_KEY_A" != "$SEAL_TEST_KEY_B"
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=localhost' \
  -addext 'subjectAltName=IP:127.0.0.1,DNS:localhost' \
  -keyout "$D/tls.key" -out "$D/tls.crt" >/dev/null 2>&1
chmod 600 "$D/tls.key"
# Use the actual production HTTPS routing block. Only listener/cert/upstream
# are replaced for a private localhost fixture, never public ACME.
{
  cat <<LOCAL
{
 admin off
 auto_https off
}
https://127.0.0.1:19443 {
 bind 127.0.0.1
 tls $D/tls.crt $D/tls.key
LOCAL
  awk '/^\{\$SEAL_DOMAIN\} \{$/{on=1;next} on{print}' "$HERE/Caddyfile" |
    sed "s/127\.0\.0\.1:9080/127.0.0.1:$HOST_PORT/g"
} > "$D/Caddyfile"
XDG_DATA_HOME="$D/caddy-data" XDG_CONFIG_HOME="$D/caddy-config" "$CADDY_BIN" run --config "$D/Caddyfile" --adapter caddyfile >"$D/caddy.log" 2>&1 & PROXY_PID=$!
for _ in $(seq 1 25); do
  grep -q 'serving initial configuration' "$D/caddy.log" && break
  kill -0 "$PROXY_PID" || exit 1
  sleep 1
done
# Verified TLS: test the browser Origin policy with a real websocket
# handshake, not an unsafe certificate bypass or just an HTTP 200.
python3 - <<'PY'
import os, ssl, socket, secrets, base64
context=ssl.create_default_context(cafile=os.environ["SEAL_TEST_CERT"])
def request(origin, upgrade=True, path="/rpg"):
    with socket.create_connection(("127.0.0.1",19443),timeout=5) as raw:
        with context.wrap_socket(raw,server_hostname="127.0.0.1") as peer:
            headers=[f"GET {path} HTTP/1.1","Host: 127.0.0.1:19443",f"Origin: {origin}"]
            if upgrade:
                headers += ["Connection: Upgrade","Upgrade: websocket","Sec-WebSocket-Version: 13","Sec-WebSocket-Key: "+base64.b64encode(secrets.token_bytes(16)).decode()]
            peer.sendall(("\r\n".join(headers)+"\r\n\r\n").encode())
            chunks=b""
            while b"\r\n\r\n" not in chunks and len(chunks)<8192:
                piece=peer.recv(4096)
                if not piece:break
                chunks+=piece
            return chunks.split(b"\r\n",1)[0].split()[1]
allowed=os.environ["SEAL_WEB_ORIGIN"]
assert request(allowed)==b"101"
assert request("https://untrusted.invalid")==b"403"
assert request(allowed,upgrade=False)==b"404"
assert request(allowed,path="/unexpected")==b"404"
print("CADDY ORIGIN/PATH TESTS: 4/4 passed")
PY
timeout 75s "$GODOT_BIN" --headless --path "$PROJECT" --script res://tests/public_server_suite.gd | tee "$D/test.log"
grep -q 'PUBLIC WSS TESTS: 16/16 passed' "$D/test.log"

if [ "$MODE" = container ]; then
  # Exercise the actual non-root container backup/restore entrypoint.
  "${host[@]}" stop game
  mkdir "$D/backup"
  sudo chown 10001:10001 "$D/backup"
  sudo chmod 700 "$D/backup"
  backup_mount="$D/backup:/backup"
  "${backend[@]}" run --rm --no-deps -v "$backup_mount" game backup | tee "$D/backup.log"
  first="$(sed -n 's/^Private backup: //p' "$D/backup.log")"
  test -n "$first"
  before="$(sudo cat "$D/backup/$first.sha256")"
  # Change the store by provisioning an isolated test account, then recover.
  "${backend[@]}" run --rm --no-deps game provision-key | grep -Ex '[0-9a-f]{64}' >/dev/null
  "${backend[@]}" run --rm --no-deps -v "$backup_mount" game restore "$first"
  "${backend[@]}" run --rm --no-deps -v "$backup_mount" game backup | tee "$D/backup2.log"
  second="$(sed -n 's/^Private backup: //p' "$D/backup2.log")"
  test "$(sudo cat "$D/backup/$second.sha256")" = "$before"
  printf x | sudo tee -a "$D/backup/$first" >/dev/null
  if "${backend[@]}" run --rm --no-deps -v "$backup_mount" game restore "$first"; then echo "Tampered backup accepted" >&2; exit 1; fi
  "${backend[@]}" run --rm --no-deps game validate-store
  # Cleanup the private test backup folder created by the non-root UID.
  sudo rm -rf -- "$D/backup"
  echo "CONTAINER BACKUP/RESTORE TESTS: passed"
fi
