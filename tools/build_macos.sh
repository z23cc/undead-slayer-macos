#!/usr/bin/env bash
set -euo pipefail

# One-command headless native macOS Apple Silicon (ARM64 / Metal) build, code signing, notarization & DMG/ZIP packager.
# Usage:
#   ./tools/build_macos.sh
#   ./tools/build_macos.sh --launch
#   ./tools/build_macos.sh --optimize-assets
#   ./tools/build_macos.sh --test
#   ./tools/build_macos.sh --dmg
#   ./tools/build_macos.sh --zip
#   ./tools/build_macos.sh --sign-identity auto --notary-profile undead-slayer-notary --dmg --zip

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
UNITY_BIN="${UNITY_BIN:-/Applications/Unity/Hub/Editor/6000.6.12f1/Unity.app/Contents/MacOS/Unity}"
APP_PATH="$PROJECT_ROOT/Builds/UndeadSlayer.app"
DMG_PATH="$PROJECT_ROOT/Builds/UndeadSlayer-macOS-arm64.dmg"
ZIP_PATH="$PROJECT_ROOT/Builds/UndeadSlayer-macOS-arm64.zip"
LOG_PATH="$PROJECT_ROOT/Logs/build-macos.log"
OPT_LOG_PATH="$PROJECT_ROOT/Logs/optimize-macos-assets.log"
TEST_LOG_PATH="$PROJECT_ROOT/Logs/editmode-tests.log"
TEST_RESULTS_PATH="$PROJECT_ROOT/Logs/editmode-test-results.xml"

DO_LAUNCH=0
DO_OPTIMIZE=0
DO_TEST=0
DO_DMG=0
DO_ZIP=0
SIGN_IDENTITY="${MACOS_SIGN_IDENTITY:-}"
NOTARY_PROFILE="${APPLE_NOTARY_PROFILE:-}"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --launch) DO_LAUNCH=1; shift ;;
    --optimize-assets) DO_OPTIMIZE=1; shift ;;
    --test) DO_TEST=1; shift ;;
    --dmg) DO_DMG=1; shift ;;
    --zip) DO_ZIP=1; shift ;;
    --sign-identity) SIGN_IDENTITY="$2"; shift 2 ;;
    --notary-profile) NOTARY_PROFILE="$2"; shift 2 ;;
    -h|--help)
      sed -n '3,12p' "$0"
      exit 0
      ;;
    *)
      echo "Unknown option: $1" >&2
      exit 2
      ;;
  esac
done

if [[ ! -x "$UNITY_BIN" ]]; then
  echo "Unity Editor not found at: $UNITY_BIN" >&2
  echo "Set UNITY_BIN=/path/to/Unity and retry." >&2
  exit 1
fi

echo "==> Running pre-flight script & asset audit..."
python3 "$SCRIPT_DIR/audit_scripts.py"

mkdir -p "$PROJECT_ROOT/Logs" "$PROJECT_ROOT/Builds"

if [[ "$DO_OPTIMIZE" -eq 1 ]]; then
  echo "==> Running macOS Metal asset optimization (BC7 textures + Vorbis/Streaming audio)..."
  "$UNITY_BIN" \
    -batchmode -nographics -quit \
    -projectPath "$PROJECT_ROOT" \
    -buildTarget OSXUniversal \
    -executeMethod OptimizeMacOSAssets.PerformOptimization \
    -logFile "$OPT_LOG_PATH"
  grep "\[OptimizeMacOSAssets\]" "$OPT_LOG_PATH" || true
fi

if [[ "$DO_TEST" -eq 1 ]]; then
  echo "==> Running Unity 6 EditMode test suite..."
  rm -f "$TEST_RESULTS_PATH"
  "$UNITY_BIN" \
    -batchmode -nographics \
    -projectPath "$PROJECT_ROOT" \
    -runTests -testPlatform EditMode \
    -testResults "$TEST_RESULTS_PATH" \
    -logFile "$TEST_LOG_PATH"
  if [[ -f "$TEST_RESULTS_PATH" ]]; then
    grep -oE 'total="[0-9]+" passed="[0-9]+" failed="[0-9]+"' "$TEST_RESULTS_PATH" | head -n 1 || true
  fi
fi

echo "==> Building native macOS ARM64 (Metal) .app with Unity 6 (6000.6.12f1)..."
"$UNITY_BIN" \
  -batchmode -nographics -quit \
  -projectPath "$PROJECT_ROOT" \
  -buildTarget OSXUniversal \
  -executeMethod BuildMacOS.PerformBuild \
  -logFile "$LOG_PATH"

if [[ ! -d "$APP_PATH" ]]; then
  echo "Build finished without producing: $APP_PATH" >&2
  exit 1
fi

# Sign (Developer ID + Hardened Runtime or local ad-hoc) and optionally notarize + staple .app BEFORE zip/dmg packaging
SIGN_ARGS=()
if [[ -n "$SIGN_IDENTITY" ]]; then
  SIGN_ARGS+=(--identity "$SIGN_IDENTITY")
fi
if [[ -n "$NOTARY_PROFILE" ]]; then
  SIGN_ARGS+=(--notary-profile "$NOTARY_PROFILE")
fi
"$SCRIPT_DIR/sign_and_notarize.sh" "$APP_PATH" "${SIGN_ARGS[@]}"

echo "==> Build succeeded: $APP_PATH"
du -sh "$APP_PATH"
echo "==> Verifying native Mach-O architecture:"
MAIN_BIN="$(find "$APP_PATH/Contents/MacOS" -maxdepth 1 -type f -perm +111 | head -n 1)"
if [[ -n "$MAIN_BIN" ]]; then
  file "$MAIN_BIN"
fi

if [[ "$DO_ZIP" -eq 1 ]]; then
  echo "==> Packaging ditto ZIP archive for in-app macOS auto-updater..."
  rm -f "$ZIP_PATH"
  /usr/bin/ditto -c -k --sequesterRsrc --keepParent "$APP_PATH" "$ZIP_PATH"
  echo "==> ZIP ready: $ZIP_PATH"
  du -sh "$ZIP_PATH"
fi

if [[ "$DO_DMG" -eq 1 ]]; then
  echo "==> Packaging compressed macOS DMG installer..."
  STAGING_DIR="$(mktemp -d)"
  trap 'rm -rf "$STAGING_DIR"' EXIT
  cp -R "$APP_PATH" "$STAGING_DIR/UndeadSlayer.app"
  ln -s /Applications "$STAGING_DIR/Applications"
  rm -f "$DMG_PATH"
  if diskutil image create from --help >/dev/null 2>&1; then
    diskutil image create from \
      --format UDZO \
      --volumeName "Undead Slayer macOS" \
      "$STAGING_DIR" \
      "$DMG_PATH" >/dev/null
  else
    hdiutil create \
      -volname "Undead Slayer macOS" \
      -srcfolder "$STAGING_DIR" \
      -ov -format UDZO \
      "$DMG_PATH" >/dev/null
  fi

  if [[ -n "$SIGN_IDENTITY" && "$SIGN_IDENTITY" != "-" ]]; then
    "$SCRIPT_DIR/sign_and_notarize.sh" --dmg-only "$DMG_PATH" "${SIGN_ARGS[@]}"
  fi

  echo "==> DMG ready: $DMG_PATH"
  du -sh "$DMG_PATH"
fi

if [[ "$DO_LAUNCH" -eq 1 ]]; then
  echo "==> Launching $APP_PATH..."
  open "$APP_PATH"
fi
