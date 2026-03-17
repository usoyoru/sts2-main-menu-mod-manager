#!/bin/zsh
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")" && pwd)"
STS2_MODS_DIR="${STS2_MODS_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods}"
TARGET_DIR="$STS2_MODS_DIR/MainMenuModManager"

"$ROOT_DIR/build.sh"

mkdir -p "$TARGET_DIR"
cp "$ROOT_DIR/dist/MainMenuModManager/MainMenuModManager.dll" "$TARGET_DIR/MainMenuModManager.dll"
cp "$ROOT_DIR/dist/MainMenuModManager/MainMenuModManager.pck" "$TARGET_DIR/MainMenuModManager.pck"
cp "$ROOT_DIR/dist/MainMenuModManager/mod_manifest.json" "$TARGET_DIR/mod_manifest.json"
cp "$ROOT_DIR/dist/MainMenuModManager/mod_image.png" "$TARGET_DIR/mod_image.png"

echo "Installed MainMenuModManager into $TARGET_DIR"
