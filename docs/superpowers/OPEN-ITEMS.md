# Open items — portable systems library

Current as of the Wave 2 cleanup. Replaces the three per-wave lists
(`open-items-2026-08-15.md`, `open-items-wave-1.md`, `open-items-wave-2.md`),
which are in git history if you want the full trail.

Everything actionable without a decision from you has been done. What remains
is four design decisions, a short list of deliberate characteristics, and some
host-project notes that were never this library's to fix.

---

## Four decisions that are yours

### D-1. Where do the eighteen repos live?

**State:** Wave 0's five (`InputRemapKit`, `SettingsKit`, `TransitionKit`,
`DevConsoleKit`, `DebugLogKit`) each have a GitHub remote under their **old**
name — `Yalton/InputRemapManager.git`, `Yalton/SettingsManager.git`,
`Yalton/TransitionManager.git`, `Yalton/DevConsolePlugin.git`,
`Yalton/DebugLogger.git`. The other thirteen have **no remote at all**.
Nothing has ever been pushed. The meta-repo has no remote either.

**Why it blocks other things:** every module's README wants a
`## Shipping as a submodule` section, and none can be written correctly yet.
Wave 0's five currently split two ways — three hardcode the stale old-name
remote (accurate but confusing), two carry a `git init … git push -u origin
main` block that tells the reader to create a repo that already exists. The
thirteen newer ones have no such section because there is no URL to document.

**This is the one I would take first.** It unblocks eighteen READMEs in a
single pass and is the only thing standing between the library and being
shareable at all.

### D-2. Does this library speak to GDScript?

**State:** it has not decided, and the modules disagree.

- Wave 0's five communicate outward through Godot `[Signal]` — 18 declarations.
- Three modules use plain C# `event Action<>` instead: `NetClockKit`
  (`SampleReceived`, `TimerStarted`, `TimerExpired`, `ProbeSent`),
  `ConnQualityKit` (`QualityChanged`), `ChatKit` (`MessageReceived`). C# events
  are invisible to GDScript **and** to the editor's connect panel.
- Meanwhile `PerfKit` and `PoolKit` deliberately ship `snake_case` aliases
  *specifically so GDScript can call them*, and `CursorKit` and
  `InputRemapKit`'s new tracker both use `[Signal]`.

So the library currently advertises both conventions. The spec's module
contract says *"communicates outward through signals"*, which the three
event-based modules do not satisfy.

**Cost of deciding late:** three modules to convert today. Each future wave
that adds an event-based module raises it.

### D-3. `Log.cs` has three shapes plus deliberate absence

- **Five-method, tab-indented, untagged** (`RegisterModule, Debug, Info,
  Warning, Error`): `SettingsKit`, `TransitionKit`, `DevConsoleKit`,
  `SmokeKit`, `InputRemapKit` — the Wave 0 form.
- **Four-method, space-indented, `[Kit]`-tagged** (drops the vestigial no-op
  `RegisterModule`): `PerfKit`, `PoolKit`, `CursorKit`, `ScreenshotKit`,
  `RegistryKit`.
- **`Warn`-only, single method**: `RpcGuardKit`, `ChatKit`, `ConnQualityKit` —
  a legitimate minimum for modules whose only output is a rejection.
- **Absent by design**: `BuildIdKit`, `CrashKit`, `DebugLogKit`, `NetClockKit`,
  `RngKit`. Four of those log nothing at all; `CrashKit` logs nine times
  through raw `GD.Print`, so it is the one module whose output a consumer
  cannot retarget by editing one small file. Its README says so.

Thirteen modules ship a shim. Converging them is cosmetic unless you care
about a consumer being able to retarget every module's output uniformly — in
which case `CrashKit` is the real gap, not the three shapes.

### D-4. Should `NetClockKit`'s scheduler run on local time when offline?

`_Process` early-returns without a real multiplayer peer, and that gate sits
above both `RunScheduledActions()` and `CheckTimers()`. Two verified
consequences, documented in its README but deliberately not changed:

- `ScheduleAfter`/`ScheduleAtServerTime` accept work unconditionally into
  `_scheduled`, which **never drains offline** — an unbounded list, not a no-op.
- `StartTimer` guards only on `!Multiplayer.IsServer()`, which is `true`
  offline, so it proceeds and `TimerStarted` fires (`ApplyTimer` is
  `[Rpc(CallLocal = true)]`, which Godot invokes locally regardless of peer) —
  but `CheckTimers()` never runs, so **`TimerExpired` can never fire**. A
  single-player consumer gets the start signal and waits forever.

Changing it is a design call: running the scheduler on local time offline makes
single-player work, but means a client that *loses* its peer silently keeps
firing timers against a clock nobody else shares.

---

## Deliberate characteristics — documented, not defects

Recorded so nobody "fixes" them later without knowing why they are that way.

