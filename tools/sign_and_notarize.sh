#!/usr/bin/env bash
set -euo pipefail

# Production macOS inside-out code signing (Hardened Runtime) + Apple Notarization & Stapling.
# Supports both:
#   1. Developer ID Application + Hardened Runtime + notarytool + stapler (commercial distribution)
#   2. Ad-hoc fallback (-) for local developer builds when no Developer ID is requested
#
# Usage:
#   ./tools/sign_and_notarize.sh <APP_PATH> [options]
#   ./tools/sign_and_notarize.sh --dmg-only <DMG_PATH> --identity <NAME|auto> [--notary-profile <NAME>]
#
# Options:
#   --identity NAME        Code signing identity (or env MACOS_SIGN_IDENTITY). Use "auto" to auto-detect Developer ID Application.
#   --notary-profile NAME  notarytool Keychain profile (or env APPLE_NOTARY_PROFILE) to notarize & staple
#   --dmg PATH             Also sign, notarize, and staple the given .dmg disk image
#   --dmg-only PATH        Sign, notarize, and staple only the given .dmg disk image (skip .app)
#   --entitlements PATH    Entitlements plist (default: tools/Entitlements.plist)
#   -h, --help             Show help

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ENTITLEMENTS_PATH="$SCRIPT_DIR/Entitlements.plist"
APP_PATH=""
IDENTITY="${MACOS_SIGN_IDENTITY:-}"
NOTARY_PROFILE="${APPLE_NOTARY_PROFILE:-}"
DMG_PATH=""
DMG_ONLY=0

while [[ $# -gt 0 ]]; do
  case "$1" in
    --identity) IDENTITY="$2"; shift 2 ;;
    --notary-profile) NOTARY_PROFILE="$2"; shift 2 ;;
    --dmg) DMG_PATH="$2"; shift 2 ;;
    --dmg-only) DMG_PATH="$2"; DMG_ONLY=1; shift 2 ;;
    --entitlements) ENTITLEMENTS_PATH="$2"; shift 2 ;;
    -h|--help)
      sed -n '1,21p' "$0"
      exit 0
      ;;
    -*)
      echo "Unknown option: $1" >&2
      exit 2
      ;;
    *)
      if [[ -z "$APP_PATH" ]]; then
        APP_PATH="$1"
        shift
      else
        echo "Unexpected argument: $1" >&2
        exit 2
      fi
      ;;
  esac
done

if [[ "$DMG_ONLY" -eq 0 ]]; then
  if [[ -z "$APP_PATH" || ! -d "$APP_PATH" ]]; then
    echo "Target .app bundle not found: '$APP_PATH'" >&2
    exit 1
  fi
  if [[ ! -f "$ENTITLEMENTS_PATH" ]]; then
    echo "Entitlements plist not found: $ENTITLEMENTS_PATH" >&2
    exit 1
  fi
  plutil -lint "$ENTITLEMENTS_PATH" >/dev/null
fi

