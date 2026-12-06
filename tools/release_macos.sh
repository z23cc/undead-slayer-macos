#!/usr/bin/env bash
set -euo pipefail

# Commercial-grade macOS release packager & GitHub Releases publisher for Undead Slayer macOS.
# Features:
#   - Apple Developer ID Hardened Runtime inside-out signing + Apple notarization & stapling (.app + .dmg)
#   - Offline RSA-3072 SHA-256 cryptographic manifest signing
#   - Automatic file-level Delta Patch (.zip) against previous release snapshot (Builds/prev/)
#   - Stable / Beta channel support + CDN-cached update-manifest.json (zero GitHub API rate limits)
#
# Usage:
#   ./tools/release_macos.sh [VERSION] [options]
#
# Options:
#   --sign [IDENTITY]     Sign with Developer ID Application (default: "auto" when flag passed, or env MACOS_SIGN_IDENTITY)
#   --notarize [PROFILE]  Notarize & staple with notarytool Keychain profile (default: "undead-slayer-notary", or env APPLE_NOTARY_PROFILE)
#   --channel NAME        Release channel: stable (default) or beta
#   --prev-app PATH       Previous .app bundle for delta patch generation (default: auto-uses Builds/prev/UndeadSlayer.app if present)
#   --no-delta            Skip delta patch generation
#   --private-key PATH    RSA-3072 private key PEM (default: ~/.config/undead-slayer/update_signing_private.pem)
#   --notes-zh TEXT       Chinese release notes shown inside the game updater modal
#   --notes-en TEXT       English release notes shown inside the game updater modal
#   --notes-file PATH     Markdown file used as GitHub Release description
#   --repo OWNER/REPO     GitHub repository (default: z23cc/undead-slayer-macos)
#   --skip-test           Skip Unity EditMode tests
#   --draft               Create GitHub Release as draft
#   --dry-run             Build, verify, sign manifest, and generate artifacts locally without tagging or uploading
#   -h, --help            Show this help

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
VERSION_FILE="$PROJECT_ROOT/VERSION"
BUILDS_DIR="$PROJECT_ROOT/Builds"
APP_PATH="$BUILDS_DIR/UndeadSlayer.app"
DMG_PATH="$BUILDS_DIR/UndeadSlayer-macOS-arm64.dmg"
ZIP_PATH="$BUILDS_DIR/UndeadSlayer-macOS-arm64.zip"
MANIFEST_PATH="$BUILDS_DIR/update-manifest.json"
SUMS_PATH="$BUILDS_DIR/SHA256SUMS.txt"
PREV_DIR="$BUILDS_DIR/prev"

REPO="z23cc/undead-slayer-macos"
TARGET_VERSION=""
CHANNEL="stable"
SIGN_IDENTITY="${MACOS_SIGN_IDENTITY:-}"
NOTARY_PROFILE="${APPLE_NOTARY_PROFILE:-}"
PRIVATE_KEY="${UPDATE_PRIVATE_KEY:-$HOME/.config/undead-slayer/update_signing_private.pem}"
PREV_APP=""
NO_DELTA=0
NOTES_ZH=""
NOTES_EN=""
NOTES_FILE=""
SKIP_TEST=0
IS_DRAFT=0
DRY_RUN=0

while [[ $# -gt 0 ]]; do
  case "$1" in
    --sign)
      if [[ $# -ge 2 && "$2" != -* ]]; then
        SIGN_IDENTITY="$2"; shift 2
      else
        SIGN_IDENTITY="auto"; shift
      fi
      ;;
    --notarize)
      if [[ $# -ge 2 && "$2" != -* ]]; then
        NOTARY_PROFILE="$2"; shift 2
      else
        NOTARY_PROFILE="undead-slayer-notary"; shift
      fi
      ;;
    --channel) CHANNEL="$2"; shift 2 ;;
    --prev-app) PREV_APP="$2"; shift 2 ;;
    --no-delta) NO_DELTA=1; shift ;;
    --private-key) PRIVATE_KEY="$2"; shift 2 ;;
    --notes-zh) NOTES_ZH="$2"; shift 2 ;;
    --notes-en) NOTES_EN="$2"; shift 2 ;;
    --notes-file) NOTES_FILE="$2"; shift 2 ;;
    --repo) REPO="$2"; shift 2 ;;
    --skip-test) SKIP_TEST=1; shift ;;
    --draft) IS_DRAFT=1; shift ;;
    --dry-run) DRY_RUN=1; shift ;;
    -h|--help)
      sed -n '1,29p' "$0"
      exit 0
      ;;
    -*)
      echo "Unknown option: $1" >&2
      exit 2
      ;;
    *)
      if [[ -z "$TARGET_VERSION" ]]; then
        TARGET_VERSION="${1#v}"
        shift
      else
        echo "Unexpected positional argument: $1" >&2
        exit 2
      fi
      ;;
  esac
