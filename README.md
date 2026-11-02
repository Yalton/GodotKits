# GodotKits

A library of portable systems for Godot 4 / C#, extracted from shipped game
projects. Thirty-four modules, each its own repository, each installable into a
project by copying one folder.

Every module follows the same contract:

- **Zero runtime dependencies** — on this library or anything else. A module
  reaches for `Godot` and `System` and nothing more. Where two modules need
  the same thing, each carries its own copy; the answer to a shared concern
  is a seam or a duplicate, never an inter-module reference.
- **Folder = namespace = install directory**, so `res://addons/<Name>Kit/`
  and `using <Name>Kit;` always line up.
- **No hardcoded `res://` or `user://` paths.**
- **Its own `Log.cs` shim** routing through `GD.Print`/`GD.PushWarning`, so a
  consumer can retarget the module's output by editing one small file. Eighteen
  modules log nothing and ship no shim; each says so in its README.
- **A README** with purpose, file table, setup, API and porting caveats —
  including what was deliberately left behind or changed during extraction.

## The modules

| Module | What it does |
|--------|--------------|
| [AbilityKit](https://repo.billbert.co/artifactory/AbilityKit) | Slot-based ability state — cooldowns, cast gating, charge-up, continuous streams |
| [BotSkillKit](https://repo.billbert.co/artifactory/BotSkillKit) | Tunable AI opponent competence — six skill axes, aim drift, trigger discipline |
| [BuildIdKit](https://repo.billbert.co/artifactory/BuildIdKit) | Build identity, protocol handshake and build overlay |
| [ChatKit](https://repo.billbert.co/artifactory/ChatKit) | Networked text chat with rate limiting and input suppression |
| [ConnQualityKit](https://repo.billbert.co/artifactory/ConnQualityKit) | Connection quality monitor — ping, jitter, packet loss |
| [CrashKit](https://repo.billbert.co/artifactory/CrashKit) | Crash handler, freeze watchdog and crash reports |
| [CursorKit](https://repo.billbert.co/artifactory/CursorKit) | Cursor / input-mode ownership stack |
| [DamageBusKit](https://repo.billbert.co/artifactory/DamageBusKit) | Damage routing policy — stepped armor penetration, durability, i-frame bypass |
| [DamageKit](https://repo.billbert.co/artifactory/DamageKit) | Part-based damage resolution — part graphs, dismemberment, poise, impact damage |
| [DebugLogKit](https://repo.billbert.co/artifactory/DebugLogKit) | Per-module debug logging with editor toggles |
| [DevConsoleKit](https://repo.billbert.co/artifactory/DevConsoleKit) | In-game developer console with a command registry |
| [EncounterKit](https://repo.billbert.co/artifactory/EncounterKit) | Adaptive encounter director — points budgets, pressure curves, diversity, heat |
| [InputRemapKit](https://repo.billbert.co/artifactory/InputRemapKit) | Input remapping and keyboard/gamepad device tracking |
| [InteractKit](https://repo.billbert.co/artifactory/InteractKit) | Host-validated world interaction — reach and identity gating, hold-to-interact |
| [LootKit](https://repo.billbert.co/artifactory/LootKit) | Weighted drop tables — proportional and inverse-cost selection, inventory-cap rules |
| [NetClockKit](https://repo.billbert.co/artifactory/NetClockKit) | NTP-style synchronized network clock, ticks and timers |
| [PerfKit](https://repo.billbert.co/artifactory/PerfKit) | Frame-time and performance telemetry |
| [PerkKit](https://repo.billbert.co/artifactory/PerkKit) | Reactive perk decision policies — proc gating, fractional accrual, on-kill rewards |
| [PhysPropKit](https://repo.billbert.co/artifactory/PhysPropKit) | Host-authoritative physics props — snapshot interpolation, carry spring, hold registry |
| [PoolKit](https://repo.billbert.co/artifactory/PoolKit) | Object pooling |
| [ProcGenItemKit](https://repo.billbert.co/artifactory/ProcGenItemKit) | Procedural affix generation — trigger+condition+action rolling, naming, fusion |
| [RegistryKit](https://repo.billbert.co/artifactory/RegistryKit) | Content registry mapping ids to authored `.tres` resources |
| [RngKit](https://repo.billbert.co/artifactory/RngKit) | Deterministic, seedable RNG streams |
| [RpcGuardKit](https://repo.billbert.co/artifactory/RpcGuardKit) | Server-authoritative RPC guards and rate limiting |
| [RunSaveKit](https://repo.billbert.co/artifactory/RunSaveKit) | Versioned save slots — atomic writes, optional encryption, migration, recovery |
| [ScreenshotKit](https://repo.billbert.co/artifactory/ScreenshotKit) | Screenshot capture |
| [SettingsKit](https://repo.billbert.co/artifactory/SettingsKit) | Persisted game settings with change signals |
| [SmokeKit](https://repo.billbert.co/artifactory/SmokeKit) | Headless smoke-test harness |
| [SolvabilityKit](https://repo.billbert.co/artifactory/SolvabilityKit) | Generate-validate-retry — pluggable solvability rules, diagnosable failures |
| [StatKit](https://repo.billbert.co/artifactory/StatKit) | Stat modifiers — flat and percentage folding, timed expiry, removal by source |
| [StatusKit](https://repo.billbert.co/artifactory/StatusKit) | Element-vs-element status interaction — cancellation, amplification, cooldown lanes |
| [TransitionKit](https://repo.billbert.co/artifactory/TransitionKit) | Scene transition manager |
| [WeatherKit](https://repo.billbert.co/artifactory/WeatherKit) | Weather rotation and day/night cycle — fraction-based sun model, blended skies |
| [WfcKit](https://repo.billbert.co/artifactory/WfcKit) | Wave-function-collapse level generation — editor workflow, learned adjacency rules |

## Using one module

You do not need this umbrella. Each module stands alone:

```bash
git submodule add git@repo.billbert.co:artifactory/NetClockKit.git addons/NetClockKit
```

Then follow that module's README — most register a script-first autoload in
`project.godot` and need nothing else.

## Working on the library

```bash
git clone --recurse-submodules git@repo.billbert.co:artifactory/GodotKits.git
```

The submodules are required: each `<Name>Kit.demo/` project reaches its
module through a symlink at `addons/<Name>Kit → ../../<Name>Kit`, and its
`.csproj` globs `../<Name>Kit/**/*.cs`. Clone without `--recurse-submodules`
and the demos have dangling symlinks and will not build.

### Demos are the test suite

Every module is paired with a `<Name>Kit.demo/` Godot project whose
`DemoHarness.cs` runs assertions in `_Ready()`, prints
`SMOKE-SUMMARY: <passed>/<total>`, and exits 0 or 1 — but **only** when
passed `--smoke`, so pressing F5 in the editor leaves the demo open for
visual inspection instead of quitting.

```bash
cd NetClockKit.demo && dotnet build && godot --headless --path . -- --smoke
```

Build first. Godot loads the game assembly by name, and if it is missing —
as it is in a fresh clone — every C# script fails to instantiate and the run
**hangs** instead of failing.

### Verifying the whole library

```bash
tools/verify-library.sh
```

Three checks, in increasing order of what they prove: every demo's smoke
gate exits 0; no module's C# references another module's namespace; and all
thirty-four modules compile together against Godot and System alone, which is
what proves nothing reaches back into a host project. The script discovers
modules itself, so a new one needs no edit here.

Current: **905 assertions across 34 modules**, coupling clean, single-assembly
build clean.

## Also here

- **`CATALOG.md`** — the infrastructure extraction catalog. Thirty-five
  candidates surveyed across the game projects these modules came from, scored
  `Priority = (Reuse × 2) + (6 − Cost)`, with the coupling each would need cut.
  Twenty are done, including both GDScript hand-ports (`WfcKit`, `WeatherKit`);
  the rest are the backlog.
- **`CATALOG-GAMEPLAY.md`** — the gameplay systems that formula under-weighted,
  because it subtracts cost and every large system therefore lost to every small
  one. Seventeen candidates tiered by seam cleanliness instead. **Closed** —
  fourteen extracted, three declined with reasons, one found not to be
  extractable (its "base class" was a third-party addon). The bottom of that file
  records what eight waves of extraction taught.
- **`docs/superpowers/specs/`** — the design spec the library is built to.
- **`docs/superpowers/OPEN-ITEMS.md`** — standing decisions, deliberate
  characteristics that look like defects but are not, and notes for whoever
  writes the next extraction plan.
