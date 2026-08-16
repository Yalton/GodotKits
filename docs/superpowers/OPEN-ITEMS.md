# Open items — portable systems library

Current as of the Wave 2 cleanup. Replaces the three per-wave lists
(`open-items-2026-08-15.md`, `open-items-wave-1.md`, `open-items-wave-2.md`),
which are in git history if you want the full trail.

Everything actionable without a decision from you has been done. **D-2 and D-4
are now decided and implemented** — see *Decisions closed* below. What remains
is two open decisions, a short list of deliberate characteristics, and some
host-project notes that were never this library's to fix.

---

## Decisions closed

### D-2 — the library speaks to GDScript. **Done.**

Every module now communicates outward through Godot `[Signal]`, satisfying
the spec's module contract. The three event-based modules were converted:

| Module | Signal | Shape |
|--------|--------|-------|
| `NetClockKit` | `SampleReceived` | flattened — `int, double, double, long` |
| `NetClockKit` | `ProbeSent` | unchanged — `int, long` |
| `NetClockKit` | `TimerStarted` | flattened — `string, long` |
| `NetClockKit` | `TimerExpired` | unchanged — `string` |
| `ConnQualityKit` | `QualityChanged` | flattened — `long, double, double, double, int` |
| `ChatKit` | `MessageReceived` | unchanged — `long, string, string` |

Godot's source generator emits a C# event of the same name and signature for
each `[Signal]`, so the three whose parameters were already primitives
converted with **no source change for C# consumers** — `chat.MessageReceived
+= handler` still compiles.

The three that carried a `record struct` (`ClockSample`, `NetworkDeadline`,
`ConnectionQuality`) could not: signals cannot marshal one. Those keep their
typed C# event alongside the flattened signal, renamed with an `On` prefix
because the unprefixed name now belongs to the generated signal event —
`OnSampleReceived`, `OnTimerStarted`, `OnQualityChanged`. Each pair is
emitted from a single place in the source so the two surfaces cannot drift.

One further consequence: `NetworkClock`'s `serverTick` is `long` in the
signal where `AuthoritativeTick` is `ulong`, since a signal parameter must be
a Variant type. The typed event still carries the `ulong`.

Six assertions were added across the three demos asserting `HasSignal` for
each, so a future revert to a plain C# event fails the gate.

### D-1 — the modules live on Gitea. **Done.**

Every module has a repository at `repo.billbert.co/yalt/<Name>Kit`, private on a
sign-in-gated instance, plus an umbrella at `yalt/GodotKits` that tracks them all
as submodules. `git clone --recurse-submodules` gives a working library — verified
by cloning fresh and running the full check against it.

No repository was renamed. The five Wave 0 modules whose GitHub repos carry old
names (`DebugLogger`, `DevConsolePlugin`, `InputRemapManager`, `SettingsManager`,
`TransitionManager`) keep those repos untouched; their Gitea repo is `origin` and
the GitHub URL is preserved under a remote named `github`. Nothing has ever been
pushed to GitHub.

Branches were normalised to `main` across every module.

**D-1's original purpose is now complete too.** Every one of the 29 READMEs has an
`## Install` section carrying its real Gitea URL, covering the submodule route, the
plain-copy route, and the already-committed-inline case that makes `git submodule
add` refuse. The five Wave 0 READMEs' wrong instructions — three hardcoding the
stale GitHub remote, two saying to `git init` a repo that already existed — are
gone.

### D-4 — `NetClockKit`'s scheduler runs on local time in single-player. **Done.**

`NetworkClock` now distinguishes two states that `HasRealPeer()` alone could
not, via a `_hasEverHadPeer` flag:

- **Never had a peer — genuine single-player.** `RunScheduledActions()` and
  `CheckTimers()` run every frame. The offset is zero, so `ServerTimeUsec` is
  the local monotonic clock, which is the correct timeline for a session with
  no one else in it. `TimerExpired` now fires; before, a single-player
  consumer got `TimerStarted` and waited forever.
- **Had a peer and lost it — a real disconnect.** `_Process` returns early
  and nothing drains, because firing against a smoothed offset nobody shares
  is worse than not firing.

The unbounded-`_scheduled` leak is closed in both directions: single-player
drains it, and in the disconnected state `ScheduleAtServerTime` **refuses and
warns** rather than appending to a list that will never drain. That warning
is the module's only log call and the reason `NetClockKit` now ships a
`Log.cs` (previously listed under D-3 as deliberately absent).

Three assertions cover it in `NetClockKit.demo`.

---

## One decision still yours

### D-3. `Log.cs` has three shapes plus deliberate absence

- **Five-method, tab-indented, untagged** (`RegisterModule, Debug, Info,
  Warning, Error`): `SettingsKit`, `TransitionKit`, `DevConsoleKit`,
  `SmokeKit`, `InputRemapKit` — the Wave 0 form.
- **Four-method, space-indented, `[Kit]`-tagged** (drops the vestigial no-op
  `RegisterModule`): `PerfKit`, `PoolKit`, `CursorKit`, `ScreenshotKit`,
  `RegistryKit`.
- **`Warn`-only, single method**: `RpcGuardKit`, `ChatKit`, `ConnQualityKit`,
  and now `NetClockKit` — a legitimate minimum for modules whose only output is
  a rejection.
- **Absent by design**: `BuildIdKit`, `CrashKit`, `DebugLogKit`, `RngKit`.
  Three of those log nothing at all; `CrashKit` logs nine times
  through raw `GD.Print`, so it is the one module whose output a consumer
  cannot retarget by editing one small file. Its README says so.

Fourteen modules ship a shim. Converging them is cosmetic unless you care
about a consumer being able to retarget every module's output uniformly — in
which case `CrashKit` is the real gap, not the three shapes.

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

## Extraction is finished

Both catalogs are closed. `CATALOG.md`: 20 of 35 rows done, including both
GDScript hand-ports. `CATALOG-GAMEPLAY.md`: 14 of 17 done, three declined with
reasons, one (`StateMachineKit`) found not to be extractable — its "base class"
turned out to extend a third-party addon (`GodotParadiseFSM` by BananaHolograma,
vendored with no LICENSE), and the thirteen lines on top of it were the only part
that was actually the project's own.

Thirty-four modules, 905 assertions, coupling clean, single-assembly build clean.

What remains is not extraction work:

- **The three hardcoded secrets in Astracide** — see the host-project section
  below. The run-save key is the urgent one.
- **D-3**, the `Log.cs` shape variance, which you chose to leave.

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

- **Hardcoded secrets in Astracide — three locations, not two.**
  `BugReportService.cs:13-14` declares `DEFAULT_ENDPOINT_URL` and
  `DEFAULT_BEARER_TOKEN` as `const string`;
  `Autoload/StatTracker/StatTracker.cs:14` declares `ENCRYPTION_KEY` the same
  way; and **`Autoload/RunPersistence/RunPersistence.cs:8` declares another
  `ENCRYPTION_KEY`** — found while extracting `RunSaveKit`, and not previously
  recorded here. That third one is the key every existing run-save file is
  encrypted with, so anyone with the repository can read any player's save.
  Values were deliberately never reproduced in any artifact of this work.
  Astracide's remote is `git@repo.billbert.co:yalt/Astracide.git` — your own
  Forgejo, not public GitHub, which contains the exposure. Rotating them is a
  separate task.
- **`sundering/docs/architecture/ARCHITECTURE.md:6` says "13 content
  registries"**; there are 16 (`ActiveAbilityRegistry` and `BotSkillRegistry`
  are missing from the doc). Host doc staleness, noted while surveying.
