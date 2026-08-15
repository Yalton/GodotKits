# Open items after Wave 1

Wave 1 extracted seven new modules (`SmokeKit`, `RngKit`, `NetClockKit`,
`CrashKit`, `PerfKit`, `RpcGuardKit`, `PoolKit`), bringing the library to
twelve. Everything below survived to hand-off. Wave 0's open items are in
`open-items-2026-08-15.md` and are still open.

## Decisions that are yours, not the process's

**O-1. Where do the seven new repos live?** Each is its own git repo with **no
remote at all**. Nothing has been pushed. Wave 0's five point at GitHub remotes
under their *old* names (`InputRemapManager.git` and friends), which is a
separate open decision. Both want resolving together, since the seven Wave 1
READMEs also have no `## Shipping as a submodule` section — there is no URL to
document yet.

**O-2. Does this library speak to GDScript?** It has not decided, and the
twelve modules disagree:
- Wave 0's five communicate outward through Godot `[Signal]` — 18 declarations.
- Wave 1's seven declare **zero** `[Signal]`. `NetClockKit` instead exposes
  four plain C# `event Action<>` members, which are invisible to GDScript and
  to the editor's connection panel.
- Meanwhile `PerfKit` and `PoolKit` deliberately add `snake_case` aliases
  *specifically so GDScript can drive them*.

For `RngKit`, `RpcGuardKit`, `SmokeKit` and `CrashKit` there is nothing to
signal, so their silence is correct. `NetClockKit` is the real case:
`SampleReceived`/`TimerStarted`/`TimerExpired` are exactly what a game wires up.

**O-3. `Log.cs` has three shapes across the library.**
- Wave 0's five plus `SmokeKit`: `RegisterModule, Debug, Info, Warning, Error`
- `PerfKit`, `PoolKit`: `Debug, Info, Warning, Error` (correctly dropping the
  vestigial no-op `RegisterModule`)
- `RpcGuardKit`: a single `Warn(string)` with no module parameter

Also `CrashKit` ships **no** shim and logs 9 times via raw `GD.Print`, so it is
the one module whose output a consumer cannot retarget by editing one small
file. Its README now says so plainly. Converging the shapes is a design call.

**O-4. Should `NetClockKit`'s scheduler run on local time when offline?**
Currently `_Process` early-returns without a real peer, and that gate sits
above both `RunScheduledActions()` and `CheckTimers()`. Verified consequences,
now documented in its README but not changed:
- `ScheduleAfter`/`ScheduleAtServerTime` accept work unconditionally into
  `_scheduled`, which **never drains offline** — an unbounded list, not a no-op.
- `StartTimer` guards only on `!Multiplayer.IsServer()`, which is `true`
  offline, so it proceeds and `TimerStarted` fires (confirmed: `ApplyTimer` is
  `[Rpc(CallLocal = true)]`, which Godot invokes locally regardless of peer) —
  but `CheckTimers()` never runs, so **`TimerExpired` can never fire**. A
  single-player consumer gets the start signal and waits forever.

A fix wave was the wrong place to decide this, so it was documented instead.

## Parked with a ruling

**O-5. `SmokeKit` doc-comment residue.** The final fix wave cleaned
`BatchSmokeHost.cs` and most of `Smoke.cs` of sundering-specific references,
but missed two spots:
- `SmokeHarness.cs:20-22` — still cites `tools/run-smoke`, `ComboSimHarness`
  and `tools/run-combos`
- `Smoke.cs:49` — still says `(ComboSimHarness)`

None of those tools or types exist in this module or in any consumer's project,
and because they are XML doc comments they surface in IDE tooltips.

**Ruling:** parked, not fixed. It is documentation accuracy rather than a
functional defect — no build, test, or runtime behaviour is affected — and the
process allows exactly one fix wave after the final review, which was spent on
the two blocking items and eleven other fixes. Cost if wrong: a consumer reads
a tooltip naming a tool they do not have. It is a four-line edit whenever
`SmokeKit` is next touched.

## Known characteristics, deliberately left as-is

- **`PoolKit`'s `Acquire()` lazy-grows past `ParticleBudget` and never returns
  null**, so "budget" is a pre-warm target rather than a cap. This is preserved
  production behaviour, documented under the README's "Budget-exhaustion
  contract" heading.
- **`PoolKit`'s new double-release guard uses `Stack<T>.Contains`**, an O(n)
  scan rather than O(1). Correct, and fine at budget-bounded pool sizes.
- **`PerfKit` accumulates ~76 bytes per captured frame** (≈270 KB/minute at
  60 fps) for as long as capture is on. Opt-in, and now documented.
- **`CrashKit` mutates global `ProjectSettings` flush flags** in `Initialize()`
  (`application/run/flush_stdout_on_print` and `..._strict`) so a crash log
  tail is not lost. Session-scoped, defensible for a crash handler, and now
  documented along with its per-print disk-flush cost.

## Corrected claim worth remembering for future waves

**O-6. The single-assembly build proves less than was claimed for it.** Both
waves cited "compile every module's sources into one assembly, 0 errors" as
evidence for the zero-dependency promise. It genuinely proves no module
reaches outside `Godot`/`System` — no host types, no external addons. It
**cannot** prove the absence of cross-module coupling, because compiling
everything together makes all modules mutually visible; one module could
reference another's types and the build would still succeed.

The missing check was run separately: for each of the twelve modules, grepping
its `.cs` for every other module's namespace returns nothing. Cross-module
coupling is genuinely absent — but by that check, not the assembly build. Use
both in future waves, and do not recycle the weaker claim.

## Two latent bugs this wave found, for the record

Both were invisible inside their host projects and only appeared once the code
ran standalone with nothing attached:

- **Godot 4.6 auto-attaches an `OfflineMultiplayerPeer` to every `SceneTree`**,
  so `Multiplayer.HasMultiplayerPeer()` returns `true` with no peer.
  `NetClockKit` was reporting itself synchronized while completely offline.
- **The same behaviour makes `Multiplayer.IsServer()` return `true` offline**,
  so `RpcGuardKit`'s `RequireServer` — a server-authority guard — silently
  passed in a single-player build. That is a security property failing open.

Both are fixed with a `MultiplayerPeer is not null and not OfflineMultiplayerPeer`
exclusion and covering assertions. A library-wide audit confirmed no other
module takes the trap: only three of the twelve touch multiplayer at all, and
`SmokeKit` already had the correct check inherited from its host.
