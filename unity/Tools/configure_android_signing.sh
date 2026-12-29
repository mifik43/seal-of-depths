#!/usr/bin/env bash
# Run once on the owner's trusted PC, not in CI. Never print or commit signing secrets.
set -euo pipefail
umask 077
REPO=mifik43/seal-of-depths
DIR="${HOME}/.local/share/seal-of-depths-signing"
for c in gh keytool openssl base64 sha256sum; do command -v "$c" >/dev/null || { echo "Не установлен $c" >&2; exit 1; }; done
gh auth status --hostname github.com >/dev/null 2>&1 || { echo "Сначала выполните gh auth login"; exit 1; }
mkdir -p "$DIR"; chmod 700 "$DIR"
KEY="$DIR/seal-mobile.p12"; PASS="$DIR/signing-password"
if [[ ! -e "$KEY" && ! -e "$PASS" ]]; then
  openssl rand -hex 32 > "$PASS"
  keytool -genkeypair -noprompt -storetype PKCS12 -keystore "$KEY" -storepass:file "$PASS"     -keypass:file "$PASS" -alias seal-mobile -keyalg RSA -keysize 3072 -validity 10000     -dname 'CN=Seal of Depths Mobile, O=Seal of Depths'
elif [[ ! -s "$KEY" || ! -s "$PASS" ]]; then
  echo "Неполная пара ключ/пароль. Не создавайте другой ключ; восстановите резервную копию." >&2; exit 1
fi
chmod 600 "$KEY" "$PASS"
fingerprint="$(keytool -exportcert -alias seal-mobile -keystore "$KEY" -storepass:file "$PASS" | sha256sum | cut -d' ' -f1)"
[[ "$fingerprint" =~ ^[0-9a-f]{64}$ ]] || exit 1
# Existing fingerprint is a public pin; never silently replace the installed app's key.
if old="$(gh variable get SEAL_ANDROID_SIGN_CERT_SHA256 --repo "$REPO" 2>/dev/null)"; then
  [[ "$old" == "$fingerprint" ]] || { echo "Ключ отличается от существующего сертификата. Остановлено." >&2; exit 1; }
fi
base64 -w0 "$KEY" | gh secret set SEAL_ANDROID_KEYSTORE --repo "$REPO"
gh secret set SEAL_ANDROID_SIGN_PASSWORD --repo "$REPO" < "$PASS"
gh variable set SEAL_ANDROID_SIGN_CERT_SHA256 --repo "$REPO" --body "$fingerprint"
gh variable set SEAL_AUTOPUBLISH_SIGNED --repo "$REPO" --body true
printf 'Готово. Сертификат SHA-256: %s\n' "$fingerprint"
printf 'Сделайте защищённую резервную копию %s (ключ и пароль). Не отправляйте их в чат.\n' "$DIR"