done

if [[ "$CHANNEL" != "stable" && "$CHANNEL" != "beta" ]]; then
  echo "Invalid --channel '$CHANNEL'. Expected 'stable' or 'beta'." >&2
  exit 2
fi

if [[ -n "$NOTARY_PROFILE" && -z "$SIGN_IDENTITY" ]]; then
  SIGN_IDENTITY="auto"
fi

if [[ -z "$TARGET_VERSION" ]]; then
  if [[ -f "$VERSION_FILE" ]]; then
    TARGET_VERSION="$(tr -d '[:space:]' < "$VERSION_FILE")"
  else
    echo "No VERSION provided and $VERSION_FILE not found." >&2
    exit 1
  fi
fi

if [[ ! "$TARGET_VERSION" =~ ^([0-9]+)\.([0-9]+)\.([0-9]+)$ ]]; then
  echo "Invalid SemVer version '$TARGET_VERSION'. Expected MAJOR.MINOR.PATCH (e.g., 3.2.0)." >&2
  exit 1
fi

MAJOR="${BASH_REMATCH[1]}"
MINOR="${BASH_REMATCH[2]}"
PATCH="${BASH_REMATCH[3]}"
BUILD_NUMBER=$((10#$MAJOR * 1000000 + 10#$MINOR * 1000 + 10#$PATCH))
TAG_NAME="v$TARGET_VERSION"
if [[ "$CHANNEL" == "beta" ]]; then
  TAG_NAME="v${TARGET_VERSION}-beta"
fi

if [[ -z "$NOTES_ZH" ]]; then
  NOTES_ZH="• macOS 原生版本 $TAG_NAME 更新\n• 包含性能优化与体验改进"
fi
if [[ -z "$NOTES_EN" ]]; then
  NOTES_EN="• Undead Slayer macOS $TAG_NAME release\n• Includes stability and gameplay improvements"
fi

if [[ "$DRY_RUN" -eq 0 ]]; then
  if ! command -v gh >/dev/null 2>&1; then
    echo "GitHub CLI (gh) not found. Install via 'brew install gh' or pass --dry-run." >&2
    exit 1
  fi
  if ! gh auth status >/dev/null 2>&1; then
    echo "GitHub CLI is not authenticated. Run 'gh auth login' first (or pass --dry-run)." >&2
    exit 1
  fi
  CURRENT_FILE_VER="$(tr -d '[:space:]' < "$VERSION_FILE" 2>/dev/null || true)"
  if [[ "$CURRENT_FILE_VER" != "$TARGET_VERSION" ]]; then
    echo "VERSION file currently contains '$CURRENT_FILE_VER', updating to '$TARGET_VERSION'."
    printf '%s\n' "$TARGET_VERSION" > "$VERSION_FILE"
    echo "Commit the updated VERSION file first, then re-run ./tools/release_macos.sh $TARGET_VERSION." >&2
    exit 1
  fi
fi

echo "==> Preparing release $TAG_NAME (build=$BUILD_NUMBER, channel=$CHANNEL, sign=${SIGN_IDENTITY:-ad-hoc}, notary=${NOTARY_PROFILE:-off}, dry_run=$DRY_RUN)"

BUILD_ARGS=(--dmg --zip)
if [[ "$SKIP_TEST" -eq 0 ]]; then
  BUILD_ARGS=(--test "${BUILD_ARGS[@]}")
fi
if [[ -n "$SIGN_IDENTITY" ]]; then
  BUILD_ARGS+=(--sign-identity "$SIGN_IDENTITY")
fi
if [[ -n "$NOTARY_PROFILE" ]]; then
  BUILD_ARGS+=(--notary-profile "$NOTARY_PROFILE")
fi

APP_VERSION="$TARGET_VERSION" APP_BUILD_NUMBER="$BUILD_NUMBER" \
  "$SCRIPT_DIR/build_macos.sh" "${BUILD_ARGS[@]}"

if [[ ! -f "$ZIP_PATH" || ! -f "$DMG_PATH" ]]; then
  echo "Expected build artifacts missing: $ZIP_PATH / $DMG_PATH" >&2
  exit 1
fi

ZIP_SHA256="$(shasum -a 256 "$ZIP_PATH" | awk '{print $1}')"
DMG_SHA256="$(shasum -a 256 "$DMG_PATH" | awk '{print $1}')"
ZIP_SIZE="$(stat -f%z "$ZIP_PATH")"
PUBLISHED_AT="$(date -u +%Y-%m-%dT%H:%M:%SZ)"

# Optional Delta Patch generation against previous release bundle
DELTA_PATH=""
DELTA_FROM_VER=""
DELTA_FROM_BUILD=0
DELTA_SHA256=""
DELTA_SIZE=0

if [[ "$NO_DELTA" -eq 0 ]]; then
  if [[ -z "$PREV_APP" && -d "$PREV_DIR/UndeadSlayer.app" ]]; then
    PREV_APP="$PREV_DIR/UndeadSlayer.app"
  fi
  if [[ -n "$PREV_APP" && -d "$PREV_APP" ]]; then
    PREV_PLIST="$PREV_APP/Contents/Info.plist"
    if [[ -f "$PREV_PLIST" ]]; then
      PREV_VER="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$PREV_PLIST" 2>/dev/null || true)"
      PREV_BLD="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$PREV_PLIST" 2>/dev/null || echo 0)"
      if [[ -n "$PREV_VER" && ( "$PREV_VER" != "$TARGET_VERSION" || "$PREV_BLD" != "$BUILD_NUMBER" ) ]]; then
        CANDIDATE_DELTA="$BUILDS_DIR/UndeadSlayer-delta-${PREV_VER}-to-${TARGET_VERSION}.zip"
        echo "==> Building incremental delta patch: v$PREV_VER ($PREV_BLD) -> v$TARGET_VERSION ($BUILD_NUMBER)..."
        DELTA_JSON="$(python3 "$SCRIPT_DIR/build_delta.py" \
          --old "$PREV_APP" \
          --new "$APP_PATH" \
          --from-version "$PREV_VER" \
          --from-build "$PREV_BLD" \
          --to-version "$TARGET_VERSION" \
          --to-build "$BUILD_NUMBER" \
          --full-zip-size "$ZIP_SIZE" \
          --out "$CANDIDATE_DELTA")"
        echo "    $DELTA_JSON"
        DELTA_SKIPPED="$(python3 -c 'import json,sys; print(1 if json.loads(sys.argv[1])["skipped"] else 0)' "$DELTA_JSON")"
        if [[ "$DELTA_SKIPPED" -eq 0 ]]; then
          DELTA_PATH="$CANDIDATE_DELTA"
          DELTA_FROM_VER="$PREV_VER"
          DELTA_FROM_BUILD="$PREV_BLD"
          DELTA_SIZE="$(python3 -c 'import json,sys; print(json.loads(sys.argv[1])["sizeBytes"])' "$DELTA_JSON")"
          DELTA_SHA256="$(python3 -c 'import json,sys; print(json.loads(sys.argv[1])["sha256"])' "$DELTA_JSON")"
        fi
      fi
    fi
  fi
