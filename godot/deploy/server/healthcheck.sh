#!/bin/sh
set -eu
file=/tmp/seal-heartbeat
test -f "$file" && test "$(cat "$file")" = ok
now="$(date +%s)"
stamp="$(stat -c %Y "$file")"
test "$stamp" -le "$now" && test "$((now-stamp))" -le 15
