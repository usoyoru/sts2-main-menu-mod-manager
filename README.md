# Main Menu Mod Manager

An unofficial Slay the Spire 2 mod that adds a `Mod管理 / Mod Manager` entry to the main menu and extends the game's native modding screen instead of replacing it.

This repository is for the source code only. It is not affiliated with Mega Crit, and it does not redistribute proprietary game files.

## In-Game Screenshot

The mod keeps the game's native modding UI and adds small quality-of-life controls on top of it.

![Main Menu Mod Manager in-game screenshot](docs/assets/mod-manager-screenshot.png)

## Cover Art

![Main Menu Mod Manager showcase](docs/assets/showcase.png)

## Features

- adds a main-menu entry that opens the built-in modding screen
- keeps the native mod list and native mod details panel
- adds `保存并重启 / Save & Restart` for enable-disable changes
- keeps `Vanilla` as the default skin and lets players switch to themed skins
- protects the manager mod from being disabled accidentally
- stays intentionally small so it is easy to maintain and publish

## Current Themes

- Vanilla
- Regent
- Defect
- Ironclad

## Requirements

- Slay the Spire 2
- `.NET 9`
- Godot `4.5.1`

The helper scripts are currently macOS-oriented because the default game paths in this repo point at the macOS app bundle.

## Install From Release

Recommended for normal players.

1. Download the [latest release](https://github.com/usoyoru/sts2-main-menu-mod-manager/releases/latest).
2. Extract the release zip. You should get a `MainMenuModManager` folder.
3. Copy the whole `MainMenuModManager` folder into the game's `mods` directory.

macOS Steam default path:

```bash
~/Library/Application\ Support/Steam/steamapps/common/Slay\ the\ Spire\ 2/SlayTheSpire2.app/Contents/MacOS/mods/
```

Files that should stay together inside that folder:

- `MainMenuModManager.dll`
- `MainMenuModManager.pck`
- `mod_manifest.json`
- `mod_image.png`

4. Launch the game.
5. Open `Mod管理 / Mod Manager` from the main menu.
6. When you enable or disable mods, click `保存并重启 / Save & Restart` to apply changes.

## Build From Source

```bash
./build.sh
```

Optional environment variables:

- `DOTNET_BIN`: path to `dotnet`
- `GODOT_BIN`: path to the Godot binary
- `STS2_MANAGED_DIR`: path to the game's managed DLL directory

To keep the repository GitHub-friendly, large local tooling is ignored by git. If you do not want to install Godot globally, you can still keep a local compatible build at `vendor/Godot.app`; `build.sh` will prefer it automatically when present.

## Install Built Files Locally

```bash
./install.sh
```

Optional environment variable:

- `STS2_MODS_DIR`: path to the game's `mods` directory

This uses the same default macOS Steam path as the release installation above.

## Project Layout

- [src/MainFile.cs](src/MainFile.cs): runtime injection logic
- [build.sh](build.sh): local build script
- [install.sh](install.sh): local install script
- [mod_manifest.json](mod_manifest.json): mod metadata

## Open Source Notes

- License: MIT. See [LICENSE](LICENSE).
- Contribution guide: [CONTRIBUTING.md](CONTRIBUTING.md).
- Release history: [CHANGELOG.md](CHANGELOG.md).

## Development Principles

- prefer small, reviewable hooks
- preserve the game's native UI where possible
- avoid shipping game assets
- keep release packaging simple

## Chinese Summary

这是一个《杀戮尖塔 2》的轻量级模组，用来把 `Mod管理` 放到主菜单，并在游戏原生模组界面上做小范围增强。

目前包含：

- 主菜单 `Mod管理` 入口
- 原生模组界面的 `保存并重启`
- 可切换皮肤，并保留原版皮肤
- 防止把管理器自己误关掉