fi

# RSA-3072 SHA-256 asymmetric signature over canonical manifest payload
MANIFEST_SIG=""
if [[ -f "$PRIVATE_KEY" ]]; then
  echo "==> Signing update manifest with RSA-3072 private key ($PRIVATE_KEY)..."
  CANONICAL_TMP="$(mktemp)"
  SIG_BIN_TMP="$(mktemp)"
  python3 - "$CANONICAL_TMP" "$TARGET_VERSION" "$BUILD_NUMBER" "$CHANNEL" "13.0" \
    "$ZIP_SHA256" "$ZIP_SIZE" "$DMG_SHA256" "$DELTA_FROM_VER" "$DELTA_FROM_BUILD" "$DELTA_SHA256" "$DELTA_SIZE" <<'PY'
import sys

(
    out_path, ver, bld, ch, min_os, zip_sha, zip_sz, dmg_sha,
    d_from, d_from_bld, d_sha, d_sz
) = sys.argv[1:]

payload = (
    "undead-slayer-update-v2\n"
    f"version={ver}\n"
    f"build={bld}\n"
    f"channel={ch.lower()}\n"
    f"minMacOS={min_os}\n"
    f"zipSha256={zip_sha.lower()}\n"
    f"zipSize={zip_sz}\n"
    f"dmgSha256={dmg_sha.lower()}\n"
    f"deltaFrom={d_from}\n"
    f"deltaFromBuild={d_from_bld}\n"
    f"deltaSha256={d_sha.lower()}\n"
    f"deltaSize={d_sz}\n"
)
with open(out_path, "wb") as f:
    f.write(payload.encode("utf-8"))
