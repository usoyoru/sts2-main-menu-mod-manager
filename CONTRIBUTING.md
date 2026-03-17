# Contributing

Thanks for helping improve `Main Menu Mod Manager`.

## Development Setup

1. Install `.NET 9`.
2. Install Godot `4.5.1`.
3. Set `STS2_MANAGED_DIR` to your local Slay the Spire 2 managed DLL directory if the default path does not match your machine.
4. Set `STS2_MODS_DIR` to your local Slay the Spire 2 `mods` directory if the default path does not match your machine.

## Common Commands

```bash
./build.sh
./install.sh
```

Optional environment variables:

- `DOTNET_BIN`
- `GODOT_BIN`
- `STS2_MANAGED_DIR`
- `STS2_MODS_DIR`

## Scope

This project intentionally stays small and piggybacks on the game's native modding UI. When proposing changes, prefer:

- minimal injection points
- low-maintenance UI additions
- avoiding broad runtime hooks unless clearly needed

## Pull Requests

- Keep changes focused.
- Explain user-facing behavior changes clearly.
- Mention how you verified the change in-game.
- Avoid committing local build outputs, vendored tools, or game files.

## Assets and Ownership

Only the source code in this repository is licensed under MIT.
Do not commit proprietary Slay the Spire 2 assets or redistribute game files.
