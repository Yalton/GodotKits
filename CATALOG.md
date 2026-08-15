# Extraction Catalog

Ranked candidates for extraction into portable modules.
Scoring and method: see `docs/superpowers/specs/2026-08-15-portable-systems-library-design.md`.

Status: DRAFT — C# deep pass complete, GDScript shallow pass pending.

---

## How to read this file

**Reuse** is the count of *independent* implementations, not the count of projects a
system appears in. Several systems here are one implementation deployed two or three
times (a port, a fork, a copy-paste). Where that is the case the row says so, the count
stays at 1, and the deployment count is recorded anyway — it is evidence of demand even
though it is not evidence of an independent design.

Two lineage facts govern most of the counts below and are stated once here rather than
repeated in every row:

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

**Cost** is derived from the concrete coupling list in the row, per the design doc's 1–5
scale. `Priority` is deliberately blank — Task 7 folds in GDScript reuse and scores.

## Already extracted in Wave 0 — observed reuse

Not re-proposed. Recorded because the survey found the host projects' own copies, which
is both evidence the five were the right first picks and a list of future migration work.

| Module | Consumers on the addon | Projects carrying a private fork instead |
|---|---|---|
| `DebugLogKit` | all 6 projects with autoloads | — (`sundering` also runs `Autoload/DebugLogger.cs` alongside the addon) |
| `SettingsKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate`, `sundering` (addon + fork) | `sundering/Autoload/SettingsManager.cs` (1399 ln), `Astracide/Autoload/SettingsManager/SettingsManager.cs` (1265 ln) |
| `InputRemapKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate`, `sundering` (addon + fork) | `sundering/Autoload/InputRemapManager.cs` (168 ln), `Astracide/Autoload/InputMap/InputRemapManager.cs` (677 ln) |
| `TransitionKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate` | `sundering/Autoload/TransitionManager/` (603 ln), `Astracide/Autoload/TransitionManager/` (563 ln) |
| `DevConsoleKit` | `TerryLingers`, `BrutalArena`, `3DMultiplayerTemplate`, `sundering` (vendored at `addons/dev_console`, mounted from `Prefabs/UI/PersonalUI/dev_console.tscn` rather than as an autoload, with 20 `.cs` files under `Scripts/UI/PersonalUI/DevConsoleHandlers/` — 19 `*CommandHandler.cs` plus `DevGiveCatalog.cs`) | `Astracide/Autoload/DevConsoleManager/` (386 ln + ~5.4k ln of command handlers) |

The two forks in each row are diverged, not stale copies — `SettingsManager` differs by
2652 diff-lines between `sundering` and `Astracide`. Migrating them onto the kit is real
work, and it is explicitly out of scope for Wave 0.

---

## Headless smoke-test harness framework

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Test/Support/` (C#) — `SmokeHarness.cs` 69, `BatchSmokeHost.cs` 291, `Smoke.cs` 79<br>`3DMultiplayerTemplate/Tests/NetworkSmoke.cs` + `Tests/run_multiplayer_smoke.sh` (C#, different design)<br>`containment/Harness/Program.cs` (C#, plain console harness) |
| **Reuse** | 1 — sundering's is the only *framework*; the other two are one-off scripts, counted as adjacent evidence, not as implementations |
| **Best impl** | `sundering` — a `MainLoop` that runs a whole bucket of harnesses inside ONE Godot boot (the alternative was 188 cold boots ≈ 95% of a 10-minute CI tier), with per-harness `[BATCH-RESULT] <name> rc=<code>` markers, a `SMOKE_TIMEOUT` watchdog, finalizer-queue draining between harnesses, and a vacuous-green guard that refuses to report success when zero assertions ran |
| **Coupling to cut** | **None.** `SmokeHarness.cs` and `Smoke.cs` are `using Godot;` only; `BatchSmokeHost.cs` adds `System`, `System.Collections.Generic`, `System.Linq`. Across all three: zero `X.Instance`, zero `GetNode("/root/…")`, zero `res://` content paths. The only `res://` string in the trio is its own invocation example in a doc comment |
| **Cost** | 1 |
| **Priority** | — (scored in Task 7) |

> Judgment note: the score will under-rank this because Reuse is 1. It should be extracted
> first regardless — the Modules design doc's own Verification section specifies exactly this
> (a demo root that asserts in `_Ready`, prints `SMOKE-SUMMARY: <passed>/<total>`, and quits
> non-zero on failure), so every *other* module's gate depends on it existing.