PY
  openssl dgst -sha256 -sign "$PRIVATE_KEY" -out "$SIG_BIN_TMP" "$CANONICAL_TMP"
  MANIFEST_SIG="$(base64 < "$SIG_BIN_TMP" | tr -d '\n')"
  rm -f "$CANONICAL_TMP" "$SIG_BIN_TMP"
  echo "[OK] RSA-3072 signature generated (${#MANIFEST_SIG} base64 chars)."
else
  echo "[WARN] RSA-3072 private key not found at $PRIVATE_KEY — manifest will be unsigned."
  echo "       Run './tools/setup_release_keys.sh --apply-config' once to enable cryptographic manifest signing."
fi

{
  printf '%s  %s\n' "$ZIP_SHA256" "$(basename "$ZIP_PATH")"
  printf '%s  %s\n' "$DMG_SHA256" "$(basename "$DMG_PATH")"
  if [[ -n "$DELTA_PATH" && -f "$DELTA_PATH" ]]; then
    printf '%s  %s\n' "$DELTA_SHA256" "$(basename "$DELTA_PATH")"
  fi
} > "$SUMS_PATH"

DELTA_URL=""
if [[ -n "$DELTA_PATH" && -f "$DELTA_PATH" ]]; then
  DELTA_URL="https://github.com/${REPO}/releases/download/${TAG_NAME}/$(basename "$DELTA_PATH")"
fi

python3 - "$MANIFEST_PATH" "$TARGET_VERSION" "$BUILD_NUMBER" "$CHANNEL" "$REPO" "$TAG_NAME" \
  "$ZIP_SIZE" "$ZIP_SHA256" "$DMG_SHA256" "$DELTA_FROM_VER" "$DELTA_FROM_BUILD" "$DELTA_URL" "$DELTA_SIZE" "$DELTA_SHA256" \
  "$MANIFEST_SIG" "$PUBLISHED_AT" "$NOTES_ZH" "$NOTES_EN" <<'PY'
import json
import sys

(
    manifest_path, version, build_num, channel, repo, tag_name,
    zip_size, zip_sha256, dmg_sha256,
    delta_from_ver, delta_from_bld, delta_url, delta_size, delta_sha256,
    signature, published_at, notes_zh, notes_en
) = sys.argv[1:]

base_dl = f"https://github.com/{repo}/releases/download/{tag_name}"
manifest = {
    "version": version,
    "build": int(build_num),
    "channel": channel,
    "minMacOS": "13.0",
    "zipUrl": f"{base_dl}/UndeadSlayer-macOS-arm64.zip",
    "dmgUrl": f"{base_dl}/UndeadSlayer-macOS-arm64.dmg",
    "releaseUrl": f"https://github.com/{repo}/releases/tag/{tag_name}",
    "sizeBytes": int(zip_size),
    "sha256": zip_sha256,
    "dmgSha256": dmg_sha256,
    "deltaFromVersion": delta_from_ver,
    "deltaFromBuild": int(delta_from_bld),
    "deltaUrl": delta_url,
    "deltaSizeBytes": int(delta_size),
    "deltaSha256": delta_sha256,
    "signature": signature,
    "publishedAt": published_at,
    "notes_zh": notes_zh.replace("\\n", "\n"),
    "notes_en": notes_en.replace("\\n", "\n"),
}

