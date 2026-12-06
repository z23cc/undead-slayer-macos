#!/usr/bin/env bash
set -euo pipefail

# One-time setup for commercial-grade macOS release security:
#   1. Generates an offline RSA-3072 key pair outside the git repo
#      (~/.config/undead-slayer/update_signing_private.pem, chmod 600)
#   2. Embeds ONLY the Base64 SPKI public key into Assets/_Project/Resources/Config/RemasterGameConfig.asset
#   3. Prints the exact one-command Apple Developer notarytool credential setup
#
# Usage:
#   ./tools/setup_release_keys.sh [--apply-config] [--force] [--key-dir PATH]

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
CONFIG_ASSET="$PROJECT_ROOT/Assets/_Project/Resources/Config/RemasterGameConfig.asset"
KEY_DIR="${UPDATE_KEY_DIR:-$HOME/.config/undead-slayer}"
APPLY_CONFIG=0
FORCE=0

while [[ $# -gt 0 ]]; do
  case "$1" in
    --apply-config) APPLY_CONFIG=1; shift ;;
    --force) FORCE=1; shift ;;
    --key-dir) KEY_DIR="$2"; shift 2 ;;
    -h|--help)
      sed -n '1,11p' "$0"
      exit 0
      ;;
    *)
      echo "Unknown option: $1" >&2
      exit 2
      ;;
  esac
done

PRIV_KEY="$KEY_DIR/update_signing_private.pem"
PUB_B64_FILE="$KEY_DIR/update_signing_public.b64"

mkdir -p "$KEY_DIR"
chmod 700 "$KEY_DIR"

if [[ -f "$PRIV_KEY" && "$FORCE" -eq 0 ]]; then
  echo "==> Existing RSA-3072 private key found (preserving): $PRIV_KEY"
else
  echo "==> Generating new RSA-3072 update signing key pair..."
  openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$PRIV_KEY"
  chmod 600 "$PRIV_KEY"
  echo "[OK] Private key saved securely outside git: $PRIV_KEY"
fi

PUB_B64="$(openssl pkey -in "$PRIV_KEY" -pubout -outform DER | base64 | tr -d '\n')"
printf '%s\n' "$PUB_B64" > "$PUB_B64_FILE"
chmod 644 "$PUB_B64_FILE"

echo "==> RSA-3072 Public Key (SPKI DER Base64):"
echo "    $PUB_B64"

if [[ "$APPLY_CONFIG" -eq 1 ]]; then
  if [[ ! -f "$CONFIG_ASSET" ]]; then
    echo "Config asset not found: $CONFIG_ASSET" >&2
    exit 1
  fi
  python3 - "$CONFIG_ASSET" "$PUB_B64" <<'PY'
import re, sys

path, pub_b64 = sys.argv[1], sys.argv[2]
txt = open(path, encoding="utf-8").read()
if re.search(r"^\s*updatePublicKeyBase64:.*$", txt, re.M):
    txt = re.sub(r"^(\s*updatePublicKeyBase64:).*$", rf"\1 {pub_b64}", txt, flags=re.M)
else:
    if not txt.endswith("\n"):
        txt += "\n"
    txt += f"  updatePublicKeyBase64: {pub_b64}\n"
open(path, "w", encoding="utf-8").write(txt)
print(f"[OK] Embedded public key into {path}")
PY
fi

cat <<EOF

==> Next step for Apple Developer ID Notarization (one-time per Mac):
  1. Ensure your "Developer ID Application" certificate is installed in Keychain Access:
       security find-identity -v -p codesigning
  2. Store your App-Specific Password in macOS Keychain under profile "undead-slayer-notary":
       xcrun notarytool store-credentials "undead-slayer-notary" \\
         --apple-id "<your-apple-id@email.com>" \\
         --team-id "<YOUR_10_CHAR_TEAM_ID>" \\
         --password "<xxxx-xxxx-xxxx-xxxx>"
  3. Back up your private update key safely (NEVER commit it to git):
       $PRIV_KEY
EOF