# Auto-detect Developer ID Application certificate from login keychain when requested
if [[ "$IDENTITY" == "auto" ]]; then
  DETECTED="$(security find-identity -v -p codesigning 2>/dev/null \
    | sed -n 's/.*"\(Developer ID Application: [^"]*\)".*/\1/p' | head -n 1 || true)"
  if [[ -n "$DETECTED" ]]; then
    IDENTITY="$DETECTED"
    echo "==> Auto-detected Apple signing identity: $IDENTITY"
  else
    echo "No 'Developer ID Application' certificate found in Keychain." >&2
    echo "Install your Developer ID Application certificate in Keychain Access, or omit --identity for ad-hoc local signing." >&2
    exit 1
  fi
fi

if [[ "$DMG_ONLY" -eq 0 ]]; then
  chmod -R a+rX "$APP_PATH"
  # Strip stray extended attributes (FinderInfo/resource forks) that break codesign seal
  xattr -cr "$APP_PATH" 2>/dev/null || true

  if [[ -z "$IDENTITY" || "$IDENTITY" == "-" ]]; then
    echo "==> Signing $APP_PATH with local ad-hoc identity (-)..."
    codesign --force --deep --sign - "$APP_PATH"
    codesign --verify --deep --strict "$APP_PATH"
    plutil -lint "$APP_PATH/Contents/Info.plist" >/dev/null
    echo "[OK] Ad-hoc signature verified."
    exit 0
  fi

  echo "==> Signing $APP_PATH inside-out with Hardened Runtime ($IDENTITY)..."
  SIGN_LIB=(--force --timestamp --options runtime --sign "$IDENTITY")
  SIGN_EXEC=(--force --timestamp --options runtime --entitlements "$ENTITLEMENTS_PATH" --sign "$IDENTITY")

  # 1. Sign all nested dynamic libraries & bundles without executable entitlements
  while IFS= read -r -d '' item; do
    codesign "${SIGN_LIB[@]}" "$item"
  done < <(
    find "$APP_PATH/Contents" \
      \( -name "*.dylib" -o -name "*.so" -o -name "*.bundle" \) \
      -print0 2>/dev/null
  )

  while IFS= read -r -d '' fw; do
    codesign "${SIGN_LIB[@]}" "$fw"
  done < <(
    find "$APP_PATH/Contents/Frameworks" -maxdepth 2 -name "*.framework" -print0 2>/dev/null || true
  )

  # 2. Sign Mach-O executables with Unity Mono Hardened Runtime entitlements
  while IFS= read -r -d '' bin; do
    if file "$bin" | grep -q "Mach-O"; then
      codesign "${SIGN_EXEC[@]}" "$bin"
    fi
  done < <(
    find "$APP_PATH/Contents" -type f -perm +111 \
      ! -name "*.dylib" ! -name "*.so" ! -path "*/_CodeSignature/*" \
      -print0 2>/dev/null
  )

  # 3. Sign the outer .app bundle last
  codesign "${SIGN_EXEC[@]}" "$APP_PATH"

  echo "==> Verifying strict signature & Hardened Runtime..."
  codesign --verify --deep --strict --verbose=2 "$APP_PATH"
  codesign -dvv "$APP_PATH" 2>&1 | grep -E "Authority=|TeamIdentifier=|flags=" || true
  plutil -lint "$APP_PATH/Contents/Info.plist" >/dev/null

  if [[ -n "$NOTARY_PROFILE" ]]; then
    TMP_NOTARY_DIR="$(mktemp -d)"
    trap 'rm -rf "$TMP_NOTARY_DIR"' EXIT
    NOTARY_ZIP="$TMP_NOTARY_DIR/notarize.zip"

    echo "==> Packaging temporary archive for Apple notarization..."
    /usr/bin/ditto -c -k --sequesterRsrc --keepParent "$APP_PATH" "$NOTARY_ZIP"

    echo "==> Submitting .app to Apple Notary Service (profile: $NOTARY_PROFILE)..."
    xcrun notarytool submit "$NOTARY_ZIP" \
      --keychain-profile "$NOTARY_PROFILE" \
      --wait

    echo "==> Stapling & validating notarization ticket on $APP_PATH..."
    xcrun stapler staple "$APP_PATH"
    xcrun stapler validate "$APP_PATH"
    spctl --assess --type execute --verbose=4 "$APP_PATH" || true
    echo "[OK] .app signed, notarized, and stapled!"
  fi
fi

if [[ -n "$DMG_PATH" ]]; then
  if [[ -z "$IDENTITY" || "$IDENTITY" == "-" ]]; then
    echo "==> Skipping DMG Developer ID signing (ad-hoc mode)."
    exit 0
  fi
  if [[ ! -f "$DMG_PATH" ]]; then
    echo "DMG file not found: $DMG_PATH" >&2
    exit 1
  fi
  echo "==> Signing DMG installer: $DMG_PATH"
  codesign --force --timestamp --sign "$IDENTITY" "$DMG_PATH"
  codesign --verify --verbose=2 "$DMG_PATH"

  if [[ -n "$NOTARY_PROFILE" ]]; then
    echo "==> Submitting DMG to Apple Notary Service (profile: $NOTARY_PROFILE)..."
    xcrun notarytool submit "$DMG_PATH" \
      --keychain-profile "$NOTARY_PROFILE" \
      --wait
    echo "==> Stapling & validating notarization ticket on DMG..."
    xcrun stapler staple "$DMG_PATH"
    xcrun stapler validate "$DMG_PATH"
    spctl --assess --type open --context context:primary-signature --verbose=4 "$DMG_PATH" || true
    echo "[OK] DMG signed, notarized, and stapled!"
  fi
fi
