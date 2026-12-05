#!/usr/bin/env bash
set -euo pipefail

# One-command headless native macOS Apple Silicon (ARM64 / Metal) build
# Usage:
#   ./tools/build_macos.sh
#   ./tools/build_macos.sh --launch

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
UNITY_BIN="${UNITY_BIN:-/Applications/Unity/Hub/Editor/6000.6.12f1/Unity.app/Contents/MacOS/Unity}"
APP_PATH="$PROJECT_ROOT/Builds/UndeadSlayer.app"
LOG_PATH="$PROJECT_ROOT/Logs/build-macos.log"

DO_LAUNCH=0
while [[ $# -gt 0 ]]; do
  case "$1" in
    --launch) DO_LAUNCH=1; shift ;;
    -h|--help)
      sed -n '3,7p' "$0"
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

# Ad-hoc codesign cleanly so macOS Gatekeeper / Apple Silicon executes without signature errors
codesign --force --deep --sign - "$APP_PATH" >/dev/null 2>&1 || true

echo "==> Build succeeded: $APP_PATH"
du -sh "$APP_PATH"
echo "==> Verifying native Mach-O architecture:"
MAIN_BIN="$(find "$APP_PATH/Contents/MacOS" -maxdepth 1 -type f -perm +111 | head -n 1)"
if [[ -n "$MAIN_BIN" ]]; then
  file "$MAIN_BIN"
fi

if [[ "$DO_LAUNCH" -eq 1 ]]; then
  echo "==> Launching $APP_PATH..."
  open "$APP_PATH"
fi
