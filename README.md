# 尖塔模组管家

**在《杀戮尖塔 2》主菜单里管理模组，改完设置后直接保存并重启。**

尖塔模组管家（Main Menu Mod Manager）是一个非官方模组。它沿用游戏原生的模组列表和详情页，增加更方便的入口、重启按钮和界面配色，适合经常启用、停用模组的玩家。

[下载发行版](https://github.com/usoyoru/sts2-main-menu-mod-manager/releases/latest) · [版本记录](CHANGELOG.md) · [参与开发](CONTRIBUTING.md)

## 使用效果

![游戏内模组管理界面：原生列表、皮肤切换与保存并重启按钮](docs/assets/mod-manager-screenshot.png)

仓库已有的游戏内截图。图中其他模组仅用于展示列表，不随本项目提供。

## 能做什么

- **从主菜单进入**：新增「Mod管理 / Mod Manager」按钮，打开游戏内置的模组管理页。
- **保存并重启**：有待生效的启用、停用变更时显示按钮，通过游戏退出流程重启，让变更生效。
- **切换管理页配色**：原版、摄政、秘械、锻炉四种皮肤循环切换；默认使用原版，选择会保存在本地。
- **避免误关管理器**：锁定管理器自身的启用勾选，并标记为「固定 / Locked」。
- **中文与英文按钮**：按钮文字跟随游戏语言，中文语言环境显示中文。

模组仍通过游戏原生界面管理。本项目没有实现模组下载、自动更新或冲突检测。

## 玩家安装

玩家使用发行版即可，无需安装用于编译的 .NET SDK 或 Godot 编辑器。

1. 关闭游戏，从 [Releases](https://github.com/usoyoru/sts2-main-menu-mod-manager/releases/latest) 下载模组压缩包。当前源码版本为 **0.4.2**。
2. 解压后，将整个 `MainMenuModManager` 文件夹放入游戏的 `mods` 目录。
3. 启动游戏，从主菜单打开「Mod管理」。修改模组启用状态后，点击「保存并重启」。

文件夹应保持以下结构：

```text
mods/
└── MainMenuModManager/
    ├── MainMenuModManager.dll
    ├── MainMenuModManager.pck
    ├── mod_manifest.json
    └── mod_image.png
```

macOS Steam 默认安装目录：

```text
~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/
```

如果 Steam 库装在其他位置，请使用实际游戏目录。仓库的辅助脚本默认面向 macOS；这里没有提供经过验证的 Windows 或 Linux 安装流程。

### 更新与移除

更新前关闭游戏，用新版本替换 `MainMenuModManager` 文件夹。要移除管理器，关闭游戏后将该文件夹移出 `mods`；管理器自身的勾选已被锁定，无法在它的界面里停用自己。

皮肤选择保存在 Godot 的 `user://MainMenuModManager/theme.json` 中。

## 从源码构建

需要 .NET 9 SDK、Godot 4.5.1 和本机安装的《杀戮尖塔 2》。编译时读取游戏目录里的 `sts2.dll` 与 `GodotSharp.dll`，这些文件不包含在仓库内。

```bash
git clone https://github.com/usoyoru/sts2-main-menu-mod-manager.git
cd sts2-main-menu-mod-manager

# 使用 PATH 中已安装的 dotnet；Godot 使用默认应用路径。
DOTNET_BIN="$(command -v dotnet)" ./build.sh
```

构建结果位于 `dist/MainMenuModManager/`。安装到本机游戏目录：

```bash
DOTNET_BIN="$(command -v dotnet)" ./install.sh
```

`install.sh` 会先构建，再复制四个发布文件到目标目录，并覆盖同名文件。

| 环境变量 | 用途与默认值 |
| --- | --- |
| `DOTNET_BIN` | `dotnet` 可执行文件；脚本默认 `~/.local/dotnet9/dotnet` |
| `GODOT_BIN` | Godot 可执行文件；优先使用仓库内 `vendor/Godot.app/Contents/MacOS/Godot`，否则使用 `/Applications/Godot.app/Contents/MacOS/Godot` |
| `STS2_MANAGED_DIR` | 包含游戏 DLL 的目录；默认 macOS 游戏包内 `Contents/Resources/data_sts2_macos_arm64` |
| `STS2_MODS_DIR` | 安装目标的 `mods` 目录；默认使用上文的 macOS Steam 路径 |

路径不同时，可通过环境变量指定：

```bash
DOTNET_BIN="$(command -v dotnet)" \
GODOT_BIN="/你的路径/Godot" \
STS2_MANAGED_DIR="/你的游戏目录/托管程序集目录" \
./build.sh
```

## 代码在哪里

| 文件 | 职责 |
| --- | --- |
| [src/MainFile.cs](src/MainFile.cs) | 主菜单入口、重启、配色、本地皮肤设置与自身勾选保护 |
| [src/MainMenuModManager.csproj](src/MainMenuModManager.csproj) | .NET 9 编译配置与游戏程序集引用检查 |
| [tools/pack.gd](tools/pack.gd) | 将 `pck_src/` 资源打包为 Godot PCK |
| [build.sh](build.sh) / [install.sh](install.sh) | 构建发布文件与安装到本机 |
| [mod_manifest.json](mod_manifest.json) | 模组标识、描述和版本 |

实现依赖游戏内部的场景节点名称和反射接口，游戏更新后可能需要适配。提交问题时，请附上游戏版本、系统、模组版本和带有 `[MainMenuModManager]` 前缀的日志；仓库未提供自动化的游戏内兼容性测试。

## 许可与贡献

源码采用 [MIT 许可证](LICENSE)，贡献流程见 [CONTRIBUTING.md](CONTRIBUTING.md)。本项目与 Mega Crit 无隶属关系，不提供或授权分发游戏专有文件。
