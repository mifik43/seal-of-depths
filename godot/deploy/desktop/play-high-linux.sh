#!/bin/sh
# Copy beside the exported executable, or run with executable path as first arg.
set -eu
HERE=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
GAME=${1:-"$HERE/SealOfDepths.x86_64"}
if [ "$#" -gt 0 ]; then shift; fi
if [ ! -x "$GAME" ]; then
  printf '%s\n' "Export or copy the Linux build (SealOfDepths.x86_64) beside this script." >&2
  exit 1
fi
exec "$GAME" --rendering-method forward_plus --rendering-driver vulkan "$@"