assert len(manifest["sha256"]) == 64
assert len(manifest["dmgSha256"]) == 64
assert manifest["sizeBytes"] > 0
assert manifest["zipUrl"].startswith("https://github.com/")

with open(manifest_path, "w", encoding="utf-8") as f:
    json.dump(manifest, f, ensure_ascii=False, indent=2)
    f.write("\n")

print(f"[OK] Generated {manifest_path}")
PY

UPLOAD_FILES=("$DMG_PATH" "$ZIP_PATH" "$MANIFEST_PATH" "$SUMS_PATH")
if [[ -n "$DELTA_PATH" && -f "$DELTA_PATH" ]]; then
  UPLOAD_FILES+=("$DELTA_PATH")
fi

echo "==> Release artifacts ready:"
ls -lh "${UPLOAD_FILES[@]}"

if [[ "$DRY_RUN" -eq 1 ]]; then
  echo "==> [DRY RUN] update-manifest.json preview:"
  cat "$MANIFEST_PATH"
  echo "==> [DRY RUN] Skipped git tag and GitHub Release upload."
  exit 0
fi

if ! git -C "$PROJECT_ROOT" rev-parse -q --verify "refs/tags/$TAG_NAME" >/dev/null; then
  echo "==> Creating annotated git tag $TAG_NAME..."
  git -C "$PROJECT_ROOT" tag -a "$TAG_NAME" -m "Release $TAG_NAME"
fi

echo "==> Pushing tag $TAG_NAME to origin..."
git -C "$PROJECT_ROOT" push origin "$TAG_NAME"

GH_ARGS=(
  release create "$TAG_NAME"
  "${UPLOAD_FILES[@]}"
  --repo "$REPO"
  --title "Undead Slayer macOS $TAG_NAME"
)

if [[ "$IS_DRAFT" -eq 1 ]]; then
  GH_ARGS+=(--draft)
fi
if [[ "$CHANNEL" == "beta" ]]; then
  GH_ARGS+=(--prerelease)
fi

if [[ -n "$NOTES_FILE" ]]; then
  GH_ARGS+=(--notes-file "$NOTES_FILE")
else
  BODY="$(printf '## 更新说明 / Release Notes\n\n%b\n\n---\n\n%b\n\n### 校验信息 / Checksums\n- ZIP SHA-256: `%s`\n- DMG SHA-256: `%s`\n' "$NOTES_ZH" "$NOTES_EN" "$ZIP_SHA256" "$DMG_SHA256")"
  GH_ARGS+=(--notes "$BODY")
fi

echo "==> Publishing GitHub Release $TAG_NAME..."
gh "${GH_ARGS[@]}"

# For Beta channel, also refresh the floating 'beta' release tag's update-manifest.json so Beta testers discover it automatically
if [[ "$CHANNEL" == "beta" && "$IS_DRAFT" -eq 0 ]]; then
  if gh release view beta --repo "$REPO" >/dev/null 2>&1; then
    gh release upload beta "$MANIFEST_PATH" --repo "$REPO" --clobber
  else
    gh release create beta "$MANIFEST_PATH" --repo "$REPO" --prerelease --title "Beta Channel Feed" --notes "Floating beta channel manifest feed."
  fi
fi

# Snapshot released .app locally under gitignored Builds/prev/ so the next release automatically builds a tiny delta patch!
rm -rf "$PREV_DIR"
mkdir -p "$PREV_DIR"
/bin/cp -cR "$APP_PATH" "$PREV_DIR/UndeadSlayer.app" 2>/dev/null || /bin/cp -R "$APP_PATH" "$PREV_DIR/UndeadSlayer.app"

echo "==> Published! Auto-updater manifest endpoint:"
if [[ "$CHANNEL" == "beta" ]]; then
  echo "    https://github.com/$REPO/releases/download/beta/update-manifest.json"
else
  echo "    https://github.com/$REPO/releases/latest/download/update-manifest.json"
fi