## Deterministic RNG

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Networking/DeterministicRng.cs` (C#, 55 ln)<br>`OlderProjects/UntitledSpaceGame/Shipborn.Sim/Events/SplitMix64Rng.cs` + `IRng.cs` (C#, 93 + 47 ln) |
| **Reuse** | 2 — genuinely independent: sundering's is a networking-seed helper in `Sundering.Networking`, UntitledSpaceGame's is a SplitMix64 behind an `IRng` interface in the engine-free sim assembly, with its own xUnit suite (`Shipborn.Sim.Tests/Events/IrngTests.cs`) |
| **Best impl** | `UntitledSpaceGame` — `IRng` seam plus a named algorithm (SplitMix64) with save/restore of internal state (the storyteller RNG is serialized as `StorytellerSaveState.RngState`, a `ulong` copied from `EventOrchestrator.Rng.State` on save and assigned back on load), and it is already `using`-free of Godot |
| **Coupling to cut** | UntitledSpaceGame's: none — no `using Godot`, no singletons, no paths. sundering's: none in the file; its callers assume a shared round seed delivered by `sync_round_seed` RPC, which is caller-side, not module-side |
| **Cost** | 1 |
| **Priority** | — (scored in Task 7) |

> Judgment note: ~140 lines total. Small enough that a reviewer may object it is not worth a
> repo. Counter-argument: sundering's `ARCHITECTURE.md` §10 records that loot RNG there is
> *non-deterministic despite `DeterministicRng` existing*, i.e. the bug this module prevents
> has already been paid for once.

## Synchronized network clock, tick and timers

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/NetworkClock.cs` (C#, 176 ln) + `MultiplayerTemplate.Tests/NetworkTimeMathTests.cs`<br>`BrutalArena/Scripts/Network/NetworkClock.cs` — same lineage, not a second implementation |
| **Reuse** | 1 (deployed twice) |
| **Best impl** | `3DMultiplayerTemplate` — pure `NetworkTimeMath` (offset/RTT/tick math as static functions over `long` usec) separated from the `Node`, plus named round/match timers, scheduled callbacks and deadlines on top; the math half is unit-tested off the engine |
| **Coupling to cut** | **None.** The file's only `using` is `Godot`; the only `.Instance` references are `NetworkClock.Instance` (itself). No `res://`, no autoload lookups |
| **Cost** | 1 |
| **Priority** | — (scored in Task 7) |

## Crash handler, freeze watchdog and crash reports

| | |
|---|---|
| **Appears in** | `Astracide/Autoload/GameManager/Scripts/CrashHandler.cs` (C#, 579 ln) + `CrashHandlerHeartbeat.cs` |
| **Reuse** | 1 |
| **Best impl** | `Astracide` — only implementation. `static` class, no Node needed. Hooks `AppDomain.CurrentDomain.UnhandledException`, `ProcessExit`, **and** `FirstChanceException` — the last specifically because Godot swallows exceptions thrown inside engine callbacks and merely prints them, so they never reach `UnhandledException`. Writes to `user://crash_reports/`; a `.session_active` marker detects a hard kill on the next boot; a 160-entry breadcrumb ring buffer is flushed on stall; a watchdog thread reports a freeze after 10 consecutive missed 1 s heartbeats (consecutive-count rather than elapsed-time, specifically so OS suspend/resume does not false-positive); 20-report retention cap |
| **Coupling to cut** | one call to `PhysicsDeferredQueue.Instance` (an Astracide autoload) — swap to an `[Export]`/parameter or drop. Three further path dependencies to parameterise, all `user://`: `user://crash_reports/` and `user://crash_reports/.session_active` (its own output), plus `user://logs/godot.log` and `.log.1`, which it reads to attach the engine log to a report and which assume Godot's `debug/file_logging` project setting is on. No `res://` paths, no `GetNode("/root/…")`, no other singletons |
| **Cost** | 1 |
| **Priority** | — (scored in Task 7) |

## Frame-time and performance telemetry

| | |
|---|---|
| **Appears in** | `sundering/Autoload/PerfMonitor.cs` (C#, 98 ln)<br>`Astracide/Autoload/DevConsoleManager/PerformanceLogger.cs` (C#, 576 ln)<br>`OlderProjects/UntitledSpaceGame/Scripts/Debug/PerfTelemetryCapture.cs` (C#, 127 ln) |
| **Reuse** | 3 — independent. Different shapes and different authors' habits: sundering computes avg + 1%-low fps in memory behind `perfdump`/`perfclear` console commands; Astracide streams a 1 Hz CSV plus a 5 s scene-object snapshot to `user://performance_log.csv`; UntitledSpaceGame writes a 9-column CSV to `user://perf-session-{ts}.csv` including a `frame_ms` column added specifically because `Performance.TimeProcess` had diverged from real frame time |
| **Best impl** | a merge. `sundering`'s 1%-low computation is the correct statistic and is a pure static accumulator; `UntitledSpaceGame`'s CSV schema is the better output because it is post-processable and its header comment documents which column to trust |
| **Coupling to cut** | sundering: **none** (`using Godot/System` only). UntitledSpaceGame: none beyond `user://` path construction. Astracide: `DebugLogger.Instance` ×4, `GameManager.Instance` ×1, two hardcoded `user://` paths |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Object pooling

| | |
|---|---|
| **Appears in** | `sundering/Autoload/ObjectPools.cs` (C#, 215 ln — `Pool<T>` + `ParticlePool` + `RagdollPool`)<br>`OlderProjects/UntitledSpaceGame/Shipborn.Sim/Pooling/SimObjectPool.cs` (C#, 68 ln) |
| **Reuse** | 2 — independent and solving different halves of the problem: sundering pools `Node`s in the scene tree (reparenting, `ProcessMode`, visibility); UntitledSpaceGame pools plain CLR objects (`AStarNode`, `List<TileCoord>`) to keep the pathfinder allocation-free |
| **Best impl** | `sundering` for the Node case — it carries two hard-won behaviours a fresh implementation will not have: `Acquire()` detaches from the pool owner before returning (without it Godot rejects the caller's `AddChild` with "already has a parent"), and `Release()` sets `Visible=false` (without it released sprites freeze on-screen at their last position). Both are documented inline with the playtest dates that found them |
| **Coupling to cut** | `DebugLogger.RegisterModule/Info/Warn` ×3; one hardcoded `ResourceLoader.Load<PackedScene>("res://Prefabs/Effects/PoolParticle.tscn")` → must become an `[Export] PackedScene`; `RagdollPool._Create()` is still a placeholder returning `new Node()`; `Release()` calls `HasMethod("Reset")` + `Call("Reset")` duck-typed — replace with an `IPoolable` interface defined inside the module |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Input device tracker (keyboard/mouse vs gamepad)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/InputDeviceTracker.cs` (C#, 67 ln) |
| **Reuse** | 1 |
| **Best impl** | `sundering` — only implementation. Single source of truth for "which device did the player last use", emitting `DeviceChanged` so prompt glyphs and aim-assist behaviour can subscribe rather than each polling `Input` |
| **Coupling to cut** | **None.** `using Godot;` only; no `.Instance`, no `res://`, no autoload lookups |
| **Cost** | 1 |
| **Priority** | — (scored in Task 7) |

> Judgment note: a natural companion to the already-extracted `InputRemapKit` rather than a
> standalone repo. Worth proposing as an addition to that module instead of a 25th repo.

## Screenshot capture

| | |
|---|---|
| **Appears in** | `sundering/Autoload/ScreenshotManager/` (C#, 97 ln + `screenshot_manager.tscn`) |
| **Reuse** | 1 |
| **Best impl** | `sundering` — only implementation. `CanvasLayer` autoload; F12 anywhere writes a PNG to `user://screenshots/` and shows a ~2 s toast, with the capture taken *before* the toast is shown so the toast is never in the shot, and a monotonic generation token so a second screenshot restarts the hide countdown instead of the first timer hiding the second toast early |
| **Coupling to cut** | `DebugLogger.RegisterModule/Info` ×2; requires an InputMap action named `screenshot`; the toast `Label` arrives as a typed `[Export]` wired through `node_paths` in the shipped `.tscn` (so this is one of the modules that legitimately ships a `.tscn` per the module contract) |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Server-authoritative RPC guards and rate limiting

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/RpcSecurity.cs` (C#, 101 ln, + `RpcRateLimiter`) and `MultiplayerTemplate.Tests/RpcSecurityTests.cs`<br>`sundering/Autoload/AuthorityGate.cs` (C#, 62 ln; 105 `AuthorityGate.` references across 29 files) + `Scripts/Multiplayer/Chat/ChatRateLimiter.cs` (31 ln)<br>`TerryLingers/scripts/core/NetworkedManagerBase.cs` (48 ln) + `HostRpcAttribute.cs` / `AnyPeerRpcAttribute.cs` (11 ln each) |
| **Reuse** | 3 — independent, and each picked a different mechanism for the same discipline: 3DMPT uses composable static predicates (`RequireServer`, `RequireKnownSender`, `RequireState`, per-peer rate limit, cooldown); sundering centralises the hand-rolled sender/authority checks into one helper; TerryLingers encodes it as a base class (`BroadcastFromHost` / `RequestFromAnyPeer`) plus two marker attributes |
| **Best impl** | `3DMultiplayerTemplate` — the static-predicate form composes at any call site without forcing a base class on the caller, and it is the only one with unit tests (`RpcSecurityTests`, `ChatPolicyTests`) |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×1 (a `RequireState` overload takes the session state — parameterise it), `DebugLogger.Instance` ×1. sundering's `AuthorityGate`: `using Godot` only. TerryLingers's base class: none (the attributes are zero-runtime markers, and its README caveat — a method carrying only the alias attribute is **not** wired by Godot — must survive into the module's porting-caveats section) |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Connection quality monitor

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/ConnectionQualityMonitor.cs` (C#, 212 ln) + `ConnectionQualityPolicyTests.cs`<br>`BrutalArena/Scripts/Network/ConnectionQualityMonitor.cs` — same lineage<br>`sundering/Autoload/NetDebug.cs` (83 ln) is a thinner, differently-shaped net-debug readout |
| **Reuse** | 1 (deployed twice); sundering's `NetDebug` is adjacent, not equivalent |
| **Best impl** | `3DMultiplayerTemplate` — rolling ping/jitter/packet-loss derived from the clock's probe traffic (no extra RPC), a pure `ConnectionQualityPolicy` classifier into `Excellent/Good/Degraded/Timeout` that is unit-tested, and a `ConnectionQuality` record with a display string |
| **Coupling to cut** | `NetworkClock.Instance.ProbeSent` / `.SampleReceived` ×3 — a hard dependency on the network-clock module, so these two extract together or the monitor takes an `IProbeSource`; `SessionManager.Instance.MatchEnded += Reset` ×1 — swap to a public `Reset()` the host calls |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Build identity, protocol handshake and build overlay

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Multiplayer/BuildInfo.cs` (C#, 121 ln) + `Autoload/BuildOverlay/` (63 ln)<br>`3DMultiplayerTemplate/Scripts/Network/NetworkBuildInfo.cs` (C#, 14 ln)<br>`BrutalArena/Scripts/Network/NetworkBuildInfo.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent |
| **Best impl** | `sundering` — `BuildId` is `<project-version>+<full-git-hash>` with the hash embedded at compile time by an `EmbedGitBuildId` MSBuild target in the `.csproj`, so two builds from different commits cannot silently claim compatibility. The motivating bug is recorded in the file: Godot 4 dispatches RPCs by the class's `[Rpc]` method table, so build drift silently misroutes or drops that class's RPCs — the 2026-07-15 "grenades never detonate" playtest ghost. 3DMPT's is a hand-incremented `ProtocolVersion` int, which relies on remembering to bump it |
| **Coupling to cut** | `BuildInfo`: **none** (reads `ProjectSettings` `application/config/version` + a generated `GitBuildStamp.Hash`); the extraction must carry the MSBuild target and the generated-file pattern, which is the only non-trivial part. `BuildOverlay`: `using Sundering.Autoload` + `using Sundering.Multiplayer`, an F3 toggle, and a `CanvasLayer` autoload |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Cursor / input-mode ownership stack

| | |
|---|---|
| **Appears in** | `TerryLingers/scripts/managers/InputModeManager.cs` (C#, 182 ln)<br>`3DMultiplayerTemplate/Scripts/UI/LocalInputContext.cs` (C#, 50 ln)<br>`BrutalArena/Scripts/UI/LocalInputContext.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent. TerryLingers models it as a push/pop *stack* of `InputMode`s where the top wins; 3DMPT models it as a *set* of named blockers plus automatic detection of focused text entry and an open dev console. Both exist to stop overlays fighting over `Input.MouseMode` |
| **Best impl** | `TerryLingers` — the stack ordering is the property that actually matters when the ESC menu opens over a card panel over the game; its class doc names every overlay obliged to push on `_Ready` and pop on exit, which is the discipline the module has to teach |
| **Coupling to cut** | TerryLingers: `DebugLogger.Instance` ×2 — nothing else. 3DMPT: `SessionManager.Instance` ×1, `DevConsoleManager.Instance` ×1 (its `IsConsoleOpen()` probe — becomes a registered blocker instead of a direct call, which also removes the `DevConsoleKit` dependency) |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Text chat

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Communication/TextChatManager.cs` (C#, 169 ln, incl. a pure `ChatPolicy`) + `ChatPolicyTests.cs`<br>`sundering/Autoload/GameManager/ChatManager.cs` (C#, 207 ln) + `Scripts/Multiplayer/Chat/ChatMuteList.cs` (32) + `ChatRateLimiter.cs` (31) + `Scripts/UI/Chat/`<br>`BrutalArena/Scripts/Communication/TextChatManager.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent |
| **Best impl** | `3DMultiplayerTemplate` — the sanitize/length policy is a pure static class with tests (`MaxLength` 256, newline collapse, trim, truncate), separated from the `Node` that does the RPC relay. sundering's has the better *mute* model (a separate `ChatMuteList` + `ChatRateLimiter`) but bakes policy into the manager |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×5 (state gate + peer roster), `LocalInputContext.Instance` ×2 (suppress gameplay input while typing), `PlayerIdentityService.Instance` ×1 (display name) — all three become injected interfaces or `[Export]`s. sundering: `SettingsManager.Instance` ×2, `GameManager.Instance` ×2 |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Voice chat (positional push-to-talk, VAD, per-peer mute)

| | |
|---|---|
| **Appears in** | `TerryLingers/scripts/managers/VoipManager.cs` (C#, 1485 ln) + `scripts/vad/` (`VADProcessor.cs` 474, `SileroSession.cs` 125, `ResponseWindow.cs` 21) + `scripts/data/VadConfigLoader.cs` (58)<br>`3DMultiplayerTemplate/Scripts/Communication/PositionalVoiceChat.cs` (C#, 145 ln)<br>`BrutalArena/Scripts/Communication/PositionalVoiceChat.cs` (182) + `VoiceResampler.cs` (57) — same lineage as 3DMPT, extended |
| **Reuse** | 2 — genuinely independent. 3DMPT's is a dependency-free positional PTT: capture at the engine mix rate, resample to 16 kHz mono PCM, relay through the server, play from the speaker's world position, mic hot only during a match. TerryLingers's is host-authoritative with a per-peer mute matrix replicated from the host, per-peer `MicMode`, per-peer playback buses (`VoipPlayback_{peerId}`), Silero-based voice-activity detection, and a documented STT seam |
| **Best impl** | split by need. `3DMultiplayerTemplate` is the right *module* — 145 lines, no ML dependency, and the resampler is separable. TerryLingers's VAD half is a second, larger module and should not be merged into it |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×11 (match-active gate, peer roster, relay), `LocalInputContext.Instance` ×3, `PlayerIdentityService.Instance` ×2. TerryLingers: `NetworkManager.Instance` ×8, `GameStateManager.Instance` ×7, `VadConfigLoader.Instance` ×2, `RatingsManager.Instance`, `HeatManager.Instance`, `ToastUI.Instance`, `DebugLogger.Instance` ×2, and one `res://scripts/voip/VoipSession.gd` load — TerryLingers's is Cost 4 on its own |
| **Cost** | 3 (extracting 3DMPT's; 4 if TerryLingers's VAD half is in scope) |
| **Priority** | — (scored in Task 7) |

## Host-validated world interaction (interactables, reach, line of sight)

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Interaction/` (C#) — `InteractionManager.cs` 64, `NetworkInteractable.cs` 39<br>`TerryLingers/scripts/managers/InteractionManager.cs` (C#, 82 ln) + `scripts/interaction/`<br>`BrutalArena/Scripts/Interaction/` — same lineage as 3DMPT, plus `PromotedChunk.cs` |
| **Reuse** | 2 — independent, and converged on the same shape without sharing code: local peer requests → any-peer RPC lands on host → host validates sender identity and reach → host broadcasts a confirmation to every peer. TerryLingers names its gate `InteractionHostGate`; 3DMPT inlines a `Reach = 4.5f` const and an `RpcRateLimiter` |
| **Best impl** | `3DMultiplayerTemplate` — `NetworkInteractable` is a proper base with a `ValidateOnHost` override, and the rate limiter is already wired in |
| **Coupling to cut** | 3DMPT: `SessionManager.Instance` ×1 (the `Playing`-state gate), and `FindPlayer(peerId)` walks the tree looking for `NetworkPlayer` — that is the real coupling and needs an `IInteractor`/peer-resolver delegate. TerryLingers: `DebugLogger.Instance` ×1 only, but its reach gate reads the actor's camera transform |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Networked physics props (grab, throw, at-rest sleep, snapshot interpolation)

| | |
|---|---|
| **Appears in** | `TerryLingers/scripts/managers/PhysicsPropManager.cs` (C#, 590 ln) + `scripts/props/PhysicsProp.cs` (409 ln) + `scripts/data/PropRegistry.cs` (49 ln)<br>`3DMultiplayerTemplate/Scripts/Interaction/NetworkPhysicsObject.cs` (C#, 94 ln)<br>`BrutalArena/Scripts/Interaction/NetworkPhysicsObject.cs` — same lineage as 3DMPT |
| **Reuse** | 2 — independent |
| **Best impl** | `TerryLingers` — it carries the parts a from-scratch version gets wrong: a spawn cap policy, an at-rest disable mechanism validated by a dedicated physics-load spike before it was written, authority reset on release, and a "misfire" path for props that end up somewhere illegal. 3DMPT's is the cleaner 20 Hz host-simulated snapshot interpolation but has no lifecycle policy |
| **Coupling to cut** | TerryLingers: `PropRegistry.Instance` ×4 + ×2 (prop id → `PackedScene`; becomes an injected registry or an `[Export]` array), `NetworkManager.Instance` ×1, `RatingsManager.Instance` ×1 (a game-scoring hook — delete or turn into a signal), `NPCManager.Instance` ×1, `GameStateManager.Instance` ×1, `DebugLogger.Instance` ×2, and it inherits `NetworkedManagerBase`. 3DMPT: `using MultiplayerTemplate.Game` only |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Steam SDK wrapper (init, lobbies, identity, avatars, rich presence)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/SteamManager.cs` (C#, 345 ln) + `SteamRichPresence.cs` (174) + `AvatarService.cs` (63) + `Scripts/Multiplayer/networks/SteamNetwork.cs` (749)<br>`Astracide/Autoload/SteamManager/SteamManager.cs` (C#, 515 ln)<br>`3DMultiplayerTemplate/Scripts/Network/SteamTransport.cs` (C#, 282 ln) + `Scripts/Network/PlayerIdentityService.cs` (84)<br>`BrutalArena/Scripts/Network/SteamTransport.cs` — same lineage as 3DMPT |
| **Reuse** | 3 — independent. All three sit on the same GodotSteam GDExtension and all three therefore call it through `Engine.GetSingleton("Steam").Call(...)` (no C# bindings exist), but the wrappers around it were written separately and expose different surfaces: sundering's is lobby/transport-first, Astracide's is stats/achievement-first, 3DMPT's is transport + identity/avatar/mute-persistence |
| **Best impl** | `3DMultiplayerTemplate` — smallest surface, cleanest split (transport in `SteamTransport`, identity/avatar/mute in `PlayerIdentityService`), and it degrades correctly when Steam is absent or signed out rather than assuming init succeeded. sundering's `SteamNetwork` is the most battle-tested but is 749 lines welded to its own transport base |
| **Coupling to cut** | 3DMPT, across both cited files: `DebugLogger.Instance` ×8 (×6 in `SteamTransport.cs`, ×2 in `PlayerIdentityService.cs`), `SessionManager.Instance` ×2 (one each), two `user://` state files — `user://steam_lobby.state` (`SteamTransport.cs:12`) and `user://social_profile.cfg` (`PlayerIdentityService.cs:13`, persisted mute/block) — and `public const int AppId = 480` (`SteamTransport.cs:18`, the Spacewar dev id, also pushed into `SteamAppId`/`SteamGameId` env vars at `:59-60`) which must become an `[Export]`. sundering: `SteamManager.Instance` ×7 + `GameManager.Instance` ×2 + `NetworkManager.Instance` ×1 inside `SteamNetwork`; `AvatarService` is one `SteamManager.Instance`. Astracide: essentially free-standing (`Instance` singleton, `[Export] AppId`, `steam_appid.txt` fallback) |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

> Porting caveat to record in the module README: the whole family depends on a **pinned**
> GodotSteam GDExtension binary (sundering pins 4.13; BrutalArena/3DMPT bundle 4.20 /
> Steamworks SDK 1.64 for four platforms). A module cannot ship those binaries, so it must
> ship the dynamic-dispatch wrapper and a version note, not the dependency.

## Achievements and Steam stats sync

| | |
|---|---|
| **Appears in** | `sundering/Autoload/GameManager/AchievementTracker.cs` (C#, 112 ln) + `SteamStatsManager.cs` (712) + `Scripts/Gameplay/Achievements/` (`AchievementEvaluator.cs` 47, `AchievementHooks.cs` 213) + `Scripts/Resources/Achievements/AchievementResource.cs` (40)<br>`Astracide/Autoload/AchievementManager/AchievementManager.cs` (C#, 653 ln) |
| **Reuse** | 2 — independent |
| **Best impl** | `sundering` — the split is the valuable idea: `SteamStatsManager` is a pure Steam-sync layer with *no game knowledge*, `AchievementTracker` is a single `CreditStat` router, and achievements themselves are `.tres` resources evaluated by a pure `AchievementEvaluator`. It also solves the multiplayer problem the other does not: server-observed events are routed (`Local` / `RemoteRpc` / `Ignore`) so a client who fires the killing shot is credited instead of only the host |
| **Coupling to cut** | sundering: `SteamStatsManager.Instance`, `SteamManager.Instance`, `NetworkHelpers.Instance`, `GameManager.Instance` (one each in `AchievementTracker`); `AchievementHooks` is by design a list of call sites in game code and stays behind in the host. Astracide: `DebugLogger.Instance` ×26, `SteamManager.Instance` ×9, `SFXSpawner.Instance` ×1 |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Log capture, retention, upload and bug reporting

| | |
|---|---|
| **Appears in** | `sundering/Autoload/Logging/` (C#) — `LogAggregator.cs` 636, `LogUploader.cs` 267, `LogUploadPlanner.cs` 96, `LogRetentionPlanner.cs` 49, + `Scripts/Test/LogUploadPlannerSmoke.cs`<br>`Astracide/Autoload/GameManager/Scripts/BugReportService.cs` (C#, 105 ln) + `Scripts/UI/Compendium/BugReportUI.cs` (119)<br>`TerryLingers/scripts/core/InstanceLogger.cs` (C#, 107 ln) |
| **Reuse** | 3 — independent, and each covers a different slice that the others do not: sundering does multi-peer log merging over RPC plus a next-boot sweep that uploads the *previous* run's files (crash coverage) plus a retention sweep; Astracide does a one-shot user-initiated bug report POST with an in-game UI; TerryLingers solves only the multi-instance clobber problem (concurrent Godot instances from one project share `user://` and overwrite each other's log) by giving each instance its own file keyed by multiplayer id |
| **Best impl** | `sundering` — the decision logic is factored into two *pure* classes (`LogUploadPlanner`, `LogRetentionPlanner`) with no Godot or network I/O and a smoke harness covering both, which is exactly the seam a module needs. It also documents the two traps: never call `DebugLogger.*` from inside the aggregator (infinite recursion through the intercept), and register the uploader immediately after the aggregator so teardown order works |
| **Coupling to cut** | `LogAggregator`: `DebugLogger.Instance` ×2, `GameManager.Instance` ×1. `LogUploader`: `SettingsManager.Instance` ×3, `LogAggregator.Instance` ×3, `SteamManager.Instance` ×1, plus activation gated on `OS.HasFeature("playtest")` / a `user://playtest.cfg` marker. The two planner classes have **zero** couplings. Astracide's endpoint URL **and bearer token are compiled into the source** (`BugReportService.cs`) — that secret must not travel with an extracted module; it becomes required config with no default |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Atomic, versioned save/load

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Persistence/` (C#) — `SaveEnvelope.cs` 84, `SaveEnvelopeValidator.cs` 84, `SaveSchemaVersion.cs` 49, `SaveMigrator.cs` 59, `SaveJsonContext.cs` 138 — plus `Scripts/Persistence/SaveWriter.cs` (91) and `SaveService.cs` (497)<br>`Astracide/Autoload/RunPersistence/` (C#) — `RunPersistence.cs` 264, `RunSaveData.cs` 1039 — plus `Scripts/Misc/DemoPersistence.cs` (164) and `Autoload/StatTracker/StatTracker.cs` (1161; the encrypted, Steam-Cloud-synced lifetime-stat store — `SyncFromCloud` at `:466`, `FileAccess.OpenEncrypted` at `:709`)<br>`sundering/Autoload/GameManager/GameManager.cs` (C#) — `load_or_create_profile` / `save_profile` around `:249-295`, persisting a `PlayerProfile` `Resource` with a `SchemaVersion` + `MigrateInPlace` migration hook, written by `Autoload/GameManager/CareerTracker.cs` (413) |
| **Reuse** | 3 — survives, but on a corrected third leg. An earlier draft cited `sundering/Autoload/GameManager/StatTracker.cs` here; that was a **mis-identification** — sundering's `StatTracker` is an in-memory per-round counter `Node` (child of `GameManager.tscn`, `Godot.Collections.Dictionary` tallies) with zero `user://`, zero `Cloud` and zero `encrypt` in the file. sundering's real persistence is the `PlayerProfile` path above, and it is independent of the other two: a Godot `Resource` saved through `ResourceLoader`/`ResourceSaver` with an integer schema version and an explicit in-place migration policy, versus UntitledSpaceGame's JSON envelope and Astracide's encrypted binary blob |
| **Best impl** | `UntitledSpaceGame` — and specifically its *envelope* layer, not its payload. `SaveWriter.WriteAtomic` is the crash-safe tmp → `Flush(flushToDisk:true)` → `File.Move(overwrite:true)` pattern with a documented 64 KB buffer size chosen to dodge dotnet/runtime #100229, a 16 MB payload cap symmetric with the read cap, and directory auto-creation because `user://saves/` is not created by Godot on first run. `SaveEnvelopeValidator` hard-rejects a schema-version mismatch or corrupt JSON as one typed exception |
| **Coupling to cut** | `SaveWriter`: **none** — pure `System.IO`, no `using Godot`, explicitly documented as safe to call from a worker thread. `SaveEnvelopeValidator` / `SaveSchemaVersion`: none, but they are generic over a concrete `SaveEnvelope` whose ~10 fields are all Shipborn game state — the module's version is `SaveEnvelope<TPayload>` or an interface. `SaveService` is the coupled half: it holds a `SemaphoreSlim(1,1)`, drives an autosave `Timer`, resolves `user://` via `ProjectSettings.GlobalizePath` on the main thread, and touches `Shipborn.Sim.Bridge/Events/Fleet/Threading`. Astracide's `DemoPersistence.GetSavePath` additionally encodes a demo-vs-full save-path split. sundering's leg is `Resource`-based, so it inherits Godot's `ResourceLoader` and cannot share a serializer with the other two — the module ships the *envelope + atomic write + migration* seam, not a serializer |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

> Secret in host source — do not carry into a module: `Astracide/Autoload/StatTracker/StatTracker.cs:14`
> holds a hard-coded 32-character encryption key used at `:709` (`FileAccess.OpenEncrypted`).
> Any extraction of the encrypted-store pattern must take the key as required configuration
> with no compiled-in default. Value not reproduced here. Host left untouched.

## Content registry (id → authored `.tres`, editor-populated)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/Registries/` (C#) — `RegistryIndex.cs` 96 is the only file at that level; the registries live one directory down as `Registries/<Name>Registry/<Name>Registry.cs`, and there are **16**: `ActiveAbility`, `BotSkill`, `Effect`, `Enemy`, `Fracture`, `Frame`, `Grenade`, `Kit`, `Material`, `Module`, `Perk`, `Player`, `Projectile`, `Prop`, `Vegetation`, `Vfx`. Fifteen are content registries; `PlayerRegistry` is the peer table. ~11 compose the shared index. (`sundering/docs/architecture/ARCHITECTURE.md` still says "13 content registries" — it predates `ActiveAbilityRegistry` and `BotSkillRegistry`)<br>`TerryLingers/scripts/data/PropRegistry.cs` (49) + `scenes/data/NpcRegistry.tscn` + `scripts/data/DeckDataLoader.cs` (145, JSON-manifest variant) |
| **Reuse** | 2 — independent. sundering's is `[Export] Array<T>` on a `.tscn` indexed by id; TerryLingers's `DeckDataLoader` is the same idea over `res://data/{category}/_manifest.json` + JSON files |
| **Best impl** | `sundering` — `RegistryIndex<T>` is composed rather than inherited (deliberately: Godot's source generator does not reliably support generic `Node` bases, and a serialization break would silently empty a registry), and it exposes the two-lookup discipline that matters: `Get(id)` logs and returns null for ids that may legitimately be absent (UI, network), `Require(id)` throws for ids that must exist |
| **Coupling to cut** | `RegistryIndex.cs` itself: **none** — `using System` / `System.Collections.Generic` only, no Godot import. The cost is not in the index; it is that the module must ship the *pattern* (an abstract `IdRegistry<T>` autoload plus the `.tscn` `[Export]`-array wiring convention and the `node_paths` caveat) rather than one class, because every concrete registry is game content |
| **Cost** | 2 |
| **Priority** | — (scored in Task 7) |

## Status-effect / buff framework (stackable, over-time, stat folding)

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Components/Effects/` (C#) — `EffectController.cs` 417, `EffectCore.cs` 316, plus `FattenCore`/`FrailtyCore`/`HexCore`/`ResistCore` (65/32/31/48) and `Scripts/Interfaces/IEffectHost.cs`<br>`Astracide/Scripts/Components/StatusManager/` (C#) — `StatusManager.cs` 76 (abstract), `EntityStatusManager.cs` 302, `PlayerStatusManager.cs` 248 — plus `Subsystems/PlayerUI/Scripts/Buff*.cs` (`BuffCatalog` 44, `BuffIconBar` 263, `BuffIcon` 167) |
| **Reuse** | 2 — independent |
| **Best impl** | `sundering` — stats are *folded* on demand over live effects (`EffectCore.FoldStat(StatId, base)`) instead of maintained as a mutated multiplier array; the fold math is a pure static class; and the same controller hosts effects on any `IEffectHost`, so players and enemies share one implementation. Astracide's is a string-keyed `Dictionary<string, StatusInstance>` with DoT timers, which is simpler but reintroduces the string-key failure mode |
| **Coupling to cut** | sundering: `Audio.Instance` ×4 (effect-apply SFX — becomes a signal), `EffectRegistry.Instance` ×1 (id → `EffectDef` `.tres` — becomes an injected registry, and pairs with the content-registry entry above). `IEffectHost` is a 1-file interface that ships with the module. Astracide: `DebugLogger.Instance` ×22, `GameManager.Instance` ×3, `PhysicsDeferredQueue.Instance` ×1, two `res://assets/Graphics/ScriptIcons/…` `[Icon]` paths |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Pooled audio engine (rate-limited SFX, 2D/3D pools, bus management)

| | |
|---|---|
| **Appears in** | `Astracide/Autoload/Audio.cs` (C#, 818 ln)<br>`sundering/Autoload/Audio.cs` (C#, 1003 ln)<br>`TerryLingers/scripts/managers/Audio.cs` (C#, 72 ln) + `SfxManager.cs` (61) + `AudioManager.cs` (14) |
| **Reuse** | 2 — `Astracide` (deployed twice: `TerryLingers/scripts/managers/Audio.cs:6` says "trimmed port of Astracide's Audio… dropped: slow-mo global pitch, crossfades, bus-graph watchdog") and `sundering`, which is **independent**. sundering's header (`Autoload/Audio.cs:5`) says "Ported from Autoload/Audio.gd" — its own GDScript, not Astracide's C# — and it carries none of Astracide's identifying features: no `MAX_SAME_SOUND_INSTANCES`, no `RATE_LIMIT_WINDOW`, no QuickAudio/Bryce Dixon/MIT attribution, and `Audio.cs:589-590` records per-sender rate limiting as an unimplemented FOLLOW-UP |
| **Best impl** | `Astracide` for breadth (per-stream and per-id rate limiting, a 32-deep `AudioStreamPlayer3D` pool, global pitch scale for slow-mo, and a watchdog that periodically scans `AudioServer` for a muted master or a left-solo'd bus — the "all audio drops out until you pause" bug). `sundering`'s is the better *tuned* one: it documents why Godot's default `MaxDistance` 2000 silences sounds visible on screen at the game's camera zoom, and exposes the falloff as `[Export]`s |
| **Coupling to cut** | sundering: `DebugLogger` module registration; two `[Rpc]` methods (`sync_sound_2d`, `sync_sound`) that make the module multiplayer-aware — the module should emit locally and let the host wrap the RPC; and those RPCs currently take a raw `res://` sound path on the wire (flagged in-source as a follow-up to hydrate by id instead), which a module must not do. TerryLingers: `DebugLogger.Instance`, and it depends on an `AudioBuses.Sfx` bus it creates at startup. Astracide: `DebugLogger` + `PhysicsDeferredQueue`. If Astracide's is chosen, the third-party licence (MIT, Bryce Dixon, `Godot_QuickAudio`) must be carried into the module |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

> Judgment note: audio is present in 3 of 7 projects as 2 independent implementations —
> the strongest combined demand signal in the survey. Reuse 2 is the defensible count.

## Music director (playlist state machine, network-synced)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/MusicStateController.cs` (C#, 268 ln)<br>`Astracide/Autoload/GameManager/Scripts/WaveManagement/MusicManager.cs` (C#, 572 ln) |
| **Reuse** | 2 — independent, and complementary rather than duplicated: sundering's separates an unsynced menu/lobby playlist (each peer shuffles its own) from a server-authoritative in-match playlist that advances on its own and is never re-triggered by a round boundary; Astracide's reacts to wave state |
| **Best impl** | `sundering` — the menu/lobby-vs-match split and the explicit "not re-triggered at round boundaries" rule are the two things that make game music stop stuttering, and both are `[Export]`-configurable (`MenuLobbyPlaylist`, `InGameMusic`, `MusicFadeInSeconds`) |
| **Coupling to cut** | sundering: `Audio.Instance` ×3 (so it either depends on the audio module or takes an `IAudioSink`), `GameManager.Instance` ×1 (match-start signal — becomes a public `StartMatchMusic()`). Astracide: `DebugLogger.Instance` ×24, `GameManager.Instance` ×2, one `res://assets/Graphics/ScriptIcons/…` `[Icon]` path |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Shader / asset warm-up (boot-time precompilation)

| | |
|---|---|
| **Appears in** | `Astracide/Scripts/UI/ShaderWarmup.cs` (C#, 789 ln, 3D)<br>`sundering/Scripts/UI/MainMenu/ShaderWarmup.cs` (C#, 368 ln, 2D) |
| **Reuse** | 1, deployed twice — sundering's header states it is a "2D port of Astracide's ShaderWarmup (3D); much simpler — no environment mirroring, no per-mesh shader variants" |
| **Best impl** | `Astracide` for coverage (batched instantiation, weapon scenes warmed with Z-clip, champion-modifier variants, an `[Export] Array<PackedScene>` escape hatch for extras); `sundering` for a clean shape (boot scene → warm in an offscreen `SubViewport` for a couple of frames → `warmup_complete(warmedCount)` signal → main menu), with a static `_pinned` list keeping the warmed resources alive for the process lifetime |
| **Coupling to cut** | sundering enumerates content from nine registry autoloads (`ProjectileRegistry` ×3, `VfxRegistry` ×2, `PropRegistry` ×2, `PerkRegistry` ×2, `MaterialRegistry` ×2, `FrameRegistry` ×2, `FractureRegistry` ×2, `EnemyRegistry` ×2, `EffectRegistry` ×2) plus `TransitionManager.Instance` ×1 — every one of those becomes "the host hands me an `IEnumerable<PackedScene>`". Astracide adds `DebugLogger.Instance` ×14, `GameManager.Instance` ×9, `TransitionManager.Instance` ×4, and uses `System.Reflection` (`BindingFlags.Instance`) |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## HPA* hierarchical pathfinding

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Pathfinding/` (C#) — `HpaPathfinder.cs` 641, `HpaGraph.cs` 293, `AStarNode.cs` 48, `HpaEdge.cs` 34 — with `Shipborn.Sim.Bench/Benchmarks/HpaPathBenchmarks` |
| **Reuse** | 1 |
| **Best impl** | `UntitledSpaceGame` — only implementation, and an unusually finished one: abstract A* over a room-cluster graph, refined per-segment with tile-level A*, lazy dirty-flag invalidation driven by `TileGrid.OnTileChanged`, allocation-free hot path via `SimObjectPool<AStarNode>`, a stated sub-1 ms typical / sub-3 ms invalidation budget, and a BenchmarkDotNet suite that measures it |
| **Coupling to cut** | no Godot import and no singletons, but three intra-assembly dependencies: `Shipborn.Sim.Pooling.SimObjectPool` (ships with the module or is replaced), and `Shipborn.Sim.Tiles.TileGrid` / `TileCoord` — the grid needs to become an `ITileGrid` interface (walkability query + a change event) defined inside the module |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Mod loader (pck discovery, manifest validation, registry injection)

| | |
|---|---|
| **Appears in** | `sundering/Autoload/ModLoader/ModLoader.cs` (C#, 200 ln) + `Autoload/ModRegistrar/ModRegistrar.cs` (132) + `mod-sdk/` + `docs/architecture/MODDING.md` + `Scripts/Test/Fixtures/Mods/` |
| **Reuse** | 1 |
| **Best impl** | `sundering` — only implementation. Static and path-parameterised so a headless harness can drive it against a temp directory; multi-root scan in priority order (a local `user://mods` copy overrides a Workshop subscription, and the override is logged rather than silent); manifest + `content.pck` hashing feeding a multiplayer handshake summary; mods are opt-in, so a fresh install starts with everything disabled; a failed load marks that mod failed and continues, which cannot desync because identical files fail identically on every peer |
| **Coupling to cut** | the discovery half (`ModLoader`) is path-parameterised and essentially free-standing. `ModRegistrar` is the coupled half: it must run as the *last* autoload and calls `RegisterExternal` on each concrete registry, so it depends on the content-registry module's interface. It also contains the project's single audited `ResourceLoader.Load(path)` exception, which the module must document rather than hide |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

## Transport abstraction (ENet + Steam behind one handler) and LAN discovery

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/` (C#) — `EnetTransport.cs` 128 (direct IP + UDP-broadcast LAN discovery on port 8911), `SteamTransport.cs` 282<br>`sundering/Scripts/Multiplayer/networks/` (C#) — `NetworkHandlerBase.cs` 153, `ENetNetwork.cs` 240, `SteamNetwork.cs` 749 — swapped by `Autoload/NetworkManager.cs` (683) via a `MultiplayerNetworkType` enum<br>`BrutalArena/Scripts/Network/` — same lineage as 3DMPT<br>`TerryLingers/scripts/managers/NetworkManager.cs` (651) — **ENet only**; `:98-99` documents a two-method seam ("Phase 4 Steam swap changes ONLY these two methods") but no second transport exists |
| **Reuse** | 2 — `3DMultiplayerTemplate` and `sundering`, independent. TerryLingers is **not** counted: it has a designed seam, not an implementation |
| **Best impl** | `3DMultiplayerTemplate` — the two transports are peers behind one surface with no scene indirection, and `EnetTransport` carries the LAN discovery (bind a `PacketPeerUdp` listener on 8911, broadcast to `255.255.255.255`) that neither other project has. sundering's `SteamNetwork` is far more battle-tested but is 749 lines and instantiates each transport from a `PackedScene` |
| **Coupling to cut** | 3DMPT `EnetTransport`: `DebugLogger.Instance` ×4, `SessionManager.Instance` ×1. 3DMPT `SteamTransport`: `DebugLogger.Instance` ×6, `SessionManager.Instance` ×1, `user://steam_lobby.state` (`:12`), `public const int AppId = 480` (`:18`, also written to the `SteamAppId`/`SteamGameId` env vars at `:59-60`) — must become an `[Export]`. sundering `NetworkManager`: `TransitionManager.Instance`, `SteamManager.Instance`, `NetworkHelpers.Instance`, `GameManager.Instance` ×1 each, plus three hardcoded `res://` paths (`Prefabs/UI/main_menu.tscn`, `Prefabs/Networks/steam_network.tscn`, `Prefabs/Networks/enet_network.tscn`) — the last two because transports are `PackedScene`s, so the module must switch to plain types. sundering `NetworkHandlerBase`: `GameManager.Instance` ×2, `SteamManager.Instance` ×1. `ENetNetwork`: `GameManager.Instance` ×1. `SteamNetwork`: `SteamManager.Instance` ×7, `GameManager.Instance` ×2, `NetworkManager.Instance` ×1 |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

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
| **Priority** | — (scored in Task 7) |

## Synchronised match-scene load (peer readiness, late join)

| | |
|---|---|
| **Appears in** | `3DMultiplayerTemplate/Scripts/Network/MatchSceneCoordinator.cs` (C#, 168 ln) + `MatchSceneMount.cs` (12)<br>`BrutalArena/Scripts/Network/MatchSceneCoordinator.cs` — same lineage |
| **Reuse** | 1 (deployed twice) |
| **Best impl** | `3DMultiplayerTemplate` — only implementation, and it solves the specific problem that "everyone calls `ChangeSceneToFile`" does not: a threaded load per peer, a `_waitingFor` set that gates match start on every peer reporting ready, a `_loadGeneration` counter so a superseded load cannot land late, and a late-join path that mounts the already-active scene. `MatchSceneMount` is a 12-line component that registers the container node, replacing the usual owner-name convention |
| **Coupling to cut** | `SessionManager.Instance` ×12 — by far the heaviest coupling of the three transport-family rows, and the reason this cannot ship before the session row settles; it reads session state and peer roster and pushes state transitions back. `DebugLogger.Instance` ×4. One hardcoded `public const string DefaultMatchScene = "res://scenes/gameplay/example_arena.tscn"` — must become a required parameter |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |

> Judgment note: extract **after** the session row, or together with it. On its own the ×12
> `SessionManager.Instance` count would make this Cost 4; it is Cost 3 only on the assumption
> that the session module exists to depend on.

## Adaptive wave / encounter director

| | |
|---|---|
| **Appears in** | `Astracide/Autoload/GameManager/Scripts/WaveManagement/` (C#) — `SpawnManager.cs` 1961, `ChampionManager.cs` 209 — and `WaveManagement/WaveAI/` — `WaveManager.cs` 2148, `WaveCompositionBuilder.cs` 973, `WavePerformanceTracker.cs` 359, `WavePointsCalculator.cs` 356, `SquadDiversityTracker.cs` 53<br>`sundering/Scripts/Gameplay/Enemies/EnemyWaveDirector.cs` (181) + `EnemyWaveCore.cs` (61) + `Scripts/Resources/Enemies/EnemyWaveConfig.cs` (34) + `Scripts/Test/EnemyWaveHarness.cs` |
| **Reuse** | 2 — independent |
| **Best impl** | split. `sundering`'s shape is right — a pure `EnemyWaveCore` driven by a `wave_config.tres`, with a headless harness — but it is a thin population trickle. `Astracide`'s is the real director: a points budget per wave, composition built from squad templates with a diversity tracker, and a performance tracker that adapts the budget to how the player is actually doing |
| **Coupling to cut** | `WaveManager` is the blocker: `GameManager.Instance` ×62 and `DebugLogger.Instance` ×89, plus `AchievementManager.Instance` ×3 and `StatTracker.Instance` ×1. The genuinely portable slice is the three helpers, which are nearly clean — `WavePointsCalculator` has only `DebugLogger.Instance` ×11 and no other coupling; `WaveCompositionBuilder` adds `GameManager.Instance` ×2; `WavePerformanceTracker` adds ×3. `sundering`'s `EnemyWaveCore` has **zero** couplings; its `EnemyWaveDirector` has `GameManager.Instance` ×3 + `EnemyRegistry.Instance` ×1 |
| **Cost** | 4 |
| **Priority** | — (scored in Task 7) |

> Judgment note: scope this to the *budget + composition* core (`WavePointsCalculator`,
> `WaveCompositionBuilder`, `WavePerformanceTracker`, `EnemyWaveCore`) and leave both
> `WaveManager` and `SpawnManager` behind. Extracting `WaveManager` itself is a Cost 5.

## 3D active ragdoll (physical rig, pose driving, LOD)

| | |
|---|---|
| **Appears in** | `BrutalArena/Scripts/ActiveRagdoll/` (C#) — `PhysicalRigBuilder.cs` 424, `ActiveRagdollController.cs` 198, `PoseDriver.cs` 28, `RagdollLod.cs` 20, `ActiveRagdollTuning.cs` 15 |
| **Reuse** | 1 — `sundering/Scripts/Entities/Ragdolls/` is 2D (`Ragdoll.cs` 286, `RagdollColorApplier.cs` 105) and shares nothing but the word |
| **Best impl** | `BrutalArena` — only implementation. Builds a `PhysicalBone3D` rig from a `Skeleton3D`, keys bodies by bone index so one logical part can own several bodies (an arm is upper arm + forearm, and a sever takes the forearm with it), velocity-steers toward a stand pose anchored at the server-authoritative transform every physics tick, with flinch/stagger/knockdown/death states and an LOD tier |
| **Coupling to cut** | zero `X.Instance`, zero `res://`, zero `GetNode("/root/…")` — but three namespace-level dependencies that are the real cost: `MultiplayerTemplate.Combat` (`NetworkEnemy`, `BodyState`, part enums), `MultiplayerTemplate.Gore` (`GoreDirector`, which owns attachment), and `MultiplayerTemplate.MeshPipeline` (`SkeletonFactory`, `EnemyRigResource`). The module needs its own part taxonomy and a `IRagdollHost` transform/state source |
| **Cost** | 4 |
| **Priority** | — (scored in Task 7) |

## Not scheduled (Cost 5 — recorded for the record)

### Background sim thread + double-buffered render bridge

| | |
|---|---|
| **Appears in** | `OlderProjects/UntitledSpaceGame/Shipborn.Sim/Threading/` (C#) — `ShipSimDomain.cs` 3273, `PauseBarrier.cs` 164, `PauseMode.cs` 24 — with `Shipborn.Sim/Bridge/` (`SimBridge.cs` 66, `RenderState.cs` 56, `SimCommand.cs` 326, `*RenderData.cs`) and `Scripts/Bridge/ShipThreadNode.cs` (159) + `CachedDomainRenderProxy.cs` (97)<br>`sundering/Scripts/Levels/FallingSand/DestructibleTileMap` — its own worker thread with tick/done gates and a buffer swap, inside a ~8.8k-line partial class |
| **Reuse** | 2 — independent |
| **Best impl** | `UntitledSpaceGame` — the boundary is enforced, not merely intended: `Shipborn.Sim/` may not `using Godot`, commands cross in as typed `SimCommand` records, state crosses out as immutable `RenderData` snapshots, and a `RenderProxyMutationLintTests` xUnit test *fails the build* if a render proxy calls `AddChild`/`RemoveChild`/`QueueFree` inside its per-frame tick (the v1.0 perf root cause) |
| **Coupling to cut** | not a coupling problem — a shape problem. The reusable content is an architecture (assembly split + command/snapshot bridge + pause barrier + a lint test), not a class; `ShipSimDomain` is 3273 lines of Shipborn game state. Extracting this means designing a generic `SimDomain<TCommand, TSnapshot>` from scratch and porting two games onto it |
| **Cost** | 5 |
| **Priority** | — (not scheduled) |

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
