#!/bin/zsh
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")" && pwd)"
DOTNET_BIN="${DOTNET_BIN:-$HOME/.local/dotnet9/dotnet}"
DEFAULT_GODOT_BIN="/Applications/Godot.app/Contents/MacOS/Godot"
VENDORED_GODOT_BIN="$ROOT_DIR/vendor/Godot.app/Contents/MacOS/Godot"
if [ -z "${GODOT_BIN:-}" ]; then
  if [ -x "$VENDORED_GODOT_BIN" ]; then
    GODOT_BIN="$VENDORED_GODOT_BIN"
  else
    GODOT_BIN="$DEFAULT_GODOT_BIN"
  fi
fi
STS2_MANAGED_DIR="${STS2_MANAGED_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/Resources/data_sts2_macos_arm64}"
DIST_DIR="$ROOT_DIR/dist/MainMenuModManager"
DLL_OUT="$ROOT_DIR/src/bin/Release/net9.0/MainMenuModManager.dll"

"$DOTNET_BIN" build "$ROOT_DIR/src/MainMenuModManager.csproj" \
  -c Release \
  -p:Sts2ManagedDir="$STS2_MANAGED_DIR" \
  /nologo

mkdir -p "$DIST_DIR"
cp "$ROOT_DIR/mod_manifest.json" "$ROOT_DIR/pck_src/mod_manifest.json"
cp "$DLL_OUT" "$DIST_DIR/MainMenuModManager.dll"
cp "$ROOT_DIR/mod_manifest.json" "$DIST_DIR/mod_manifest.json"
cp "$ROOT_DIR/pck_src/MainMenuModManager/mod_image.png" "$DIST_DIR/mod_image.png"

"$GODOT_BIN" \
  --headless \
  --path "$ROOT_DIR" \
  --script "$ROOT_DIR/tools/pack.gd" \
  -- "$ROOT_DIR/pck_src" "$DIST_DIR/MainMenuModManager.pck"

if [ ! -f "$DIST_DIR/MainMenuModManager.pck" ]; then
  echo "Failed to build MainMenuModManager.pck" >&2
  exit 1
fi

echo "Built mod into $DIST_DIR"
