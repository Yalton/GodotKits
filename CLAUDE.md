# GodotKits

Shared conventions (`base`, `game-kit`), git authority, and the verify command are declared in `.fleet.json` and auto-loaded by the global `SessionStart` hook.

## Notes

- Monorepo of reusable zero-dependency Godot C# kits (`AbilityKit`, `BotSkillKit`, `BuildIdKit`, etc.). See [CATALOG.md](CATALOG.md) and [CATALOG-GAMEPLAY.md](CATALOG-GAMEPLAY.md).
- Each kit's `*.demo` project is its test suite; run `verify-library` before landing.
