#!/bin/sh
set -eu
# Values interpolate in Caddyfile; reject whitespace, schemes in hostnames,
# wildcard origins or arbitrary config syntax.
case "${SEAL_DOMAIN:-}" in *[!A-Za-z0-9.-]*) echo "Invalid SEAL_DOMAIN" >&2; exit 1 ;; esac
case "${SEAL_WEB_ORIGIN:-}" in *[!A-Za-z0-9.:/-]*) echo "Invalid SEAL_WEB_ORIGIN" >&2; exit 1 ;; esac
case "${SEAL_ACME_EMAIL:-}" in *[!A-Za-z0-9._+%@-]*) echo "Invalid SEAL_ACME_EMAIL" >&2; exit 1 ;; esac
printf '%s\n' "${SEAL_DOMAIN:-}" | grep -Eq '^([A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z][A-Za-z0-9-]{1,62}$' || { echo "Invalid SEAL_DOMAIN" >&2; exit 1; }
printf '%s\n' "${SEAL_WEB_ORIGIN:-}" | grep -Eq '^https://([A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z][A-Za-z0-9-]{1,62}(:[0-9]{1,5})?$' || { echo "Invalid SEAL_WEB_ORIGIN" >&2; exit 1; }
printf '%s\n' "${SEAL_ACME_EMAIL:-}" | grep -Eq '^[A-Za-z0-9._+%-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,63}$' || { echo "Invalid SEAL_ACME_EMAIL" >&2; exit 1; }
exec caddy run --config /etc/caddy/Caddyfile --adapter caddyfile
