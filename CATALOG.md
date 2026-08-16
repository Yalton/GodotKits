# Extraction Catalog

Ranked candidates for extraction into portable modules.
Scoring and method: see `docs/superpowers/specs/2026-08-15-portable-systems-library-design.md`.

Status: COMPLETE — C# deep pass and GDScript shallow pass done, all entries scored.

---

## How to read this file

**Reuse** is the count of *independent* implementations, not the count of projects a
system appears in. Several systems here are one implementation deployed two or three
times (a port, a fork, a copy-paste). Where that is the case the row says so, the count
stays at 1, and the deployment count is recorded anyway — it is evidence of demand even
though it is not evidence of an independent design.

**Cost** is derived from the concrete coupling list in the row, per the design doc's 1–5
scale, plus `+1 (GD port)` where the best implementation is GDScript — the library is
C#-first, so a GDScript best-impl means a hand rewrite, not a copy.

**Priority** = `(Reuse × 2) + (6 − Cost)`. The arithmetic is shown in every cell. The score
is a sorting aid, not an authority; rows where the number disagrees with judgment say so.

**"Coupling to cut" cells are a planning aid, not an exhaustive list.** They were built
from name-based greps — `X.Instance`, `res://`, `GetNode("/root/…")` — which catch the
common shapes but not the category. Five of Wave 2's seven tasks found their row's cell
incomplete once the source file was actually ported, each in a different shape a grep
does not enumerate: a static call on a global-namespace host type (`DebugLogger.Info`,
no `.Instance`), a type reference to a host enum (not a value, so no `.Instance` hit
either), a hardcoded `user://` path buried mid-method rather than declared near the top,
and — twice — a reference to a type that turned out to already be another shipped
module's source (`RpcSecurity`, ported once into `RpcGuardKit` and then, independently,
found and duplicated again by two more Wave 2 tasks). The real defect class a row's
coupling list is trying to name is "any reference to anything the host defines or that
another module already ships" — no name-based grep can enumerate that ahead of time. The
reliable detector is the standalone demo build: a module still referencing a host type
simply fails to compile in its own demo. Treat every "Coupling to cut" cell as a
starting point to verify against that build, not a completed audit.

### Lineage facts that govern the counts

Stated once here rather than repeated in every row. All but one of them exist to collapse a
count that would otherwise have inflated.

**C# projects (found in the deep pass):**

- **`BrutalArena` is a fork of `3DMultiplayerTemplate`.** Their `[autoload]` blocks are
  byte-identical (13 entries, same order); 21 `Scripts/**.cs` files exist in both, 6 of
  them byte-identical and the rest diverged. BrutalArena adds `ActiveRagdoll/`,
  `Combat/`, `Gore/`, and `MeshPipeline/` on top. Anything present in both counts **once**.
- **Two — and only two — porting legs are verbatim confirmed in source, and each collapses
  its own row to Reuse 1.** `TerryLingers/scripts/managers/Audio.cs:6` — "trimmed port of
  Astracide's Audio", so Astracide→TerryLingers is one implementation deployed twice.
  `sundering/Scripts/UI/MainMenu/ShaderWarmup.cs:15-16` — "2D port of Astracide's
  ShaderWarmup (3D)", so Astracide→sundering is one implementation deployed twice **for
  that system**.
  There is **no** general `Astracide → sundering` porting chain, and an earlier draft of
  this file wrongly asserted one. `sundering/Autoload/Audio.cs:5` says "Ported from
  Autoload/Audio.gd" — sundering's *own* GDScript, not Astracide's C#. The structural
  evidence says the two audio engines are independent: sundering's has no
  `MAX_SAME_SOUND_INSTANCES`, no `RATE_LIMIT_WINDOW`, and no QuickAudio / Bryce Dixon / MIT
  attribution (all present in `Astracide/Autoload/Audio.cs:7-14,160-192`), and
  `sundering/Autoload/Audio.cs:589-590` files per-sender rate limiting as a FOLLOW-UP —
  i.e. the defining Astracide feature is absent rather than trimmed. Treat each shared
  filename as independent until a source comment says otherwise.

**GDScript back-catalog (found in the shallow pass):**

- **A large fraction of it is vendored third-party code, not authored work.**
  `OlderProjects/Cogito/addons/cogito/` is **COGITO**, Philip Drobar's MIT immersive-first-person
  template (`plugin.cfg`: `author="Philip Drobar"`). `Crypticism`, `CryptidCrusaders` and
  `astralpath` vendored it as their `Subsystems/` folder and `ergosphere`/`brown-note` took
  parts of it: **EasyMenus, InventoryPD, QuestSystemPD, SceneManagement,
  DynamicFootstepSystem** (whose own `Readme.md` credits "AC-Arcana"), the whole
  `Components/Interactions/` family, `DynamicInputIcon.gd`, and
  `Assets/Shader/ShaderPrecompiler.gd` + `ShaderSpace.gd`. All trimmed, none authored.
  Likewise `addons/quick_audio/Audio.gd` (Bryce Dixon, MIT) and `addons/input_helper`.
  **None of it counts.**
- **Lineage A — `Crypticism`, `CryptidCrusaders` and `astralpath` are one project and two
  forks of it.** 184–196 `.gd` paths are shared between any pair, **112–171** of them
  byte-identical (Crypticism↔CryptidCrusaders 112/184, Crypticism↔astralpath 122/196, and
  CryptidCrusaders↔astralpath **171 of 190** — that last pair has barely diverged at all),
  and the `[autoload]` blocks are the same 12–14 entries. The fork *direction*
  is not established and does not matter here: anything present in more than one of the three
  counts **once**. (`CrypticismOldPlayerFolder` is a stray texture folder — 0 `.gd` files —
  not a fourth fork.)