- **`PoolKit.Acquire()` lazy-grows past `ParticleBudget` and never returns
  null.** So "budget" is a pre-warm target, not a cap. Preserved production
  behaviour; documented under the README's "Budget-exhaustion contract".
- **`PerfKit` accumulates ~76 bytes per captured frame** (≈270 KB/minute at
  60 fps) for as long as capture is on. Opt-in, documented.
- **`CrashKit` mutates global `ProjectSettings` flush flags** in `Initialize()`
  so a crash log tail is not lost. Session-scoped, documented, with its
  per-print disk-flush cost noted.
- **`ChatKit` and `ConnQualityKit`'s inlined rate limiters have no eviction
  path.** Both dropped `Forget(peerId)` from `RpcGuardKit`'s original because
  neither module owns a disconnect hook; entries accumulate one per peer for
  the process lifetime. Documented in both READMEs, and each copy's provenance
  comment now names the omission.
- **`ChatKit` opens its input box on Enter in a genuinely solo session**, where
  the original would not. The dropped gate made no authority or relay decision.
  Disclosed in the README.
- **`ConnQualityKit` reports `Timeout`, not `Host`, for a live client with no
  probe source attached.** The outbound RPC is suppressed until a first sample
  arrives, so it does not spam the server, but the local reading stays honest.
  Documented in three places.

## The duplication-over-dependency trade, at three copies

`RpcGuardKit`, `ConnQualityKit` and `ChatKit` each carry their own inlined copy
of the same server-authority guard and fixed-window rate limiter, because the
spec forbids depending on another module.

The trade is holding — but it has already cost twice within a single wave: one
copy shipped without the `maximum <= 0` guard the others had, and two copies
silently dropped `Forget(peerId)`. **Neither loss was detectable by any
automated check the library has** — not the demo build, the export gate, the
smoke harness, or the cross-module grep. Only reading all three side by side
found them.

Each copy now carries a provenance comment naming its source *and* its
deliberate omissions, which is the cheap mitigation. At six copies this needs
revisiting: fifteen pairwise comparisons, read a wave apart, is not a review a
human reliably performs.

## Minor, genuinely still open

- **`SmokeKit`'s doc comments cite tools that do not exist for a consumer** —
  `tools/run-smoke`, `tools/run-combos`, `ComboSimHarness` at
  `SmokeHarness.cs:20-22` and `Smoke.cs:49`. These are XML doc comments, so
  they surface in IDE tooltips. Four lines.
- **`DevConsoleKit`'s "Enabling / security" README paragraph is dense** — it is
  also the most precise text in that README (it distinguishes gating execution
  from gating registration), so reformat rather than trim.
- **`InputRemapKit` mixes indentation internally** — `InputRemapManager.cs`
  uses tabs, the newer `InputDeviceTracker.cs` uses four spaces. The library
  has no formatter and no stated convention.

## Notes for whoever writes the next extraction plan

- **The catalog's "Coupling to cut" cells are a planning aid, not an exhaustive
  list.** Five of seven Wave 2 tasks found theirs incomplete, each in a
  different shape — a static call on a global-namespace host type, a type
  reference to a host enum, a hardcoded `user://` path, and twice a reference
  to a type that is another shipped module's source. The reliable detector is
  the standalone demo build: a module still referencing a host type simply
  fails to compile. `CATALOG.md` now carries this caveat.
- **`tools/verify-library.sh` is the library-wide check.** It discovers modules
  automatically, so a new wave needs no edit. Do not re-type it into a plan —
  the re-typed version shipped two defects.
- **The `Storyteller / event director` row** (rank 15) notes that leaving
  `SimEvent.cs` behind disposes of its `TileCoord` reference, but `SimEventKind`
  lives in that same file. Coherent only under the row's own plan that
  `SimEventKind` becomes a caller-supplied id. Worth explicit attention at
  extraction time.
- **Two Cost 1–2 rows remain**: `Weather & day/night cycle` and
  `WFC GridMap level generator`, both GDScript hand-ports. That is different
  work from extracting C# and deserves its own wave.

## Host-project items — never this library's to fix

- **Hardcoded secrets in Astracide.** `BugReportService.cs:13-14` declares
  `DEFAULT_ENDPOINT_URL` and `DEFAULT_BEARER_TOKEN` as `const string`;
  `Autoload/StatTracker/StatTracker.cs:14` declares `ENCRYPTION_KEY` the same
  way. Values were deliberately never reproduced in any artifact of this work.
  Astracide's remote is `git@repo.billbert.co:yalt/Astracide.git` — your own
  Forgejo, not public GitHub, which contains the exposure. Rotating them is a
  separate task.
- **`sundering/docs/architecture/ARCHITECTURE.md:6` says "13 content
  registries"**; there are 16 (`ActiveAbilityRegistry` and `BotSkillRegistry`
  are missing from the doc). Host doc staleness, noted while surveying.