- **Lineage B — `ergosphere` is the GDScript predecessor of `Astracide` (C#), and
  `brown-note` is its sibling.** `ergosphere`'s autoload list is Astracide's autoload list
  in GDScript (`Audio`, `SettingsManager`, `TransitionManager`, `ButtonSoundManager`,
  `GameManager`, `DevConsoleManager`, and `CommonUtils` → `Utilities.gd`), and
  `ergosphere/Subsystems/PostProcessing/` is `Astracide/Subsystems/PostProcessing/` minus
  the later additions — 8 files: 7 effect scripts on the same `post_process_shader.gd` base,
  every one of which is still present in Astracide's tree.
  `brown-note` shares `Autoload/Audio.gd` and `Autoload/DebugLog.gd` with `ergosphere`
  **byte-identically**. So ergosphere's systems are the *ancestors* of C# legs already
  counted, not new implementations.
- **Lineage C — `light-lag` is a descendant of `sundering`.** Its own headers say so:
  `autoload/settings_manager.gd` "Ported from sundering's SettingsManager pattern";
  `autoload/transition_manager.gd` "scaled down from sundering's TransitionManager";
  `autoload/audio.gd` describes itself by what sundering needs "and we do not".
  Also note `light-lag/.claude/worktrees/space-visuals/` is a second working copy of the same
  files — not a second project, and not a second implementation of anything in it.
- **Genuinely independent small projects:** `SomeoneCameBack`, `Minedot`,
  `PredictionMarket`, `akashic`, `Pong`, `TankGame`, `UntitledSim`, `FishTankSim`.
- **Inspected, nothing extractable — recorded so the survey is exhaustive over
  `OlderProjects/`:** `DungeonMasterAstral` (1 file, a `.png`; 0 `.gd` — not a project),
  `Undine` (2 `.gd`: `main.gd` + `Card.gd`), and `FallingEverything3D` (7 `.gd` — a voxel
  falling-sand prototype: `voxel_simulation`, `voxel_world`, `voxel_renderer`, `voxel_types`,
  `camera_controller`, plus a `.gdshader`). FallingEverything3D's nearest neighbour is
  sundering's `FallingSand`/`DestructibleTileMap`, which is already a leg of the unscheduled
  Cost-5 row at the bottom of this file; the prototype adds nothing that row does not have.

Net effect of the shallow pass: **one** scheduled entry gained a Reuse count (content
registry, 2→3), one unscheduled entry gained one (background sim thread, 2→3), and **three**
new entries were promoted — weather/day-night and dialogue out of Lineages A and B, the WFC
generator out of `akashic`. Everything else the back-catalog appeared to offer turned out to
be COGITO, QuickAudio, a fork of itself, or an ancestor of a C# leg already counted.
`SomeoneCameBack`'s `event_director.gd` later became the second leg of the *Storyteller /
event director* row, which is a C# entry added during review — see its provenance note.

---

## Already extracted in Wave 0 — observed reuse

Not re-proposed. Recorded because the survey found the host projects' own copies, which
is both evidence the five were the right first picks and a list of future migration work.

| Module | Consumers on the addon | Projects carrying a private fork instead |
|---|---|---|
| `DebugLogKit` | all 6 C# projects with autoloads | `sundering/Autoload/DebugLogger.cs` (runs alongside the addon). **GD:** `ergosphere/addons/debug_manager/` (231 ln logger + a 201 ln editor-plugin UI + `module_debug_config.gd` — the direct ancestor of the kit's per-module enable/disable design); `brown-note/Autoload/DebugLog.gd` (145, byte-identical to `ergosphere/Autoload/DebugLog.gd`); `Crypticism`/`CryptidCrusaders`/`astralpath` `Autoload/DebugLogging.gd` (49, identical across the three); `SomeoneCameBack/scripts/autoload/debug_log.gd` |
| `SettingsKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate`, `sundering` (addon + fork) | `sundering/Autoload/SettingsManager.cs` (1399 ln), `Astracide/Autoload/SettingsManager/SettingsManager.cs` (1265 ln). **GD:** `ergosphere/Autoload/SettingsManager.gd` (285), `brown-note/Autoload/SettingsManager.gd` (112), `light-lag/autoload/settings_manager.gd` (139, "Ported from sundering's SettingsManager pattern"), `SomeoneCameBack/scripts/autoload/settings.gd`, `Minedot/scripts/preferences.gd` |
| `InputRemapKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate`, `sundering` (addon + fork) | `sundering/Autoload/InputRemapManager.cs` (168 ln), `Astracide/Autoload/InputMap/InputRemapManager.cs` (677 ln). **GD:** none authored — Lineage A uses the third-party `addons/input_helper` autoload plus COGITO's `input_map_updater.gd` |
| `TransitionKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate` | `sundering/Autoload/TransitionManager/` (603 ln), `Astracide/Autoload/TransitionManager/` (563 ln). **GD:** `ergosphere/Autoload/TransitionManager/` (187), `brown-note/Autoload/TransitionManager/` (143, diverged), `light-lag/autoload/transition_manager.gd` (33, "scaled down from sundering's"). Lineage A uses COGITO's `SceneManagement` loading screen instead |
| `DevConsoleKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate`, `sundering` (vendored at `addons/dev_console`, mounted from `Prefabs/UI/PersonalUI/dev_console.tscn` rather than as an autoload, with 20 `.cs` files under `Scripts/UI/PersonalUI/DevConsoleHandlers/` — 19 `*CommandHandler.cs` plus `DevGiveCatalog.cs`) | `Astracide/Autoload/DevConsoleManager/` (386 ln + ~5.4k ln of command handlers). **GD:** `ergosphere/Autoload/DevConsoleManager/` (~1.5k ln across a manager + `base_command_handler.gd` + 5 handler scripts) — the same base-class-per-handler design Astracide's C# version inherited |

The two C# forks in each row are diverged, not stale copies — `SettingsManager` differs by
2652 diff-lines between `sundering` and `Astracide`. Migrating them onto the kit is real
work, and it is explicitly out of scope for Wave 0. The GDScript forks are listed for
completeness; nobody is proposing to migrate a shelved project.

---

## Already extracted in Wave 1

Not re-proposed. Seven more modules shipped in `Modules/<Name>Kit/`, joining Wave 0's five.
Recorded here so a future wave doesn't re-rank rows that are already done.

| Module | Catalog row it fills |
|---|---|
| `PerfKit` | Frame-time and performance telemetry |
| `RpcGuardKit` | Server-authoritative RPC guards and rate limiting |
| `RngKit` | Deterministic RNG |
| `PoolKit` | Object pooling |
| `NetClockKit` | Synchronized network clock, tick and timers |
| `CrashKit` | Crash handler, freeze watchdog and crash reports |
| `SmokeKit` | the out-of-band headless smoke-test harness framework (see "Build this first" below) |

---

## Already extracted in Wave 2

Not re-proposed. Seven more completed rows shipped in `Modules/<Name>Kit/` (six new modules
plus one extension of an existing one), joining Wave 0's five and Wave 1's seven. Recorded
here so a future wave doesn't re-rank rows that are already done.

| Module | Catalog row it fills |
|---|---|
| `InputRemapKit` (extended, not a new repo) | Input device tracker (keyboard/mouse vs gamepad) — folded into the existing module per that row's judgment note |
| `CursorKit` | Cursor / input-mode ownership stack |
| `ScreenshotKit` | Screenshot capture |
| `BuildIdKit` | Build identity, protocol handshake and build overlay |
| `ConnQualityKit` | Connection quality monitor |
| `ChatKit` | Text chat |
| `RegistryKit` | Content registry (id → authored `.tres`, editor-populated) |

---

## Build this first (out of band): the headless smoke-test harness

**Scheduled outside the Priority ranking, and excluded from the table below.** It scores
Reuse 1 / Cost 1, which would rank it mid-table — but a shared harness pattern makes each
module's verification gate cheaper and more consistent to write, and the design doc's
Verification section already specifies its exact shape (a demo root that asserts in
`_Ready`, prints `SMOKE-SUMMARY: <passed>/<total>`, and quits non-zero on failure). Ranking
it against the modules it verifies is a category error. Build it first, then work the table.

### Headless smoke-test harness framework

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Test/Support/` (C#) — `SmokeHarness.cs` 69, `BatchSmokeHost.cs` 291, `Smoke.cs` 79<br>`3DMultiplayerTemplate/Tests/NetworkSmoke.cs` + `Tests/run_multiplayer_smoke.sh` (C#, different design)<br>`containment/Harness/Program.cs` (C#, plain console harness)<br>*GD adjacent evidence (no framework, one-off `extends SceneTree` scripts driven by `godot --headless --script`):* `UntitledSim/tests/` (~55 `.gd`, incl. `tests/support/motion_capture_budget.gd`), `SomeoneCameBack/tests/` (20 `.gd`), `light-lag/tests/` (8 `.gd`) |
| **Reuse** | 1 — sundering's is the only *framework*; everything else listed is a one-off script, counted as adjacent evidence, not as an implementation. The GDScript pass added three more projects to that adjacent list, which is demand evidence for the framework, not a second implementation of it |
| **Best impl** | `sundering` — a `MainLoop` that runs a whole bucket of harnesses inside ONE Godot boot (the alternative was 188 cold boots ≈ 95% of a 10-minute CI tier), with per-harness `[BATCH-RESULT] <name> rc=<code>` markers, a `SMOKE_TIMEOUT` watchdog, finalizer-queue draining between harnesses, and a vacuous-green guard that refuses to report success when zero assertions ran |
| **Coupling to cut** | **None.** `SmokeHarness.cs` and `Smoke.cs` are `using Godot;` only; `BatchSmokeHost.cs` adds `System`, `System.Collections.Generic`, `System.Linq`. Across all three: zero `X.Instance`, zero `GetNode("/root/…")`, zero `res://` content paths. The only `res://` string in the trio is its own invocation example in a doc comment |
| **Cost** | 1 |
| **Priority** | n/a — scheduled out of band (would score 7 — (1×2) + (6−1)) |

> Judgment note: this is the clearest case in the file of the score disagreeing with judgment.
> Reuse 1 puts it at 7, mid-table, next to `Music director`. It is not mid-table work — it is
> the gate every other row's verification step runs through. Hence the out-of-band placement.

---

## Ranked summary

| Rank | System | Reuse | Cost | Priority |
|---|---|---|---|---|
| 1 | Frame-time & perf telemetry | 3 | 2 | **10** |
| 2 | RPC guards & rate limiting | 3 | 2 | **10** |
| 3 | Content registry | 3 | 2 | **10** |
| 4 | Deterministic RNG | 2 | 1 | **9** |
| 5 | Steam SDK wrapper | 3 | 3 | **9** |
| 6 | Log capture & bug reporting | 3 | 3 | **9** |
| 7 | Atomic versioned save/load | 3 | 3 | **9** |
| 8 | Object pooling | 2 | 2 | **8** |
| 9 | Build identity & handshake | 2 | 2 | **8** |
| 10 | Cursor / input-mode stack | 2 | 2 | **8** |
| 11 | Text chat | 2 | 2 | **8** |
| 12 | Network clock & timers | 1 | 1 | **7** |
| 13 | Crash handler & watchdog | 1 | 1 | **7** |
| 14 | Input device tracker | 1 | 1 | **7** |
| 15 | Storyteller / event director | 2 | 3 | **7** |
| 16 | Voice chat | 2 | 3 | **7** |
| 17 | Host-validated interaction | 2 | 3 | **7** |
| 18 | Networked physics props | 2 | 3 | **7** |
| 19 | Achievements & stats sync | 2 | 3 | **7** |
| 20 | Status-effect / buff framework | 2 | 3 | **7** |
| 21 | Pooled audio engine | 2 | 3 | **7** |
| 22 | Music director | 2 | 3 | **7** |
| 23 | Transport abstraction & LAN | 2 | 3 | **7** |
| 24 | Session state machine | 2 | 3 | **7** |
| 25 | Screenshot capture | 1 | 2 | **6** |
| 26 | Connection quality monitor | 1 | 2 | **6** |
| 27 | Weather & day/night cycle | 1 | 2 (1 + 1 GD port) | **6** |
| 28 | WFC GridMap level generator | 1 | 2 (1 + 1 GD port) | **6** |
| 29 | Adaptive wave / encounter director | 2 | 4 | **6** |
| 30 | Shader / asset warm-up | 1 | 3 | **5** |
| 31 | HPA* pathfinding | 1 | 3 | **5** |
| 32 | Mod loader | 1 | 3 | **5** |
| 33 | Synchronised match-scene load | 1 | 3 | **5** |
| 34 | Dialogue box | 1 | 3 (2 + 1 GD port) | **5** |
| 35 | 3D active ragdoll | 1 | 4 | **4** |

35 entries. One entry (the smoke harness) is scheduled out of band above; one (background
sim thread, Cost 5) is unscheduled and listed at the bottom.

### Scheduling recommendation: work the Cost 1–2 tier first

The Priority ranking above stays the primary order — this is advice alongside it, not a
replacement. But 20 of the 35 entries are Cost 3+, so following Priority strictly walks
into tangled work early (`Steam SDK wrapper` and `Log capture` are both Cost 3 and both sit
at rank 5–6). The 15 entries at Cost 1–2 are, between them, most of the demonstrable value
and nearly none of the risk, and several of them are prerequisites the Cost 3+ rows will
want to exist anyway:

- **Frame-time & perf telemetry** — Cost 2
- **RPC guards & rate limiting** — Cost 2
- **Content registry** — Cost 2  *(flagged: the deliverable is a pattern + a `.tscn` `node_paths` convention, not a class — expect it to behave like a Cost 3)*
- **Deterministic RNG** — Cost 1
- **Object pooling** — Cost 2
- **Build identity & handshake** — Cost 2
- **Cursor / input-mode stack** — Cost 2
- **Text chat** — Cost 2
- **Network clock & timers** — Cost 1
- **Crash handler & watchdog** — Cost 1
- **Input device tracker** — Cost 1
- **Screenshot capture** — Cost 2
- **Connection quality monitor** — Cost 2
- **Weather & day/night cycle** — Cost 2
- **WFC GridMap level generator** — Cost 2

Two notes on that list. `Content registry` is the flagged one — see its row. And
`Deterministic RNG`, `Input device tracker` and `Screenshot capture` are small enough that
a reviewer may reasonably want them folded into neighbouring modules (`InputRemapKit` for
the device tracker, in particular) rather than shipped as repos; each of their rows says so.

---

**Ranked entries follow, in descending Priority order.**

## Frame-time and performance telemetry

| | |
|---|---|
| **Appears in** | `sundering/Autoload/PerfMonitor.cs` (C#, 98 ln)<br>`Astracide/Autoload/DevConsoleManager/PerformanceLogger.cs` (C#, 576 ln)<br>`OlderProjects/UntitledSpaceGame/Scripts/Debug/PerfTelemetryCapture.cs` (C#, 127 ln) |
| **Reuse** | 3 — independent. Different shapes and different authors' habits: sundering computes avg + 1%-low fps in memory behind `perfdump`/`perfclear` console commands; Astracide streams a 1 Hz CSV plus a 5 s scene-object snapshot to `user://performance_log.csv`; UntitledSpaceGame writes a 9-column CSV to `user://perf-session-{ts}.csv` including a `frame_ms` column added specifically because `Performance.TimeProcess` had diverged from real frame time |
| **Best impl** | a merge. `sundering`'s 1%-low computation is the correct statistic and is a pure static accumulator; `UntitledSpaceGame`'s CSV schema is the better output because it is post-processable and its header comment documents which column to trust |
| **Coupling to cut** | sundering: **none** (`using Godot/System` only). UntitledSpaceGame: none beyond `user://` path construction. Astracide: `DebugLogger.Instance` ×4, `GameManager.Instance` ×1, two hardcoded `user://` paths |
| **Cost** | 2 |
| **Priority** | 10 — (3×2) + (6−2) |

## Server-authoritative RPC guards and rate limiting

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/RpcSecurity.cs` (C#, 101 ln, + `RpcRateLimiter`) and `MultiplayerTemplate.Tests/RpcSecurityTests.cs`<br>`sundering/Autoload/AuthorityGate.cs` (C#, 62 ln; 105 `AuthorityGate.` references across 29 files) + `Scripts/Multiplayer/Chat/ChatRateLimiter.cs` (31 ln)<br>`TerryLingers/scripts/core/NetworkedManagerBase.cs` (48 ln) + `HostRpcAttribute.cs` / `AnyPeerRpcAttribute.cs` (11 ln each) |
| **Reuse** | 3 — independent, and each picked a different mechanism for the same discipline: 3DMPT uses composable static predicates (`RequireServer`, `RequireKnownSender`, `RequireState`, per-peer rate limit, cooldown); sundering centralises the hand-rolled sender/authority checks into one helper; TerryLingers encodes it as a base class (`BroadcastFromHost` / `RequestFromAnyPeer`) plus two marker attributes |
| **Best impl** | `3DMultiplayerTemplate` — the static-predicate form composes at any call site without forcing a base class on the caller, and it is the only one with unit tests (`RpcSecurityTests`, `ChatPolicyTests`) |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×1 (a `RequireState` overload takes the session state — parameterise it), `DebugLogger.Instance` ×1. sundering's `AuthorityGate`: `using Godot` only. TerryLingers's base class: none (the attributes are zero-runtime markers, and its README caveat — a method carrying only the alias attribute is **not** wired by Godot — must survive into the module's porting-caveats section) |
| **Cost** | 2 |
| **Priority** | 10 — (3×2) + (6−2) |

## Content registry (id → authored `.tres`, editor-populated)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/Registries/` (C#) — `RegistryIndex.cs` 96 is the only file at that level; the registries live one directory down as `Registries/<Name>Registry/<Name>Registry.cs`, and there are **16**: `ActiveAbility`, `BotSkill`, `Effect`, `Enemy`, `Fracture`, `Frame`, `Grenade`, `Kit`, `Material`, `Module`, `Perk`, `Player`, `Projectile`, `Prop`, `Vegetation`, `Vfx`. Fifteen are content registries; `PlayerRegistry` is the peer table. ~11 compose the shared index. (`sundering/docs/architecture/ARCHITECTURE.md` still says "13 content registries" — it predates `ActiveAbilityRegistry` and `BotSkillRegistry`)<br>`TerryLingers/scripts/data/PropRegistry.cs` (49) + `scenes/data/NpcRegistry.tscn` + `scripts/data/DeckDataLoader.cs` (145, JSON-manifest variant)<br>`Crypticism` / `CryptidCrusaders` / `astralpath` (GD, **one lineage — counted once**) — `Autoload/registry/Registry.tscn` + `Autoload/registry/RegistryScript.gd`: an autoload *scene* carrying `@export var gameItems: Array[InventoryItemPD]`, `gamePrefabs: Array[Prefab]`, `gameEntities: Array[Entity]`, `gameArtifacts`. `astralpath` splits the same idea into `EntityRegistry.gd`, `ItemsRegistry.gd`, `PrefabRegistry.gd`, `ContinentRegistry.gd` — but **all four sit in `astralpath/Scripts/Resources/Defunct/`, i.e. that split was abandoned**; the live GD example is `Registry.tscn` + `RegistryScript.gd`, plus the one surviving typed variant, `Autoload/registry/DialogueRegistry.gd` (24 ln) wired as a `.tscn` autoload |
| **Reuse** | 3 — independent. sundering's is `[Export] Array<T>` on a `.tscn` indexed by id; TerryLingers's `DeckDataLoader` is the same idea over `res://data/{category}/_manifest.json` + JSON files; the GD leg arrived at the same `@export`-array-on-an-autoload-scene shape in a different project family and a different language, with no port comment in either direction. It is the one GDScript system in the whole back-catalog that raised a scheduled entry's count |
| **Best impl** | `sundering` — `RegistryIndex<T>` is composed rather than inherited (deliberately: Godot's source generator does not reliably support generic `Node` bases, and a serialization break would silently empty a registry), and it exposes the two-lookup discipline that matters: `Get(id)` logs and returns null for ids that may legitimately be absent (UI, network), `Require(id)` throws for ids that must exist. **Superseded for Godot 4.6, composition-over-inheritance choice kept anyway.** This rationale predates the [MustBeVariant] fix: Wave 2 Task 7 shipped `IdRegistry<[MustBeVariant] T> : Node` as a genuine generic `Node` base, working end-to-end in `RegistryKit`. It failed `GD0302` until `[MustBeVariant]` was added to the type parameter, then compiled and worked completely — so "the source generator does not reliably support generic `Node` bases" is no longer true as stated for 4.6; it needed one specific annotation, not composition. This note is kept rather than deleted because it explains why sundering's own code (predating this fix, or predating the discovery of it) looks the way it does. See `RegistryKit/IdRegistry.cs` for the working generic-base form. |
| **Coupling to cut** | `RegistryIndex.cs:82,85` call `DebugLogger.Debug` / `.Error` (static calls on a global-namespace host type — missed on the first grep pass, same shape as the input-device-tracker row above; found when Wave 2 Task 7 actually ported this file). Otherwise `using System` / `System.Collections.Generic` only, no Godot import. The cost is not in the index; it is that the module must ship the *pattern* (an abstract `IdRegistry<T>` autoload plus the `.tscn` `[Export]`-array wiring convention and the `node_paths` caveat) rather than one class, because every concrete registry is game content |
| **Cost** | 2 — but see the judgment note; expect it to behave like a 3 |
| **Priority** | 10 — (3×2) + (6−2) |

> Judgment note (scheduling): the Cost 2 is honest about the *code* — `RegistryIndex.cs` has zero couplings — but the deliverable is a pattern plus a `.tscn` `node_paths` wiring convention rather than a class you can drop in. Treat it as a Cost 3 when sequencing; it is the one Cost 1–2 tier entry that will not behave like one.

## Deterministic RNG

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Networking/DeterministicRng.cs` (C#, 55 ln)<br>`OlderProjects/UntitledSpaceGame/Shipborn.Sim/Events/SplitMix64Rng.cs` + `IRng.cs` (C#, 93 + 47 ln) |
| **Reuse** | 2 — genuinely independent: sundering's is a networking-seed helper in `Sundering.Networking`, UntitledSpaceGame's is a SplitMix64 behind an `IRng` interface in the engine-free sim assembly, with its own xUnit suite (`Shipborn.Sim.Tests/Events/IrngTests.cs`) |
| **Best impl** | `UntitledSpaceGame` — `IRng` seam plus a named algorithm (SplitMix64) with save/restore of internal state (the storyteller RNG is serialized as `StorytellerSaveState.RngState`, a `ulong` copied from `EventOrchestrator.Rng.State` on save and assigned back on load), and it is already `using`-free of Godot |
| **Coupling to cut** | UntitledSpaceGame's: none — no `using Godot`, no singletons, no paths. sundering's: none in the file; its callers assume a shared round seed delivered by `sync_round_seed` RPC, which is caller-side, not module-side |
| **Cost** | 1 |
| **Priority** | 9 — (2×2) + (6−1) |

> Judgment note: ~140 lines total. Small enough that a reviewer may object it is not worth a
> repo. Counter-argument: sundering's `ARCHITECTURE.md` §10 records that loot RNG there is
> *non-deterministic despite `DeterministicRng` existing*, i.e. the bug this module prevents
> has already been paid for once.
>
> **Overlaps the Storyteller / event director row (rank 15) — they divide as follows.**
> `IRng.cs` + `SplitMix64Rng.cs` live inside `Shipborn.Sim/Events/` and are cited in both rows.
> They ship **here**, and the storyteller module carries its own duplicate copy rather than
> depending on this one — the spec's zero-dependency coupling rule forbids a runtime
> dependency between modules, so duplication is the deliberate trade here, same as every
> module carrying its own `Log.cs`. That is also the argument against the "too small for a
> repo" objection: it has a second in-house consumer already, and `IRng` is precisely the seam
> that consumer needs. Extract this row before that one — it is rank 4 anyway, so the
> storyteller module's copy can be cut from an already-extracted, already-reviewed source.

## Steam SDK wrapper (init, lobbies, identity, avatars, rich presence)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/SteamManager.cs` (C#, 345 ln) + `SteamRichPresence.cs` (174) + `AvatarService.cs` (63) + `Scripts/Multiplayer/networks/SteamNetwork.cs` (749)<br>`Astracide/Autoload/SteamManager/SteamManager.cs` (C#, 515 ln)<br>`3DMultiplayerTemplate/Scripts/Network/SteamTransport.cs` (C#, 282 ln) + `Scripts/Network/PlayerIdentityService.cs` (84)<br>`BrutalArena/Scripts/Network/SteamTransport.cs` — same lineage as 3DMPT |
| **Reuse** | 3 — independent. All three sit on the same GodotSteam GDExtension and all three therefore call it through `Engine.GetSingleton("Steam").Call(...)` (no C# bindings exist), but the wrappers around it were written separately and expose different surfaces: sundering's is lobby/transport-first, Astracide's is stats/achievement-first, 3DMPT's is transport + identity/avatar/mute-persistence |
| **Best impl** | `3DMultiplayerTemplate` — smallest surface, cleanest split (transport in `SteamTransport`, identity/avatar/mute in `PlayerIdentityService`), and it degrades correctly when Steam is absent or signed out rather than assuming init succeeded. sundering's `SteamNetwork` is the most battle-tested but is 749 lines welded to its own transport base |
| **Coupling to cut** | 3DMPT, across both cited files: `DebugLogger.Instance` ×8 (×6 in `SteamTransport.cs`, ×2 in `PlayerIdentityService.cs`), `SessionManager.Instance` ×2 (one each), two `user://` state files — `user://steam_lobby.state` (`SteamTransport.cs:12`) and `user://social_profile.cfg` (`PlayerIdentityService.cs:13`, persisted mute/block) — and `public const int AppId = 480` (`SteamTransport.cs:18`, the Spacewar dev id, also pushed into `SteamAppId`/`SteamGameId` env vars at `:59-60`) which must become an `[Export]`. sundering: `SteamManager.Instance` ×7 + `GameManager.Instance` ×2 + `NetworkManager.Instance` ×1 inside `SteamNetwork`; `AvatarService` is one `SteamManager.Instance`. Astracide: essentially free-standing (`Instance` singleton, `[Export] AppId`, `steam_appid.txt` fallback) |
| **Cost** | 3 |
| **Priority** | 9 — (3×2) + (6−3) |

> Porting caveat to record in the module README: the whole family depends on a **pinned**
> GodotSteam GDExtension binary (sundering pins 4.13; BrutalArena/3DMPT bundle 4.20 /
> Steamworks SDK 1.64 for four platforms). A module cannot ship those binaries, so it must
> ship the dynamic-dispatch wrapper and a version note, not the dependency.

## Log capture, retention, upload and bug reporting

| | |
|---|---|
| **Appears in** | `sundering/Autoload/Logging/` (C#) — `LogAggregator.cs` 636, `LogUploader.cs` 267, `LogUploadPlanner.cs` 96, `LogRetentionPlanner.cs` 49, + `Scripts/Test/LogUploadPlannerSmoke.cs`<br>`Astracide/Autoload/GameManager/Scripts/BugReportService.cs` (C#, 105 ln) + `Scripts/UI/Compendium/BugReportUI.cs` (119)<br>`TerryLingers/scripts/core/InstanceLogger.cs` (C#, 107 ln) |
| **Reuse** | 3 — independent, and each covers a different slice that the others do not: sundering does multi-peer log merging over RPC plus a next-boot sweep that uploads the *previous* run's files (crash coverage) plus a retention sweep; Astracide does a one-shot user-initiated bug report POST with an in-game UI; TerryLingers solves only the multi-instance clobber problem (concurrent Godot instances from one project share `user://` and overwrite each other's log) by giving each instance its own file keyed by multiplayer id |
| **Best impl** | `sundering` — the decision logic is factored into two *pure* classes (`LogUploadPlanner`, `LogRetentionPlanner`) with no Godot or network I/O and a smoke harness covering both, which is exactly the seam a module needs. It also documents the two traps: never call `DebugLogger.*` from inside the aggregator (infinite recursion through the intercept), and register the uploader immediately after the aggregator so teardown order works |
| **Coupling to cut** | `LogAggregator`: `DebugLogger.Instance` ×2, `GameManager.Instance` ×1. `LogUploader`: `SettingsManager.Instance` ×3, `LogAggregator.Instance` ×3, `SteamManager.Instance` ×1, plus activation gated on `OS.HasFeature("playtest")` / a `user://playtest.cfg` marker. The two planner classes have **zero** couplings. Astracide's endpoint URL **and bearer token are compiled into the source** (`BugReportService.cs`) — that secret must not travel with an extracted module; it becomes required config with no default |
| **Cost** | 3 |
| **Priority** | 9 — (3×2) + (6−3) |

## Atomic, versioned save/load

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Persistence/` (C#) — `SaveEnvelope.cs` 84, `SaveEnvelopeValidator.cs` 84, `SaveSchemaVersion.cs` 49, `SaveMigrator.cs` 59, `SaveJsonContext.cs` 138 — plus `Scripts/Persistence/SaveWriter.cs` (91) and `SaveService.cs` (497)<br>`Astracide/Autoload/RunPersistence/` (C#) — `RunPersistence.cs` 264, `RunSaveData.cs` 1039 — plus `Scripts/Misc/DemoPersistence.cs` (164) and `Autoload/StatTracker/StatTracker.cs` (1161; the encrypted, Steam-Cloud-synced lifetime-stat store — `SyncFromCloud` at `:466`, `FileAccess.OpenEncrypted` at `:709`)<br>`sundering/Autoload/GameManager/GameManager.cs` (C#) — `load_or_create_profile` / `save_profile` around `:249-295`, persisting a `PlayerProfile` `Resource` with a `SchemaVersion` + `MigrateInPlace` migration hook, written by `Autoload/GameManager/CareerTracker.cs` (413) |
| **Reuse** | 3 — survives, but on a corrected third leg. An earlier draft cited `sundering/Autoload/GameManager/StatTracker.cs` here; that was a **mis-identification** — sundering's `StatTracker` is an in-memory per-round counter `Node` (child of `GameManager.tscn`, `Godot.Collections.Dictionary` tallies) with zero `user://`, zero `Cloud` and zero `encrypt` in the file. sundering's real persistence is the `PlayerProfile` path above, and it is independent of the other two: a Godot `Resource` saved through `ResourceLoader`/`ResourceSaver` with an integer schema version and an explicit in-place migration policy, versus UntitledSpaceGame's JSON envelope and Astracide's encrypted binary blob |
| **Best impl** | `UntitledSpaceGame` — and specifically its *envelope* layer, not its payload. `SaveWriter.WriteAtomic` is the crash-safe tmp → `Flush(flushToDisk:true)` → `File.Move(overwrite:true)` pattern with a documented 64 KB buffer size chosen to dodge dotnet/runtime #100229, a 16 MB payload cap symmetric with the read cap, and directory auto-creation because `user://saves/` is not created by Godot on first run. `SaveEnvelopeValidator` hard-rejects a schema-version mismatch or corrupt JSON as one typed exception |
| **Coupling to cut** | `SaveWriter`: **none** — pure `System.IO`, no `using Godot`, explicitly documented as safe to call from a worker thread. `SaveEnvelopeValidator` / `SaveSchemaVersion`: none, but they are generic over a concrete `SaveEnvelope` whose ~10 fields are all Shipborn game state — the module's version is `SaveEnvelope<TPayload>` or an interface. `SaveService` is the coupled half: it holds a `SemaphoreSlim(1,1)`, drives an autosave `Timer`, resolves `user://` via `ProjectSettings.GlobalizePath` on the main thread, and touches `Shipborn.Sim.Bridge/Events/Fleet/Threading`. Astracide's `DemoPersistence.GetSavePath` additionally encodes a demo-vs-full save-path split. sundering's leg is `Resource`-based, so it inherits Godot's `ResourceLoader` and cannot share a serializer with the other two — the module ships the *envelope + atomic write + migration* seam, not a serializer |
| **Cost** | 3 |
| **Priority** | 9 — (3×2) + (6−3) |

> Secret in host source — do not carry into a module: `Astracide/Autoload/StatTracker/StatTracker.cs:14`
> holds a hard-coded 32-character encryption key used at `:709` (`FileAccess.OpenEncrypted`).
> Any extraction of the encrypted-store pattern must take the key as required configuration
> with no compiled-in default. Value not reproduced here. Host left untouched.

## Object pooling

| | |
|---|---|
| **Appears in** | `sundering/Autoload/ObjectPools.cs` (C#, 215 ln — `Pool<T>` + `ParticlePool` + `RagdollPool`)<br>`OlderProjects/UntitledSpaceGame/Shipborn.Sim/Pooling/SimObjectPool.cs` (C#, 68 ln) |
| **Reuse** | 2 — independent and solving different halves of the problem: sundering pools `Node`s in the scene tree (reparenting, `ProcessMode`, visibility); UntitledSpaceGame pools plain CLR objects (`AStarNode`, `List<TileCoord>`) to keep the pathfinder allocation-free |
| **Best impl** | `sundering` for the Node case — it carries two hard-won behaviours a fresh implementation will not have: `Acquire()` detaches from the pool owner before returning (without it Godot rejects the caller's `AddChild` with "already has a parent"), and `Release()` sets `Visible=false` (without it released sprites freeze on-screen at their last position). Both are documented inline with the playtest dates that found them |
| **Coupling to cut** | `DebugLogger.RegisterModule/Info/Warn` ×3; one hardcoded `ResourceLoader.Load<PackedScene>("res://Prefabs/Effects/PoolParticle.tscn")` → must become an `[Export] PackedScene`; `RagdollPool._Create()` is still a placeholder returning `new Node()`; `Release()` calls `HasMethod("Reset")` + `Call("Reset")` duck-typed — replace with an `IPoolable` interface defined inside the module |
| **Cost** | 2 |
| **Priority** | 8 — (2×2) + (6−2) |

## Build identity, protocol handshake and build overlay

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Multiplayer/BuildInfo.cs` (C#, 121 ln) + `Autoload/BuildOverlay/` (63 ln)<br>`3DMultiplayerTemplate/Scripts/Network/NetworkBuildInfo.cs` (C#, 14 ln)<br>`BrutalArena/Scripts/Network/NetworkBuildInfo.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent |
| **Best impl** | `sundering` — `BuildId` is `<project-version>+<full-git-hash>` with the hash embedded at compile time by an `EmbedGitBuildId` MSBuild target in the `.csproj`, so two builds from different commits cannot silently claim compatibility. The motivating bug is recorded in the file: Godot 4 dispatches RPCs by the class's `[Rpc]` method table, so build drift silently misroutes or drops that class's RPCs — the 2026-07-15 "grenades never detonate" playtest ghost. 3DMPT's is a hand-incremented `ProtocolVersion` int, which relies on remembering to bump it |
| **Coupling to cut** | `BuildInfo`: **none** (reads `ProjectSettings` `application/config/version` + a generated `GitBuildStamp.Hash`); the extraction must carry the MSBuild target and the generated-file pattern, which is the only non-trivial part. `BuildOverlay`: `using Sundering.Autoload` + `using Sundering.Multiplayer`, an F3 toggle, and a `CanvasLayer` autoload |
| **Cost** | 2 |
| **Priority** | 8 — (2×2) + (6−2) |

## Cursor / input-mode ownership stack

| | |
|---|---|
| **Appears in** | `TerryLingers/scripts/managers/InputModeManager.cs` (C#, 182 ln)<br>`3DMultiplayerTemplate/Scripts/UI/LocalInputContext.cs` (C#, 50 ln)<br>`BrutalArena/Scripts/UI/LocalInputContext.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent. TerryLingers models it as a push/pop *stack* of `InputMode`s where the top wins; 3DMPT models it as a *set* of named blockers plus automatic detection of focused text entry and an open dev console. Both exist to stop overlays fighting over `Input.MouseMode` |
| **Best impl** | `TerryLingers` — the stack ordering is the property that actually matters when the ESC menu opens over a card panel over the game; its class doc names every overlay obliged to push on `_Ready` and pop on exit, which is the discipline the module has to teach |
| **Coupling to cut** | TerryLingers: `DebugLogger.Instance` ×2 — nothing else. 3DMPT: `SessionManager.Instance` ×1, `DevConsoleManager.Instance` ×1 (its `IsConsoleOpen()` probe — becomes a registered blocker instead of a direct call, which also removes the `DevConsoleKit` dependency) |
| **Cost** | 2 |
| **Priority** | 8 — (2×2) + (6−2) |

## Text chat

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Communication/TextChatManager.cs` (C#, 169 ln, incl. a pure `ChatPolicy`) + `ChatPolicyTests.cs`<br>`sundering/Autoload/GameManager/ChatManager.cs` (C#, 207 ln) + `Scripts/Multiplayer/Chat/ChatMuteList.cs` (32) + `ChatRateLimiter.cs` (31) + `Scripts/UI/Chat/`<br>`BrutalArena/Scripts/Communication/TextChatManager.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent |
| **Best impl** | `3DMultiplayerTemplate` — the sanitize/length policy is a pure static class with tests (`MaxLength` 256, newline collapse, trim, truncate), separated from the `Node` that does the RPC relay. sundering's has the better *mute* model (a separate `ChatMuteList` + `ChatRateLimiter`) but bakes policy into the manager |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×5 (state gate + peer roster), `LocalInputContext.Instance` ×2 (suppress gameplay input while typing), `PlayerIdentityService.Instance` ×1 (display name) — all three become injected interfaces or `[Export]`s. sundering: `SettingsManager.Instance` ×2, `GameManager.Instance` ×2 |
| **Cost** | 2 |
| **Priority** | 8 — (2×2) + (6−2) |

## Synchronized network clock, tick and timers

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/NetworkClock.cs` (C#, 176 ln) + `MultiplayerTemplate.Tests/NetworkTimeMathTests.cs`<br>`BrutalArena/Scripts/Network/NetworkClock.cs` — same lineage, not a second implementation |
| **Reuse** | 1 (deployed twice) |
| **Best impl** | `3DMultiplayerTemplate` — pure `NetworkTimeMath` (offset/RTT/tick math as static functions over `long` usec) separated from the `Node`, plus named round/match timers, scheduled callbacks and deadlines on top; the math half is unit-tested off the engine |
| **Coupling to cut** | **None.** The file's only `using` is `Godot`; the only `.Instance` references are `NetworkClock.Instance` (itself). No `res://`, no autoload lookups |
| **Cost** | 1 |
| **Priority** | 7 — (1×2) + (6−1) |

## Crash handler, freeze watchdog and crash reports

| | |
|---|---|
| **Appears in** | `Astracide/Autoload/GameManager/Scripts/CrashHandler.cs` (C#, 579 ln) + `CrashHandlerHeartbeat.cs` |
| **Reuse** | 1 |
| **Best impl** | `Astracide` — only implementation. `static` class, no Node needed. Hooks `AppDomain.CurrentDomain.UnhandledException`, `ProcessExit`, **and** `FirstChanceException` — the last specifically because Godot swallows exceptions thrown inside engine callbacks and merely prints them, so they never reach `UnhandledException`. Writes to `user://crash_reports/`; a `.session_active` marker detects a hard kill on the next boot; a 160-entry breadcrumb ring buffer is flushed on stall; a watchdog thread reports a freeze after 10 consecutive missed 1 s heartbeats (consecutive-count rather than elapsed-time, specifically so OS suspend/resume does not false-positive); 20-report retention cap |
| **Coupling to cut** | one call to `PhysicsDeferredQueue.Instance` (an Astracide autoload) — swap to an `[Export]`/parameter or drop. Three further path dependencies to parameterise, all `user://`: `user://crash_reports/` and `user://crash_reports/.session_active` (its own output), plus `user://logs/godot.log` and `.log.1`, which it reads to attach the engine log to a report and which assume Godot's `debug/file_logging` project setting is on. No `res://` paths, no `GetNode("/root/…")`, no other singletons |
| **Cost** | 1 |
| **Priority** | 7 — (1×2) + (6−1) |

## Input device tracker (keyboard/mouse vs gamepad)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/InputDeviceTracker.cs` (C#, 67 ln) |
| **Reuse** | 1 |
| **Best impl** | `sundering` — only implementation. Single source of truth for "which device did the player last use", emitting `DeviceChanged` so prompt glyphs and aim-assist behaviour can subscribe rather than each polling `Input` |
| **Coupling to cut** | `DebugLogger.RegisterModule` / `.Info` (a static call on a global-namespace host type — not `.Instance`, so it was missed on the first grep pass; found when Wave 2 Task 1 actually folded this source into `InputRemapKit`). Otherwise: no `.Instance`, no `res://`, no autoload lookups |
| **Cost** | 1 |
| **Priority** | 7 — (1×2) + (6−1) |

> Judgment note: a natural companion to the already-extracted `InputRemapKit` rather than a
> standalone repo. Worth proposing as an addition to that module instead of a 25th repo.
> **Wave 2 confirmed this**: Task 1 folded it into `InputRemapKit` rather than shipping a
> new repo. See "Already extracted in Wave 2" below.

> GDScript pass: `DynamicInputIcon.gd` (146 ln) in `Crypticism` / `CryptidCrusaders` / `astralpath` does the same job (swap prompt glyphs on device change), but it is a trimmed copy of COGITO's 308-line `addons/cogito/Components/DynamicInputIcon.gd`, sitting on the third-party `addons/input_helper` autoload. Vendored, not authored. **No Reuse increment.**

## Storyteller / event director (composable rollers, cooldowns, precondition gate)

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Events/` (C#) — 16 files, 1441 ln: `EventOrchestrator.cs` 326, `SimEvent.cs` 252, `SplitMix64Rng.cs` 93, `IncidentScheduler.cs` 86, `WorldSnapshot.cs` 77, `WeightedDailyRoller.cs` 74, `EventDispatcher.cs` 73, `CooldownRoller.cs` 72, `CascadeChainWalker.cs` 67, `AttentionStateDeriver.cs` 64, `IRoller.cs` 57, `ThresholdRoller.cs` 53, `IRng.cs` 47, `PlayerAttentionState.cs` 40, `EventPayload.cs` 35, `EventCategory.cs` 25 — with `Shipborn.Sim.Tests/Events/` (8 xUnit files, 1321 ln)<br>`SomeoneCameBack/scripts/event_director.gd` (GD, 846 ln) |
| **Reuse** | 2 — independent, and they picked different scheduling strategies for the same job. UntitledSpaceGame composes `IRoller` strategies (per-tick chance behind a cooldown, per-sim-day boundary roll, world-predicate threshold) behind a global spacing counter. SomeoneCameBack draws from a shuffled deck into a discard pile and schedules 1–2 `beat_hours` per in-game day, with per-event `can_fire_*` predicates. Both fire at most one event at a time, both gate on world state before committing, and both solve repetition — one by cooldown, one by discard pile. **Read the judgment note before relying on this 2** |
| **Best impl** | `UntitledSpaceGame`, decisively. Every file carries an `// ARCH-01: no using Godot;` header and the assembly split enforces it at compile time. The parts worth having: `IRoller` is a `bool TryRoll(IRng, ulong simTick, WorldSnapshot)` seam, so scheduling *strategy* is pluggable and each roller owns its own cooldown; `EventDispatcher.Validate` is a switch whose `_ => false` default **rejects** unrecognised kinds rather than silently accepting them, and it re-checks the precondition the orchestrator already used so target selection and validation stay independent safety nets; `EventOrchestrator.Snapshot`/`Restore` persist the RNG state *and* every per-roller cooldown keyed by roller name, so save/load does not reset the pacing; and target selection draws from the RNG **only when more than one candidate qualifies**, specifically so single-candidate scenarios stay byte-identical across a save round-trip. There is a `StorytellerSaveRoundTripTests` proving that |
| **Coupling to cut** | 14 of the 16 files are namespace-clean. The two that are not: `EventOrchestrator` → `Shipborn.Sim.Persistence.StorytellerSaveState` (becomes a module-owned POCO), and `SimEvent` → `Shipborn.Sim.Tiles.TileCoord` (one field). The real work is neither of those: **`WorldSnapshot` is entirely Shipborn game state** — living-pawn counts per ship, working machines, low-mood pawns — and it is threaded through `IRoller`, `EventDispatcher` and `EventOrchestrator`, so it has to become a `TWorld` type parameter or an `IWorldFacts` seam across all three. `SimEventKind` / `EventCategory` are likewise Shipborn's own content enums, appearing in ten files under `Shipborn.Sim/Events/` (eight consumers plus the two definition sites), and must become caller-supplied ids. `AttentionStateDeriver` takes five booleans named after Shipborn's `PauseMode` — a rename, not a coupling. `SimEvent` + `CascadeChainWalker` are the Phase-8 alert ring buffer that happens to be co-located here; **leave them behind**, which also disposes of the `TileCoord` reference |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

> **Overlaps the Deterministic RNG row — they divide as follows.** `IRng.cs` and
> `SplitMix64Rng.cs` physically live in this directory and are already that row's *best impl*.
> They ship in the RNG module, and this module carries its own duplicate copy rather than
> depending on it — the spec's zero-dependency coupling rule rules out a runtime dependency
> between modules here, so this is the same deliberate duplication trade as every module's own
> `Log.cs`, not something to "fix" back into a shared reference. The line counts above include
> those two files (140 ln) for inventory honesty; this module's own extractable surface is
> ~1,300 lines minus the ~320 of `SimEvent`/`CascadeChainWalker` left behind. Extract the RNG
> module first — it is rank 4 anyway.
>
> Judgment note on the Reuse 2: the second leg is thin, and a reviewer may reasonably score it
> 1, which would put this at Priority 5 (rank ~30–34) instead of 7. `event_director.gd` builds its
> own `PanelContainer`/`Label`/`HBoxContainer` decision-card UI inline, and most of its 846
> lines are game content (`quarrel`, `altar`, `breakdown`, `surge_active`, `fire_stores`); the
> portable residue is maybe 100 lines of deck/beat/predicate logic. It is counted because that
> residue *is* independently-arrived-at scheduling-and-gating, which is exactly what this row
> is, and because its deck/discard anti-repeat is a strategy the C# leg lacks and would want as
> a fourth `IRoller`. Nothing else in this row depends on the count.
>
> Cost note: the reviewer who found this entry estimated Cost 2. It is scored 3 on the design
> doc's own wording — "*one host type that needs replacing with an interface*" is the Cost 3
> line, and `WorldSnapshot` is exactly that, threaded through three files, alongside two content
> enums needing the same treatment. The 1321 lines of xUnit tests pin the behaviour through that
> refactor, which is why it is a 3 and not a 4.
>
> Provenance note: this entry was **missed by the Task 6 deep pass** and added during Task 7
> review. It was a partial-read miss, not an unvisited path — the Deterministic RNG row already
> cited `Shipborn.Sim/Events/SplitMix64Rng.cs` and `IRng.cs` by name, so the directory was
> opened and its other 14 files were not read.

## Voice chat (positional push-to-talk, VAD, per-peer mute)

| | |
|---|---|
| **Appears in** | `TerryLingers/scripts/managers/VoipManager.cs` (C#, 1485 ln) + `scripts/vad/` (`VADProcessor.cs` 474, `SileroSession.cs` 125, `ResponseWindow.cs` 21) + `scripts/data/VadConfigLoader.cs` (58)<br>`3DMultiplayerTemplate/Scripts/Communication/PositionalVoiceChat.cs` (C#, 145 ln)<br>`BrutalArena/Scripts/Communication/PositionalVoiceChat.cs` (182) + `VoiceResampler.cs` (57) — same lineage as 3DMPT, extended |
| **Reuse** | 2 — genuinely independent. 3DMPT's is a dependency-free positional PTT: capture at the engine mix rate, resample to 16 kHz mono PCM, relay through the server, play from the speaker's world position, mic hot only during a match. TerryLingers's is host-authoritative with a per-peer mute matrix replicated from the host, per-peer `MicMode`, per-peer playback buses (`VoipPlayback_{peerId}`), Silero-based voice-activity detection, and a documented STT seam |
| **Best impl** | split by need. `3DMultiplayerTemplate` is the right *module* — 145 lines, no ML dependency, and the resampler is separable. TerryLingers's VAD half is a second, larger module and should not be merged into it |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×11 (match-active gate, peer roster, relay), `LocalInputContext.Instance` ×3, `PlayerIdentityService.Instance` ×2. TerryLingers: `NetworkManager.Instance` ×8, `GameStateManager.Instance` ×7, `VadConfigLoader.Instance` ×2, `RatingsManager.Instance`, `HeatManager.Instance`, `ToastUI.Instance`, `DebugLogger.Instance` ×2, and one `res://scripts/voip/VoipSession.gd` load — TerryLingers's is Cost 4 on its own |
| **Cost** | 3 (extracting 3DMPT's; 4 if TerryLingers's VAD half is in scope) |
| **Priority** | 7 — (2×2) + (6−3) |

## Host-validated world interaction (interactables, reach, line of sight)

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Interaction/` (C#) — `InteractionManager.cs` 64, `NetworkInteractable.cs` 39<br>`TerryLingers/scripts/managers/InteractionManager.cs` (C#, 82 ln) + `scripts/interaction/`<br>`BrutalArena/Scripts/Interaction/` — same lineage as 3DMPT, plus `PromotedChunk.cs` |
| **Reuse** | 2 — independent, and converged on the same shape without sharing code: local peer requests → any-peer RPC lands on host → host validates sender identity and reach → host broadcasts a confirmation to every peer. TerryLingers names its gate `InteractionHostGate`; 3DMPT inlines a `Reach = 4.5f` const and an `RpcRateLimiter` |
| **Best impl** | `3DMultiplayerTemplate` — `NetworkInteractable` is a proper base with a `ValidateOnHost` override, and the rate limiter is already wired in |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×1 (the `Playing`-state gate), and `FindPlayer(peerId)` walks the tree looking for `NetworkPlayer` — that is the real coupling and needs an `IInteractor`/peer-resolver delegate. TerryLingers: `DebugLogger.Instance` ×1 only, but its reach gate reads the actor's camera transform |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

> GDScript pass: `InteractionComponent.gd` / `BasicInteraction.gd` / `HoldInteraction.gd` / `DualInteraction.gd` / `CustomInteraction.gd` / `PlayerInteractionComponent.gd` / `interaction_raycast.gd` appear across `Crypticism`, `CryptidCrusaders`, `astralpath` **and** `ergosphere` — four projects in two unrelated lineages, which looks like strong reuse until you find all of them in `OlderProjects/Cogito/addons/cogito/Components/Interactions/`. Vendored COGITO, trimmed. **No Reuse increment**, and none of them is host-validated in the first place.

## Networked physics props (grab, throw, at-rest sleep, snapshot interpolation)

| | |
|---|---|
| **Appears in** | `TerryLingers/scripts/managers/PhysicsPropManager.cs` (C#, 590 ln) + `scripts/props/PhysicsProp.cs` (409 ln) + `scripts/data/PropRegistry.cs` (49 ln)<br>`3DMultiplayerTemplate/Scripts/Interaction/NetworkPhysicsObject.cs` (C#, 94 ln)<br>`BrutalArena/Scripts/Interaction/NetworkPhysicsObject.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent |
| **Best impl** | `TerryLingers` — it carries the parts a from-scratch version gets wrong: a spawn cap policy, an at-rest disable mechanism validated by a dedicated physics-load spike before it was written, authority reset on release, and a "misfire" path for props that end up somewhere illegal. 3DMPT's is the cleaner 20 Hz host-simulated snapshot interpolation but has no lifecycle policy |
| **Coupling to cut** | TerryLingers: `PropRegistry.Instance` ×4 + ×2 (prop id → `PackedScene`; becomes an injected registry or an `[Export]` array), `NetworkManager.Instance` ×1, `RatingsManager.Instance` ×1 (a game-scoring hook — delete or turn into a signal), `NPCManager.Instance` ×1, `GameStateManager.Instance` ×1, `DebugLogger.Instance` ×2, and it inherits `NetworkedManagerBase`. 3DMPT: `using MultiplayerTemplate.Game` only |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

## Achievements and Steam stats sync

| | |
|---|---|
| **Appears in** | `sundering/Autoload/GameManager/AchievementTracker.cs` (C#, 112 ln) + `SteamStatsManager.cs` (712) + `Scripts/Gameplay/Achievements/` (`AchievementEvaluator.cs` 47, `AchievementHooks.cs` 213) + `Scripts/Resources/Achievements/AchievementResource.cs` (40)<br>`Astracide/Autoload/AchievementManager/AchievementManager.cs` (C#, 653 ln) |
| **Reuse** | 2 — independent |
| **Best impl** | `sundering` — the split is the valuable idea: `SteamStatsManager` is a pure Steam-sync layer with *no game knowledge*, `AchievementTracker` is a single `CreditStat` router, and achievements themselves are `.tres` resources evaluated by a pure `AchievementEvaluator`. It also solves the multiplayer problem the other does not: server-observed events are routed (`Local` / `RemoteRpc` / `Ignore`) so a client who fires the killing shot is credited instead of only the host |
| **Coupling to cut** | sundering: `SteamStatsManager.Instance`, `SteamManager.Instance`, `NetworkHelpers.Instance`, `GameManager.Instance` (one each in `AchievementTracker`); `AchievementHooks` is by design a list of call sites in game code and stays behind in the host. Astracide: `DebugLogger.Instance` ×26, `SteamManager.Instance` ×9, `SFXSpawner.Instance` ×1 |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

## Status-effect / buff framework (stackable, over-time, stat folding)

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Components/Effects/` (C#) — `EffectController.cs` 417, `EffectCore.cs` 316, plus `FattenCore`/`FrailtyCore`/`HexCore`/`ResistCore` (65/32/31/48) and `Scripts/Interfaces/IEffectHost.cs`<br>`Astracide/Scripts/Components/StatusManager/` (C#) — `StatusManager.cs` 76 (abstract), `EntityStatusManager.cs` 302, `PlayerStatusManager.cs` 248 — plus `Subsystems/PlayerUI/Scripts/Buff*.cs` (`BuffCatalog` 44, `BuffIconBar` 263, `BuffIcon` 167) |
| **Reuse** | 2 — independent |
| **Best impl** | `sundering` — stats are *folded* on demand over live effects (`EffectCore.FoldStat(StatId, base)`) instead of maintained as a mutated multiplier array; the fold math is a pure static class; and the same controller hosts effects on any `IEffectHost`, so players and enemies share one implementation. Astracide's is a string-keyed `Dictionary<string, StatusInstance>` with DoT timers, which is simpler but reintroduces the string-key failure mode |
| **Coupling to cut** | sundering: `Audio.Instance` ×4 (effect-apply SFX — becomes a signal), `EffectRegistry.Instance` ×1 (id → `EffectDef` `.tres` — becomes an injected registry, and pairs with the content-registry entry above). `IEffectHost` is a 1-file interface that ships with the module. Astracide: `DebugLogger.Instance` ×22, `GameManager.Instance` ×3, `PhysicsDeferredQueue.Instance` ×1, two `res://assets/Graphics/ScriptIcons/…` `[Icon]` paths |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

## Pooled audio engine (rate-limited SFX, 2D/3D pools, bus management)

| | |
|---|---|
| **Appears in** | `Astracide/Autoload/Audio.cs` (C#, 818 ln)<br>`sundering/Autoload/Audio.cs` (C#, 1003 ln)<br>`TerryLingers/scripts/managers/Audio.cs` (C#, 72 ln) + `SfxManager.cs` (61) + `AudioManager.cs` (14) |
| **Reuse** | 2 — `Astracide` (deployed twice: `TerryLingers/scripts/managers/Audio.cs:6` says "trimmed port of Astracide's Audio… dropped: slow-mo global pitch, crossfades, bus-graph watchdog") and `sundering`, which is **independent**. sundering's header (`Autoload/Audio.cs:5`) says "Ported from Autoload/Audio.gd" — its own GDScript, not Astracide's C# — and it carries none of Astracide's identifying features: no `MAX_SAME_SOUND_INSTANCES`, no `RATE_LIMIT_WINDOW`, no QuickAudio/Bryce Dixon/MIT attribution, and `Audio.cs:589-590` records per-sender rate limiting as an unimplemented FOLLOW-UP |
| **Best impl** | `Astracide` for breadth (per-stream and per-id rate limiting, a 32-deep `AudioStreamPlayer3D` pool, global pitch scale for slow-mo, and a watchdog that periodically scans `AudioServer` for a muted master or a left-solo'd bus — the "all audio drops out until you pause" bug). `sundering`'s is the better *tuned* one: it documents why Godot's default `MaxDistance` 2000 silences sounds visible on screen at the game's camera zoom, and exposes the falloff as `[Export]`s |
| **Coupling to cut** | sundering: `DebugLogger` module registration; two `[Rpc]` methods (`sync_sound_2d`, `sync_sound`) that make the module multiplayer-aware — the module should emit locally and let the host wrap the RPC; and those RPCs currently take a raw `res://` sound path on the wire (flagged in-source as a follow-up to hydrate by id instead), which a module must not do. TerryLingers: `DebugLogger.Instance`, and it depends on an `AudioBuses.Sfx` bus it creates at startup. Astracide: `DebugLogger` + `PhysicsDeferredQueue`. If Astracide's is chosen, the third-party licence (MIT, Bryce Dixon, `Godot_QuickAudio`) must be carried into the module |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

> Judgment note: audio is present in 3 of 7 projects as 2 independent implementations —
> the strongest combined demand signal in the survey. Reuse 2 is the defensible count.

> GDScript pass: audio is the single most-deployed thing in the back-catalog and **none of it is a third implementation.** `Crypticism` / `CryptidCrusaders` / `astralpath` autoload the third-party addon directly (`res://addons/quick_audio/Audio.gd`). `ergosphere/Autoload/Audio.gd` and `brown-note/Autoload/Audio.gd` are byte-identical to each other and are an *enhanced fork of that same addon* — the header says so: "Based on Bryce Dixon's QuickAudio… Distributed under MIT License". That is the direct ancestor of `Astracide/Autoload/Audio.cs`, which is already this row's first leg and already carries the QuickAudio attribution. `light-lag/autoload/audio.gd` (131 ln) is genuinely its own code but is a two-voice crossfade/ambience player with, in its own words, "no pooling, no throttling" — not this system. **No Reuse increment; 5 apparent implementations collapsed to 0 new.**

## Music director (playlist state machine, network-synced)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/MusicStateController.cs` (C#, 268 ln)<br>`Astracide/Autoload/GameManager/Scripts/WaveManagement/MusicManager.cs` (C#, 572 ln) |
| **Reuse** | 2 — independent, and complementary rather than duplicated: sundering's separates an unsynced menu/lobby playlist (each peer shuffles its own) from a server-authoritative in-match playlist that advances on its own and is never re-triggered by a round boundary; Astracide's reacts to wave state |
| **Best impl** | `sundering` — the menu/lobby-vs-match split and the explicit "not re-triggered at round boundaries" rule are the two things that make game music stop stuttering, and both are `[Export]`-configurable (`MenuLobbyPlaylist`, `InGameMusic`, `MusicFadeInSeconds`) |
| **Coupling to cut** | sundering: `Audio.Instance` ×3 (so it either depends on the audio module or takes an `IAudioSink`), `GameManager.Instance` ×1 (match-start signal — becomes a public `StartMatchMusic()`). Astracide: `DebugLogger.Instance` ×24, `GameManager.Instance` ×2, one `res://assets/Graphics/ScriptIcons/…` `[Icon]` path |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

## Transport abstraction (ENet + Steam behind one handler) and LAN discovery

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/` (C#) — `EnetTransport.cs` 128 (direct IP + UDP-broadcast LAN discovery on port 8911), `SteamTransport.cs` 282<br>`sundering/Scripts/Multiplayer/networks/` (C#) — `NetworkHandlerBase.cs` 153, `ENetNetwork.cs` 240, `SteamNetwork.cs` 749 — swapped by `Autoload/NetworkManager.cs` (683) via a `MultiplayerNetworkType` enum<br>`BrutalArena/Scripts/Network/` — same lineage as 3DMPT<br>`TerryLingers/scripts/managers/NetworkManager.cs` (651) — **ENet only**; `:98-99` documents a two-method seam ("Phase 4 Steam swap changes ONLY these two methods") but no second transport exists |
| **Reuse** | 2 — `3DMultiplayerTemplate` and `sundering`, independent. TerryLingers is **not** counted: it has a designed seam, not an implementation |
| **Best impl** | `3DMultiplayerTemplate` — the two transports are peers behind one surface with no scene indirection, and `EnetTransport` carries the LAN discovery (bind a `PacketPeerUdp` listener on 8911, broadcast to `255.255.255.255`) that neither other project has. sundering's `SteamNetwork` is far more battle-tested but is 749 lines and instantiates each transport from a `PackedScene` |
| **Coupling to cut** | 3DMPT `EnetTransport`: `DebugLogger.Instance` ×4, `SessionManager.Instance` ×1. 3DMPT `SteamTransport`: `DebugLogger.Instance` ×6, `SessionManager.Instance` ×1, `user://steam_lobby.state` (`:12`), `public const int AppId = 480` (`:18`, also written to the `SteamAppId`/`SteamGameId` env vars at `:59-60`) — must become an `[Export]`. sundering `NetworkManager`: `TransitionManager.Instance`, `SteamManager.Instance`, `NetworkHelpers.Instance`, `GameManager.Instance` ×1 each, plus three hardcoded `res://` paths (`Prefabs/UI/main_menu.tscn`, `Prefabs/Networks/steam_network.tscn`, `Prefabs/Networks/enet_network.tscn`) — the last two because transports are `PackedScene`s, so the module must switch to plain types. sundering `NetworkHandlerBase`: `GameManager.Instance` ×2, `SteamManager.Instance` ×1. `ENetNetwork`: `GameManager.Instance` ×1. `SteamNetwork`: `SteamManager.Instance` ×7, `GameManager.Instance` ×2, `NetworkManager.Instance` ×1 |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

> Depends on the Steam-wrapper entry above for its Steam leg; the ENet leg and LAN discovery
> stand alone and could ship first.

## Session state machine, compatibility gate and dedicated-server bootstrap

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/SessionManager.cs` (C#, 398 ln) + `NetworkBuildInfo.cs` (14) + `server.cfg.example`<br>`sundering/Autoload/NetworkManager.cs` (683 ln — lifecycle handled inline, no session-state type) + `Scripts/Multiplayer/BuildInfo.cs` (121)<br>`BrutalArena/Scripts/Network/SessionManager.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent. `TerryLingers` is deliberately **not** counted here: its `scripts/managers/SessionManager.cs` (362) is round-structure and results (`SessionResultsReceived`, `CurrentRound`/`TotalRounds`, rotation planning), not a network session lifecycle; its connection lifecycle is inline in `NetworkManager.cs` and its phase machine (`GameStateManager`, 2401 ln) is game content |
| **Best impl** | `3DMultiplayerTemplate` — an explicit `SessionState` enum (`Offline/Connecting/Lobby/Loading/Playing/Results`) is the thing sundering lacks and pays for (its `ARCHITECTURE.md` §4 records the same problem one layer up: a typed `MatchStateMachine` coexisting with scattered booleans). It also rejects incompatible builds *before* peer registration, and detects dedicated-server mode from `DisplayServer.GetName() == "headless"` plus `--server`, with `--port=` / `--server-name=` / `--max-players=` overriding a `res://server.cfg` |
| **Coupling to cut** | 3DMPT `SessionManager`: `DebugLogger.Instance` ×13, `MatchSceneCoordinator.Instance` ×3 (so scene-sync is a collaborator, not an internal — see the next row), one hardcoded `res://server.cfg` default (`:366`). The build/protocol gate is the build-identity entry above, and would be consumed rather than duplicated. sundering: no separable session type exists — extracting this leg means writing the state enum, not lifting it |
| **Cost** | 3 |
| **Priority** | 7 — (2×2) + (6−3) |

## Screenshot capture

| | |
|---|---|
| **Appears in** | `sundering/Autoload/ScreenshotManager/` (C#, 97 ln + `screenshot_manager.tscn`) |
| **Reuse** | 1 |
| **Best impl** | `sundering` — only implementation. `CanvasLayer` autoload; F12 anywhere writes a PNG to `user://screenshots/` and shows a ~2 s toast, with the capture taken *before* the toast is shown so the toast is never in the shot, and a monotonic generation token so a second screenshot restarts the hide countdown instead of the first timer hiding the second toast early |
| **Coupling to cut** | `DebugLogger.RegisterModule/Info` ×2; requires an InputMap action named `screenshot`; the toast `Label` arrives as a typed `[Export]` wired through `node_paths` in the shipped `.tscn` (so this is one of the modules that legitimately ships a `.tscn` per the module contract) |
| **Cost** | 2 |
| **Priority** | 6 — (1×2) + (6−2) |

## Connection quality monitor

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/ConnectionQualityMonitor.cs` (C#, 212 ln) + `ConnectionQualityPolicyTests.cs`<br>`BrutalArena/Scripts/Network/ConnectionQualityMonitor.cs` — same lineage<br>`sundering/Autoload/NetDebug.cs` (83 ln) is a thinner, differently-shaped net-debug readout |
| **Reuse** | 1 (deployed twice); sundering's `NetDebug` is adjacent, not equivalent |
| **Best impl** | `3DMultiplayerTemplate` — rolling ping/jitter/packet-loss derived from the clock's probe traffic (no extra RPC), a pure `ConnectionQualityPolicy` classifier into `Excellent/Good/Degraded/Timeout` that is unit-tested, and a `ConnectionQuality` record with a display string |
| **Coupling to cut** | `NetworkClock.Instance.ProbeSent` / `.SampleReceived` ×3 — a hard dependency on the network-clock module, so these two extract together or the monitor takes an `IProbeSource`; `SessionManager.Instance.MatchEnded += Reset` ×1 — swap to a public `Reset()` the host calls |
| **Cost** | 2 |
| **Priority** | 6 — (1×2) + (6−2) |

## Weather, season and day/night cycle director (GD) — ✅ EXTRACTED as `WeatherKit` (Wave 8)

| | |
|---|---|
| **Appears in** | `Crypticism/Subsystems/WeatherSystem/` (GD) — `WeatherController.gd` 474, `WeatherEffectManager.gd` 79, plus 7 tiny resource types (`WeatherResource` 36, `SeasonResource`, `PrecipitationResource`, `SkyColourResource`, `AmbientAudioResource`, `WeatherEffectResource`, `WeatherOccurrenceResource`)<br>`CryptidCrusaders/Subsystems/WeatherSystem/`, `astralpath/Subsystems/WeatherSystem/` — same lineage (A), diverged |
| **Reuse** | 1 (deployed three times across one fork lineage) |
| **Best impl** | `Crypticism` — the longest-lived of the three. Weighted weather selection with per-weather duration, a day/night cycle driven by four normalised day-fraction thresholds (`sunrise_start/peak`, `sunset_start/end`) rather than hardcoded clock times, sun colour interpolated between three `@export` colours, day/night ambience players swapped from the weather resource, and a `WeatherEffectManager` that spawns timed one-shot effects (lightning, tornado, thunder) near a supplied `Camera3D`. Five signals out — `weather_changed`, `weather_type_changed`, `time_of_day_changed`, `day_changed`, `day_skipped` — so the game subscribes rather than the controller reaching into the game |
| **Coupling to cut** | **None found.** Zero `X.Instance`, zero `get_node("/root/…")`, zero `res://` string paths — every asset arrives as a `PackedScene`/`AudioStream` inside a `.tres`. Everything the controller touches comes in through `@export`: `world_environment: WorldEnvironment`, `directional_light: DirectionalLight3D`, `weathers: Array[WeatherResource]`. The only work is the hand-port |
| **Cost** | 2 (1 + 1 GD port) |
| **Priority** | 6 — (1×2) + (6−2) |

> Promoted because no C# project has a weather or day/night system at all (verified: zero
> `.cs` filenames matching weather/daynight/timeofday across all seven).
>
> Judgment note: about half this subsystem's *value* is authored content — a dozen particle
> `.tscn`s and 6 ambience scenes — which a module cannot ship. What extracts is the ~640 lines
> of controller plus the seven resource types, i.e. the schema and the cycle logic, with the
> demo project supplying throwaway particles. That is still worth having, but do not expect
> rain to come out of the box.

## Wave-function-collapse GridMap level generator (GD, `@tool`) — ✅ EXTRACTED as `WfcKit` (Wave 8)

| | |
|---|---|
| **Appears in** | `akashic/Subsytems/WFC/` (GD) — `nodes/WFCMapGenerator.gd` 576 (`@tool extends GridMap`), `scripts/mesh_lib_definer.gd` 65, `mesh_lib_rule_set.gd` 59, `mesh_lib_rule.gd` 59, `mesh_lib_rule_item.gd` 8, `mesh_lib_item.gd` 12 |
| **Reuse** | 1 |
| **Best impl** | `akashic` — only implementation, and it is an *editor workflow*, not just an algorithm: define meshes → auto-generate a `MeshLibrary` with previews → paint adjacency rules per face (`front/back/left/right/up/down` as `MeshLibRule` arrays) → collapse. It ships the parts a from-scratch WFC skips: a `generation_lock` and a separate `clean_lock` so an inspector click cannot nuke a hand-edited map, `SortingMode.ENTROPY` cell ordering, `conflict_repair`, `allow_empty_cells`, per-item and per-rule-item `weight`, `ignore_rotation` / `starter_tile` flags, a `delay_between_tries` so the editor stays responsive, and `error_out` / `remaining_cells` / `time` readouts for debugging a failed collapse |
| **Coupling to cut** | **None.** Zero autoloads, zero `res://` paths, zero `preload`, zero `get_node`. Every input is an `@export` on the node or on one of the five plain `Resource` types, and the output is the node's own `GridMap` cells. It is the cleanest thing in the entire back-catalog |
| **Cost** | 2 (1 + 1 GD port) |
| **Priority** | 6 — (1×2) + (6−2) |

> Promoted because no C# project generates levels this way — `containment/Core/Generation/`
> is a reject-and-reroll solvability gate and `Astracide`'s `ModuleGeneration/` rolls item
> stat blocks; neither is spatial.
>
> Porting caveat for the README: the `@tool` half is the point. A C# port has to keep working
> in the editor (inspector-button `set =` properties become `[Export]` + setter, and the
> preview generation needs `Engine.IsEditorHint()` guards), which is the only part of this
> that is not mechanical.

## Adaptive wave / encounter director

| | |
|---|---|
| **Appears in** | `Astracide/Autoload/GameManager/Scripts/WaveManagement/` (C#) — `SpawnManager.cs` 1961, `ChampionManager.cs` 209 — and `WaveManagement/WaveAI/` — `WaveManager.cs` 2148, `WaveCompositionBuilder.cs` 973, `WavePerformanceTracker.cs` 359, `WavePointsCalculator.cs` 356, `SquadDiversityTracker.cs` 53<br>`sundering/Scripts/Gameplay/Enemies/EnemyWaveDirector.cs` (181) + `EnemyWaveCore.cs` (61) + `Scripts/Resources/Enemies/EnemyWaveConfig.cs` (34) + `Scripts/Test/EnemyWaveHarness.cs` |
| **Reuse** | 2 — independent |
| **Best impl** | split. `sundering`'s shape is right — a pure `EnemyWaveCore` driven by a `wave_config.tres`, with a headless harness — but it is a thin population trickle. `Astracide`'s is the real director: a points budget per wave, composition built from squad templates with a diversity tracker, and a performance tracker that adapts the budget to how the player is actually doing |
| **Coupling to cut** | `WaveManager` is the blocker: `GameManager.Instance` ×62 and `DebugLogger.Instance` ×89, plus `AchievementManager.Instance` ×3 and `StatTracker.Instance` ×1. The genuinely portable slice is the three helpers, which are nearly clean — `WavePointsCalculator` has only `DebugLogger.Instance` ×11 and no other coupling; `WaveCompositionBuilder` adds `GameManager.Instance` ×2; `WavePerformanceTracker` adds ×3. `sundering`'s `EnemyWaveCore` has **zero** couplings; its `EnemyWaveDirector` has `GameManager.Instance` ×3 + `EnemyRegistry.Instance` ×1 |
| **Cost** | 4 |
| **Priority** | 6 — (2×2) + (6−4) |

> Judgment note: scope this to the *budget + composition* core (`WavePointsCalculator`,
> `WaveCompositionBuilder`, `WavePerformanceTracker`, `EnemyWaveCore`) and leave both
> `WaveManager` and `SpawnManager` behind. Extracting `WaveManager` itself is a Cost 5.

> GDScript pass — deliberately **not** counted: `SomeoneCameBack/scripts/event_director.gd` (846 ln) is a deck/discard beat scheduler that guarantees 1–2 story beats a day and owns its own decision-card panel. It paces content, but it has no points budget and no performance adaptation, which are the two things this row is actually about, and its event bodies (`fire_quarrel`, `fire_stores`, the altar/breakdown state) are game content. Likewise `Crypticism/Scripts/Managers/entity_spawn_controller.gd` (260 ln) + `spawn_points_controller.gd` (116 ln) is distance-driven ambient wildlife population, i.e. the `SpawnManager` half already listed here, not the director half. `event_director.gd` is not unplaced, though — it is the second leg of the **Storyteller / event director** row (rank 15), which is about scheduling and precondition gating rather than budget adaptation. The two rows divide on exactly that line: *this* row is "how much to throw at the player and of what composition"; that one is "which scripted event fires next, when, and does the world permit it".

## Shader / asset warm-up (boot-time precompilation)

| | |
|---|---|
| **Appears in** | `Astracide/Scripts/UI/ShaderWarmup.cs` (C#, 789 ln, 3D)<br>`sundering/Scripts/UI/MainMenu/ShaderWarmup.cs` (C#, 368 ln, 2D) |
| **Reuse** | 1, deployed twice — sundering's header states it is a "2D port of Astracide's ShaderWarmup (3D); much simpler — no environment mirroring, no per-mesh shader variants" |
| **Best impl** | `Astracide` for coverage (batched instantiation, weapon scenes warmed with Z-clip, champion-modifier variants, an `[Export] Array<PackedScene>` escape hatch for extras); `sundering` for a clean shape (boot scene → warm in an offscreen `SubViewport` for a couple of frames → `warmup_complete(warmedCount)` signal → main menu), with a static `_pinned` list keeping the warmed resources alive for the process lifetime |
| **Coupling to cut** | sundering enumerates content from nine registry autoloads (`ProjectileRegistry` ×3, `VfxRegistry` ×2, `PropRegistry` ×2, `PerkRegistry` ×2, `MaterialRegistry` ×2, `FrameRegistry` ×2, `FractureRegistry` ×2, `EnemyRegistry` ×2, `EffectRegistry` ×2) plus `TransitionManager.Instance` ×1 — every one of those becomes "the host hands me an `IEnumerable<PackedScene>`". Astracide adds `DebugLogger.Instance` ×14, `GameManager.Instance` ×9, `TransitionManager.Instance` ×4, and uses `System.Reflection` (`BindingFlags.Instance`) |
| **Cost** | 3 |
| **Priority** | 5 — (1×2) + (6−3) |

> GDScript pass: `ShaderPrecompiler.gd` (43 ln) + `ShaderSpace.gd` (119–135 ln) appear in `Crypticism`, `CryptidCrusaders` and `ergosphere` — but both files ship inside the third-party **COGITO** template (`OlderProjects/Cogito/addons/cogito/Assets/Shader/`), so they are vendored, not authored. **No Reuse increment.**

## HPA* hierarchical pathfinding

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Pathfinding/` (C#) — `HpaPathfinder.cs` 641, `HpaGraph.cs` 293, `AStarNode.cs` 48, `HpaEdge.cs` 34 — with `Shipborn.Sim.Bench/Benchmarks/HpaPathBenchmarks` |
| **Reuse** | 1 |
| **Best impl** | `UntitledSpaceGame` — only implementation, and an unusually finished one: abstract A* over a room-cluster graph, refined per-segment with tile-level A*, lazy dirty-flag invalidation driven by `TileGrid.OnTileChanged`, allocation-free hot path via `SimObjectPool<AStarNode>`, a stated sub-1 ms typical / sub-3 ms invalidation budget, and a BenchmarkDotNet suite that measures it |
| **Coupling to cut** | no Godot import and no singletons, but three intra-assembly dependencies: `Shipborn.Sim.Pooling.SimObjectPool` (ships with the module or is replaced), and `Shipborn.Sim.Tiles.TileGrid` / `TileCoord` — the grid needs to become an `ITileGrid` interface (walkability query + a change event) defined inside the module |
| **Cost** | 3 |
| **Priority** | 5 — (1×2) + (6−3) |

## Mod loader (pck discovery, manifest validation, registry injection)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/ModLoader/ModLoader.cs` (C#, 200 ln) + `Autoload/ModRegistrar/ModRegistrar.cs` (132) + `mod-sdk/` + `docs/architecture/MODDING.md` + `Scripts/Test/Fixtures/Mods/` |
| **Reuse** | 1 |
| **Best impl** | `sundering` — only implementation. Static and path-parameterised so a headless harness can drive it against a temp directory; multi-root scan in priority order (a local `user://mods` copy overrides a Workshop subscription, and the override is logged rather than silent); manifest + `content.pck` hashing feeding a multiplayer handshake summary; mods are opt-in, so a fresh install starts with everything disabled; a failed load marks that mod failed and continues, which cannot desync because identical files fail identically on every peer |
| **Coupling to cut** | the discovery half (`ModLoader`) is path-parameterised and essentially free-standing. `ModRegistrar` is the coupled half: it must run as the *last* autoload and calls `RegisterExternal` on each concrete registry, so it depends on the content-registry module's interface. It also contains the project's single audited `ResourceLoader.Load(path)` exception, which the module must document rather than hide |
| **Cost** | 3 |
| **Priority** | 5 — (1×2) + (6−3) |

## Synchronised match-scene load (peer readiness, late join)

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/MatchSceneCoordinator.cs` (C#, 168 ln) + `MatchSceneMount.cs` (12)<br>`BrutalArena/Scripts/Network/MatchSceneCoordinator.cs` — same lineage |
| **Reuse** | 1 (deployed twice) |
| **Best impl** | `3DMultiplayerTemplate` — only implementation, and it solves the specific problem that "everyone calls `ChangeSceneToFile`" does not: a threaded load per peer, a `_waitingFor` set that gates match start on every peer reporting ready, a `_loadGeneration` counter so a superseded load cannot land late, and a late-join path that mounts the already-active scene. `MatchSceneMount` is a 12-line component that registers the container node, replacing the usual owner-name convention |
| **Coupling to cut** | `SessionManager.Instance` ×12 — by far the heaviest coupling of the three transport-family rows, and the reason this cannot ship before the session row settles; it reads session state and peer roster and pushes state transitions back. `DebugLogger.Instance` ×4. One hardcoded `public const string DefaultMatchScene = "res://scenes/gameplay/example_arena.tscn"` — must become a required parameter |
| **Cost** | 3 |
| **Priority** | 5 — (1×2) + (6−3) |

> Judgment note: extract **after** the session row, or together with it. On its own the ×12
> `SessionManager.Instance` count would make this Cost 4; it is Cost 3 only on the assumption
> that the session module exists to depend on.

## Resource-driven dialogue box (typewriter, branching-ready) (GD)

| | |
|---|---|
| **Appears in** | `astralpath/Scripts/UI/dialogue_control.gd` (GD, 127 ln) + `Scripts/Resources/DialogueLine.gd` (9) + `DialogueResource.gd` (17) + `Autoload/registry/DialogueRegistry.gd` (24)<br>`brown-note/Scripts/UI/dialogue_control.gd` (GD, 144 ln) + `Scripts/Resources/Dialogue/DialogueLine.gd` (8) + `DialogueResource.gd` (16) |
| **Reuse** | 1 (deployed twice, across two *different* lineages) — this is a copy-paste, not two designs. Same three filenames, same `class_name`s, and the same method sequence in the same order (`start_dialogue` → `display_current_line` → `animate_text` → `_on_text_animation_complete` → `close_dialogue` → `end_dialogue`), down to an identical `@export var text_speed: float = 0.01 # Time per character` comment. It crossed from Lineage A to Lineage B by hand |
| **Best impl** | a merge, leaning `brown-note`. brown-note's has the two behaviours that make a dialogue box feel finished: click-to-complete (first input snaps the tween to full text, second advances) and a per-character typing sound with a `typing_sound_interval` and randomised pitch range. astralpath's has the better *data* model — `DialogueLine` carries `npc_text` **and** `player_response`, and `DialogueResource` carries `NPC_Name` + a `dialogue_id` that a `DialogueRegistry` autoload indexes, which is the seam a branching system would need |
| **Coupling to cut** | astralpath: `@export var player: TherapistPlayer` (a game type — becomes a signal or an untyped `Node`), and the `DialogueRegistry` autoload (which is the content-registry entry, so it is a dependency rather than a coupling). brown-note: `Audio.play_sound(...)` / `Audio.play_sound_with_random_pitch(...)` ×2 on the QuickAudio autoload — becomes an `[Export] AudioStreamPlayer` or an emitted signal. Both are welded to their own `PanelContainer`/`RichTextLabel`/`Button` layout, arriving as `[Export]`s, so the module ships a `.tscn` |
| **Cost** | 3 (2 + 1 GD port) |
| **Priority** | 5 — (1×2) + (6−3) |

> Promoted because no C# project has a dialogue system (`ConfirmDialog.cs` in sundering is a
> modal yes/no, unrelated).
>
> Judgment note: at ~150 lines plus two 10-line resources this is near the size floor the
> *Toast* candidate was rejected at. It survives where the toast did not because the
> `.tres`-authored `DialogueResource` is the reusable part and it is engine-agnostic — but if
> a general UI kit is ever scoped, fold this in rather than shipping a repo for it.

## 3D active ragdoll (physical rig, pose driving, LOD)

| | |
|---|---|
| **Appears in** | `BrutalArena/Scripts/ActiveRagdoll/` (C#) — `PhysicalRigBuilder.cs` 424, `ActiveRagdollController.cs` 198, `PoseDriver.cs` 28, `RagdollLod.cs` 20, `ActiveRagdollTuning.cs` 15 |
| **Reuse** | 1 — `sundering/Scripts/Entities/Ragdolls/` is 2D (`Ragdoll.cs` 286, `RagdollColorApplier.cs` 105) and shares nothing but the word |
| **Best impl** | `BrutalArena` — only implementation. Builds a `PhysicalBone3D` rig from a `Skeleton3D`, keys bodies by bone index so one logical part can own several bodies (an arm is upper arm + forearm, and a sever takes the forearm with it), velocity-steers toward a stand pose anchored at the server-authoritative transform every physics tick, with flinch/stagger/knockdown/death states and an LOD tier |
| **Coupling to cut** | zero `X.Instance`, zero `res://`, zero `GetNode("/root/…")` — but three namespace-level dependencies that are the real cost: `MultiplayerTemplate.Combat` (`NetworkEnemy`, `BodyState`, part enums), `MultiplayerTemplate.Gore` (`GoreDirector`, which owns attachment), and `MultiplayerTemplate.MeshPipeline` (`SkeletonFactory`, `EnemyRigResource`). The module needs its own part taxonomy and a `IRagdollHost` transform/state source |
| **Cost** | 4 |
| **Priority** | 4 — (1×2) + (6−4) |

> GDScript pass: `Ragdoll.gd` (271 ln) + `Ragdoll_Rigid.gd` + `Ragdoll_Older.gd` + `ExperimentalRagdoll.gd` in `astralpath` / `CryptidCrusaders` (one lineage) and `ragdoll.gd` (66 ln) in `brown-note` are *passive* ragdolls: copy the animated `Skeleton3D` pose onto `PhysicalBone3D`s, inherit the parent's velocity with a variation factor, then watch for instability (per-bone movement/velocity caps, a position history ring, an instability counter). That is the activation-and-stability problem, not the pose-driving problem this row is about. **No Reuse increment** — but the velocity-inheritance and instability-detection halves are worth reading if this row is ever scheduled, because BrutalArena's has neither.

---

## Not scheduled (Cost 5 — recorded for the record)

### Background sim thread + double-buffered render bridge

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Threading/` (C#) — `ShipSimDomain.cs` 3273, `PauseBarrier.cs` 164, `PauseMode.cs` 24 — with `Shipborn.Sim/Bridge/` (`SimBridge.cs` 66, `RenderState.cs` 56, `SimCommand.cs` 326, `*RenderData.cs`) and `Scripts/Bridge/ShipThreadNode.cs` (159) + `CachedDomainRenderProxy.cs` (97)<br>`sundering/Scripts/Levels/FallingSand/DestructibleTileMap` — its own worker thread with tick/done gates and a buffer swap, inside a ~8.8k-line partial class<br>`UntitledSim/extension/src/threading/` (C++ GDExtension) — `chunk_task_manager.h/.cpp` (pure-C++ compute on `WorkerThreadPool` tasks, thread-safe enqueue only) + `mesh_upload_queue.h/.cpp` (`std::queue` behind a `std::mutex`, drained on the main thread under a **frame budget**) |
| **Reuse** | 3 — independent. `UntitledSim`'s is a third arrival at the same shape from a third language: worker-thread compute → thread-safe hand-off queue → frame-budgeted main-thread commit. Its frame budget on the commit side is the one idea neither C# leg has. Counted for the record only; the row stays unscheduled |
| **Best impl** | `UntitledSpaceGame` — the boundary is enforced, not merely intended: `Shipborn.Sim/` may not `using Godot`, commands cross in as typed `SimCommand` records, state crosses out as immutable `RenderData` snapshots, and a `RenderProxyMutationLintTests` xUnit test *fails the build* if a render proxy calls `AddChild`/`RemoveChild`/`QueueFree` inside its per-frame tick (the v1.0 perf root cause) |
| **Coupling to cut** | not a coupling problem — a shape problem. The reusable content is an architecture (assembly split + command/snapshot bridge + pause barrier + a lint test), not a class; `ShipSimDomain` is 3273 lines of Shipborn game state. Extracting this means designing a generic `SimDomain<TCommand, TSnapshot>` from scratch and porting two games onto it |
| **Cost** | 5 |
| **Priority** | n/a — not scheduled (would score 7 — (3×2) + (6−5)) |

> The `CachedDomainRenderProxy` + mutation-lint-test pair is separable from the rest at
> Cost 2 and may be worth pulling out on its own; the threading model is not.

---

## Considered and rejected

- **`WorldCamera`** (`sundering/Scripts/Components/WorldCamera.cs` 55, `UntitledSpaceGame/Scripts/Render/WorldCamera.cs` 185) — filename collision only. sundering's compensates gameplay zoom for the root viewport's `ContentScaleFactor`; UntitledSpaceGame's is free pan/zoom with trackpad gesture support. Two unrelated systems, Reuse 1 each, neither individually worth a module.
- **Toast / transient notification banner** (`TerryLingers/scripts/ui/ToastUI.cs` 40, `UntitledSpaceGame/Scripts/UI/TravelAckToast.cs`, `sundering/Scripts/UI/PersonalUI/InfoUI/PlayerStatusToast.cs`) — three independent implementations, but 40 lines each and each welded to its own `.tscn` layout and theme. Not enough code to justify a repo; belongs as a widget inside whichever UI kit gets built.
- **`ButtonSoundManager`** (`sundering` 77 ln, `Astracide` 381 ln) — one implementation ported twice (both key off the same `"sound_buttons"` group and the same `_moduleName`/`EnableDebug` convention; sundering's header says "ported from ButtonSoundManager.gd"). Astracide's diverged furthest, adding hover/press scale and brightness tweens. Should fold into the audio module as an optional node, not stand alone.
- **`QuitGuard`** (`sundering/Autoload/QuitGuard/` 96 ln) — self-contained in principle, but its behaviour is defined by two project facts: membership in a `"game_scenes"` group and a project-owned `ConfirmDialog` (`using Sundering.UI`). What remains after cutting both is `AutoAcceptQuit = false` plus a notification handler — about ten lines.
- **Damage routing / resolution** (`Astracide/Autoload/DamageBus.cs` 358, `BrutalArena/Scripts/Combat/DamageResolver.cs` 95 + `DamageQueries.cs` 111 + `ImpactDamageCalculator.cs` 36, `sundering/Scripts/Components/Health/HealthCore.cs` 1288 + `Scripts/Interfaces/IDamageable.cs`) — three independent implementations, so the reuse signal is real, but nothing survives generalisation: BrutalArena's is locational (poise, body parts, chunk promotion), sundering's is 2D with terrain-material contact damage, Astracide's carries ricochet SFX cooldowns and armour. `DamageBus` alone reaches `DebugLogger.Instance` ×12, `GameManager.Instance` ×3, `StatTracker.Instance` ×2, `AchievementManager.Instance` ×2, `DamageNumberManager.Instance` ×1. The portable residue is an `IDamageable` interface and a `DamageInfo` record — too thin to ship.
- **Post-processing effect stack** (`Astracide/Subsystems/PostProcessing/` — 18 `CompositorEffect` scripts + 5 accessibility colour-blind filters + `Scenes/Player/PostProcessing/post_processor.tscn` + `Scripts/Player/PostProcessing/ScreenEffectsManager.cs`) — genuinely reusable and the accessibility filters are valuable, but it is GDScript (mandated: the `PostProcessShader` base class is GDScript so subclasses must match), the `post_process_shader.gd` base is a widely-circulated public template rather than original work, and the design doc puts shader assets out of scope except where a module needs one to function. Revisit if an accessibility module is ever scoped.
- **Procedural item generator** (`Astracide/Autoload/GameManager/Scripts/ModuleGeneration/` — `ModuleGenerator.cs` 2288, `ModuleValueDatabase.cs` 453, `ModuleDescriptionGenerator.cs` 488, `ModuleFusionManager.cs` 772) — a real and unusual system (rolls stat blocks *and* generates human-readable descriptions for them), but Reuse 1 and every value table is Astracide's balance. sundering's equivalent content is hand-authored `.tres`, so there is no second data point to generalise against.
- **Colony-sim job/work-giver AI** (`UntitledSpaceGame/Shipborn.Sim/AI/` — `JobQueue.cs` 150, `JobExecutor.cs` 157, `ReservationMap.cs` 133, `ThinkTree.cs` 129, 5 `WorkGivers/`) — clean, engine-free, benchmarked, and Reuse 1. Held back only because it is genre-bound (a RimWorld-shaped job system) and nothing else in the pool would consume it; promote if a second colony-sim appears.
- **Solvability-gated content generator** (`containment/Core/Generation/` — `SolvabilityGate.cs` 17, `ISolvabilityPredicate.cs` 10, three predicates, `Generator.cs` 63) — the *idea* (reject-and-reroll generation behind composable veto predicates) is the transferable part and it is already written down in `containment/DESIGN-SPEC.md` §6. The code is 40 lines of interface plus game-specific predicates.
- **Terminal / command-line game UI** (`containment/Terminal.cs` 198) — command history, up-arrow recall, `RichTextLabel` log, status strip. Overlaps `DevConsoleKit` enough that the right move is to extend that module if a diegetic-terminal mode is ever wanted, not to ship a second console.
- **Gore / mesh segmentation pipeline** (`BrutalArena/Scripts/Gore/` 1064 ln + `Scripts/MeshPipeline/` 2292 ln) — Reuse 1, and `mesh_slicing.md` records that the intended production version offloads the heavy mesh work to a native GDExtension backend that this project does not have. Extraction would ship the slow path.
- **Balance-simulation test harness** (`containment/Core.Tests/Balance/` — `IBalancePolicy` + 6 autoplay policies + `BalanceSimulationTests.cs`) — playing the game headlessly with scripted policies to check the economy is a genuinely good technique and Reuse 1. Rejected as a *module* because there is nothing to ship but an interface; it is a practice to write up, not code to extract.
- **`InstanceLogger` as a standalone** (`TerryLingers/scripts/core/InstanceLogger.cs` 107) — folded into the log-capture entry above rather than listed separately; it solves one specific sub-problem (concurrent Godot instances sharing `user://` clobber each other's log file) that sundering's `LogAggregator` also solves via `local-pid{N}-` file naming.
- **`DamageNumber` floating combat text** (`sundering/Scripts/UI/DamageNumbers/DamageNumber.cs` 142, `Astracide/Scripts/Misc/DamageNumber.cs` 111) — appears twice and diverged, but it is a `Label` plus a tween in both cases, and the interesting part (pooling, batching) already lives in the object-pool entry.
- **Storyteller / incident scheduler** — **no longer deferred.** Promoted to a full scored entry during Task 7 review (*Storyteller / event director*, rank 15, Reuse 2 / Cost 3 / Priority 7) after a deep read of `UntitledSpaceGame/Shipborn.Sim/Events/`. Kept as a pointer here because the earlier draft of this file deferred it in this section.
- **Voxel / clipmap terrain streaming** (`UntitledSim/extension/src/` — ~40 C++ files: `clipmap_renderer`, `region_manager`, `terrain_region`, `heightmap_sampler`, `cave_field`, `edit_store`, `ownership_field`, `noise_pipeline` over FastNoise2, `chunk_task_manager`, `mesh_upload_queue`) — substantial, finished, and covered by ~55 headless `.gd` smoke and diagnostic scripts. Rejected as a *module* on language scope: the design doc's language row is "C# core", a GDExtension ships as per-platform compiled binaries the module contract has no story for, and Reuse is 1. Its threading half is recorded as a third leg of the unscheduled background-sim row above.
- **COGITO-derived subsystems** (`EasyMenus`, `InventoryPD`, `QuestSystemPD`, `SceneManagement`, `DynamicFootstepSystem`, `Components/Interactions/`, `DynamicInputIcon`, `ShaderPrecompiler`/`ShaderSpace`) — present in up to four GDScript projects each, which is why they are named here rather than silently dropped: they are vendored copies of Philip Drobar's MIT COGITO template (`OlderProjects/Cogito/`), trimmed. Not the author's work, so not extractable as this library's modules. If any of them is wanted, the answer is to depend on COGITO, not to re-ship it.
- **GDScript utility grab-bags** (`GlobalVars.gd`, `Utilities.gd`/`CommonUtils`, `StringWizard.gd`, `GlobalEventBus.gd`, `GlobalDamageTypes.gd` across Lineage A and B) — the recurring "one autoload of loose helpers" pattern. Real reuse, but by definition no coherent module boundary; `GlobalDamageTypes` in particular is the same residue the damage-routing reject above already describes.
- **`Minedot` runtime texture packer** (`scripts/packer/packer.gd` + `surface.gd`, both autoloads) and **`SomeoneCameBack/scripts/foliage_batch.gd`** (MultiMesh foliage batching) — each Reuse 1, each under 200 lines, each welded to its host's world representation. Named for the record.
- **Engine-free `sim/` + headless `tests/` project layout** (`light-lag/sim/` + 8 `extends SceneTree` tests, `PredictionMarket/sim/` with caller-owned `RandomNumberGenerator` threaded through pure static functions, `SomeoneCameBack/scripts/simulation/`, and `UntitledSpaceGame`'s `Shipborn.Sim`) — the strongest *practice* signal in the survey, appearing in four independent projects. It is not code to extract; it is a project template plus the smoke harness above. Worth writing down in the modules README as the recommended layout.
