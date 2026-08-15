# Wave 1 Extraction Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Extract seven new portable modules from the host game projects — the out-of-band smoke-harness framework plus the six lowest-cost entries from `CATALOG.md`.

**Architecture:** Each module is copied (never cut) out of its host project into `Modules/<Name>Kit/`, stripped of the couplings its catalog row names, brought up to the spec's module contract, and paired with a `<Name>Kit.demo/` Godot project whose `DemoHarness.cs` asserts against the module's public API and exits 0/1 under `--smoke`. Unlike Wave 0 these are **new** repos, so `git init` is correct here.

**Tech Stack:** Godot 4.6 mono (`godot` → `4.6.stable.mono`), .NET SDK 10.0.110, C#.

**Spec:** `docs/superpowers/specs/2026-08-15-portable-systems-library-design.md`
**Catalog:** `CATALOG.md` — each task below corresponds to one row; the row carries the coupling list this plan works from.

## Global Constraints

Copied from the spec and from Wave 0's empirically-established facts. Every task's requirements implicitly include this section.

- **Zero runtime dependencies.** No module may reference another module, a host project type, or an external addon. Each carries its own `Log.cs` `GD.Print` shim. **This binds modules, not demo projects** — but no Wave 1 demo needs a second addon, so in practice every demo installs exactly one.
- **One PascalCase name ending in `Kit`** per module, used identically for folder, namespace, and install directory.
- **No hardcoded `res://` paths to project content.** Targets arrive as parameters or `[Export]`s. `user://` paths likewise become configurable where the module writes files.
- **Script-first autoloads.** Ship a `.tscn` only where there is genuine node structure. A single `Node` + script is not genuine structure. None of Wave 1's seven needs a `.tscn`.
- **Copy out, never cut out.** Host game projects are NEVER modified. Nothing outside `/data/fast/Projects/Tech/Games/Godot/Modules/` is written.
- **Godot 4.6**, `config/features=PackedStringArray("4.6", "C#", "Forward Plus")` in every demo `project.godot`.
- **A module is done only when** its headless smoke harness exits 0 **and** its headless export succeeds, with actual command output shown.
- **`net8.0`** works under the .NET 10.0.110 SDK. No `TargetFramework` change.
- **`project/assembly_name` and the `.csproj` filename must be byte-identical.** `RngKit.demo.csproj` requires `project/assembly_name="RngKit.demo"`. A mismatch fails to instantiate *every* C# script with a misleading "class could not be found" error and the smoke run hangs rather than failing.
- **MSBuild's compile glob cannot enumerate into a symlinked directory.** Glob the module's real path and transform item identities back onto the symlinked path (see File Structure).
- **Each demo needs its own `.sln`**, which Godot never generates headlessly; `--export-release` fails without it. `dotnet new sln -n "<Name>Kit.demo" -f sln`, `dotnet sln add`, then hand-fix the six `Release|*` lines `dotnet sln add` wrongly maps to `Debug|Any CPU`.
- **Run `dotnet build` BEFORE `godot --headless --path . --import`**, or you hit the hang symptom even when names are correct.
- **These are new repos: `git init` IS correct.** (Wave 0's five pre-existed — that is not the case here.) **Do not push.**

## Wave 1 scope and order

Chosen from the catalog's Cost 1–2 tier rather than strict Priority order, because 20 of 35 entries are Cost 3+ and strict order walks into tangled work by rank 5. `Content registry` is skipped despite ranking 3, on its own row's warning that its deliverable is a pattern plus a `.tscn` convention rather than a class, so it will behave like a Cost 3.

| # | Module | Catalog row | Rank | Cost | Source of best impl |
|---|---|---|---|---|---|
| 1 | `SmokeKit` | Headless smoke-test harness framework | out of band | 1 | sundering |
| 2 | `RngKit` | Deterministic RNG | 4 | 1 | UntitledSpaceGame |
| 3 | `NetClockKit` | Synchronized network clock, tick and timers | 12 | 1 | 3DMultiplayerTemplate |
| 4 | `CrashKit` | Crash handler, freeze watchdog and crash reports | 13 | 1 | Astracide |
| 5 | `PerfKit` | Frame-time and performance telemetry | 1 | 2 | merge (sundering + UntitledSpaceGame) |
| 6 | `RpcGuardKit` | Server-authoritative RPC guards and rate limiting | 2 | 2 | 3DMultiplayerTemplate |
| 7 | `PoolKit` | Object pooling | 8 | 2 | sundering |

Cost 1 rows run first so the cycle is proven on modules with nothing to cut, before the Cost 2 rows introduce real coupling-cutting.

**Wave 1 demos keep the inline `DemoHarness.cs` pattern that Wave 0 proved five times.** They do *not* adopt `SmokeKit` as their harness. Adopting it would make every demo depend on another module, and while the spec's zero-dependency rule technically binds modules rather than demos, coupling seven gates to one module's stability trades away the property that makes each module verifiable alone. `SmokeKit` is extracted because batch-running many harnesses in one Godot boot is valuable to *host projects* — sundering uses it to avoid ~188 cold boots — not because Wave 1 needs it.

## File Structure

Per module, identical to Wave 0's reviewed layout:

| Path | Responsibility |
|---|---|
| `Modules/<Name>Kit/` | Its own new git repo. Addon content only: `.cs` files, `Log.cs`, `README.md`. |
| `Modules/<Name>Kit.demo/project.godot` | Demo project. Registers the autoload where the module has one. |
| `Modules/<Name>Kit.demo/<Name>Kit.demo.csproj` | Builds demo + symlinked module sources. |
| `Modules/<Name>Kit.demo/<Name>Kit.demo.sln` | Required by the export gate. |
| `Modules/<Name>Kit.demo/Demo.tscn` | Demo scene, root runs `DemoHarness.cs`. |
| `Modules/<Name>Kit.demo/DemoHarness.cs` | Assertions + `SMOKE-SUMMARY` + exit code. **This is the test.** |
| `Modules/<Name>Kit.demo/export_presets.cfg` | Linux preset. |
| `Modules/<Name>Kit.demo/addons/<Name>Kit` | Symlink → `../../<Name>Kit`. |

Copy `Modules/RngKit.demo/` from an existing Wave 0 demo once it exists; for Task 1, copy from `Modules/DebugLogKit.demo/`. The `.csproj` is identical across all modules except the name:

```xml
<Project Sdk="Godot.NET.Sdk/4.6.0">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <RootNamespace><Name>KitDemo</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <!-- MSBuild's globber will not enumerate into a symlinked directory, so glob the
         module's real path and rewrite each item's identity onto the symlinked path
         Godot expects. Do NOT set EnableDefaultCompileItems=false. -->
    <_ModuleRealFiles Include="../<Name>Kit/**/*.cs" />
    <Compile Include="@(_ModuleRealFiles->'addons/<Name>Kit/%(RecursiveDir)%(Filename)%(Extension)')" />
  </ItemGroup>
</Project>
```

### Tests that exist in host projects

Three source modules ship unit tests: `MultiplayerTemplate.Tests/RpcSecurityTests.cs`, `MultiplayerTemplate.Tests/NetworkTimeMathTests.cs`, and `Shipborn.Sim.Tests/Events/IrngTests.cs`. **Port their test cases into the module's `DemoHarness.cs` as assertions** rather than standing up a second test framework per module. The coverage is what matters; one gate per module is the contract Wave 0 established. Each relevant task below names the cases to carry over.

---

### Task 1: SmokeKit — the batch smoke-harness framework

The pilot. Zero coupling to cut, so this task exercises the *new-module cycle* (copy → contract → demo → `git init`) without coupling work confusing the signal.

**Files:**
- Create: `Modules/SmokeKit/SmokeHarness.cs`, `Smoke.cs`, `BatchSmokeHost.cs`, `Log.cs`, `README.md`
- Create: `Modules/SmokeKit.demo/` (full set + `PassHarness.cs`, `FailHarness.cs`, + `addons/SmokeKit` symlink)

**Interfaces:**
- Consumes: nothing.
- Produces (module public API, namespace becomes `SmokeKit`):
  - `public abstract class SmokeHarness` — `Tree` (`SceneTree`), `ExitCode` (`int?`), `Root`/`GetRoot()` (`Window`), `CurrentScene` (`Node`), `AutoAcceptQuit` (`bool`), `GetMultiplayer(NodePath?)`, `SetMultiplayer(MultiplayerApi?, NodePath?)`, `GetNodesInGroup(StringName)`, `Quit(int exitCode = 0)`, `virtual void _Initialize()`, `virtual bool _Process(double)`, `virtual bool _PhysicsProcess(double)`
  - `public static class Smoke` — `Checks` (`int`), `Fails` (`int`), `Check(bool cond, string label)`, `Finish(SmokeHarness, string)`, `Finish(SceneTree, string)`
  - `public partial class BatchSmokeHost : SceneTree` — invoked as `godot --headless --path . -s res://addons/SmokeKit/BatchSmokeHost.cs -- Name1 Name2`; prints `[BATCH-RESULT] <name> rc=<code>` per harness; process exit 0 = all passed, 1 = any failed, 2 = usage. Honours a `SMOKE_TIMEOUT` env var as a per-harness watchdog.

- [ ] **Step 1: Copy the trio out (host untouched)**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p SmokeKit
cp ../sundering/Scripts/Test/Support/SmokeHarness.cs \
   ../sundering/Scripts/Test/Support/Smoke.cs \
   ../sundering/Scripts/Test/Support/BatchSmokeHost.cs SmokeKit/
wc -l SmokeKit/*.cs   # expect 69, 79, 291 (order varies)
git -C ../sundering status --porcelain | wc -l   # MUST be unchanged from before
```

- [ ] **Step 2: Rename the namespace and add the `Log.cs` shim**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
sed -i 's/^namespace Sundering\.Test;/namespace SmokeKit;/' SmokeKit/*.cs
grep -rn "Sundering" SmokeKit/ || echo "CLEAN"
```

Expect `CLEAN`. Then create `SmokeKit/Log.cs`, byte-identical in shape to the four Wave 0 modules (copy `InputRemapKit/Log.cs` and change only its namespace and the bracket tag):

```csharp
using Godot;

namespace SmokeKit;

internal static class Log
{
    private const string Tag = "[SmokeKit] ";
    public static void Info(string msg) => GD.Print(Tag + msg);
    public static void Warn(string msg) => GD.PushWarning(Tag + msg);
    public static void Error(string msg) => GD.PushError(Tag + msg);
    public static void Debug(string msg) => GD.Print(Tag + msg);
    public static void Print(string msg) => GD.Print(Tag + msg);
}
```

If `InputRemapKit/Log.cs` exposes a different method set, match **that** file exactly rather than this listing — the five shims are identical by design and drift between them is a defect.

- [ ] **Step 3: Write the failing test**

`SmokeKit`'s demo is the one whose shape differs: the thing under test is itself a `SceneTree` main loop, so the harness cannot simply call it from `_Ready`. Instead, `Demo.tscn`'s harness **shells out** to a second Godot process running `BatchSmokeHost`, and asserts on its markers and exit code.

Create two trivial harnesses that the batch host will run, `Modules/SmokeKit.demo/PassHarness.cs`:

```csharp
using Godot;
using SmokeKit;

public class PassHarness : SmokeHarness
{
    public override void _Initialize()
    {
        Smoke.Check(1 + 1 == 2, "arithmetic works");
        Smoke.Finish(this, nameof(PassHarness));
    }
}
```

and `Modules/SmokeKit.demo/FailHarness.cs`:

```csharp
using Godot;
using SmokeKit;

public class FailHarness : SmokeHarness
{
    public override void _Initialize()
    {
        Smoke.Check(false, "deliberately failing check");
        Smoke.Finish(this, nameof(FailHarness));
    }
}
```

`FailHarness` exists so the gate proves it can go red. A harness framework that only ever reports success is worthless, and this is the one module where that risk is not hypothetical.

Then `Modules/SmokeKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Diagnostics;
using System.Linq;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    private static (string stdout, int exitCode) RunBatch(params string[] harnessNames)
    {
        var psi = new ProcessStartInfo
        {
            FileName = OS.GetExecutablePath(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = ProjectSettings.GlobalizePath("res://"),
        };
        psi.ArgumentList.Add("--headless");
        psi.ArgumentList.Add("--path");
        psi.ArgumentList.Add(ProjectSettings.GlobalizePath("res://"));
        psi.ArgumentList.Add("-s");
        psi.ArgumentList.Add("res://addons/SmokeKit/BatchSmokeHost.cs");
        psi.ArgumentList.Add("--");
        foreach (string n in harnessNames) psi.ArgumentList.Add(n);

        using var p = Process.Start(psi)!;
        string outText = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (outText, p.ExitCode);
    }

    public override void _Ready()
    {
        var (passOut, passRc) = RunBatch("PassHarness");
        Check("a passing harness reports rc=0",
            passOut.Contains("[BATCH-RESULT] PassHarness rc=0"));
        Check("a bucket of only passing harnesses exits 0", passRc == 0);

        var (failOut, failRc) = RunBatch("FailHarness");
        Check("a failing harness reports a non-zero rc",
            failOut.Contains("[BATCH-RESULT] FailHarness rc=") &&
            !failOut.Contains("[BATCH-RESULT] FailHarness rc=0"));
        Check("a bucket containing a failure exits non-zero", failRc != 0);

        var (bothOut, bothRc) = RunBatch("PassHarness", "FailHarness");
        Check("both harnesses run in ONE boot and both report",
            bothOut.Contains("[BATCH-RESULT] PassHarness rc=0") &&
            bothOut.Contains("[BATCH-RESULT] FailHarness rc="));
        Check("a mixed bucket exits non-zero", bothRc != 0);

        var (_, usageRc) = RunBatch();
        Check("no harness names is a usage error (rc=2)", usageRc == 2);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Seven assertions. The third batch call is the one that matters most: it proves the framework's actual selling point — several harnesses inside one Godot boot.

- [ ] **Step 4: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/SmokeKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the demo project does not exist yet. This confirms you are invoking the right path before the code exists to satisfy it.

- [ ] **Step 5: Create the demo project**

Copy `Modules/DebugLogKit.demo/`'s `project.godot`, `.csproj`, `Demo.tscn`, `export_presets.cfg` and adapt, substituting `SmokeKit` everywhere including `config/name`, `assembly_name`, `RootNamespace`, and `export_path`. Drop DebugLogKit's `[autoload]` and `[editor_plugins]` sections — **SmokeKit has no autoload**; it is a library of types plus a main loop.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p SmokeKit.demo/addons
ln -s ../../SmokeKit SmokeKit.demo/addons/SmokeKit
dotnet new sln -n "SmokeKit.demo" -f sln
mv SmokeKit.demo.sln SmokeKit.demo/ 2>/dev/null || true
cd SmokeKit.demo && dotnet sln "SmokeKit.demo.sln" add SmokeKit.demo.csproj
```

Then hand-fix the six `Release|*` lines in the `.sln` that `dotnet sln add` maps to `Debug|Any CPU`, pointing them at `Release|Any CPU`. Compare against `../DebugLogKit.demo/DebugLogKit.demo.sln` — it is correct and differs only in name and GUIDs.

- [ ] **Step 6: Run the test and verify it passes**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/SmokeKit.demo
dotnet build 2>&1 | tail -5
godot --headless --path . --import
timeout 300 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 7/7`, `EXIT=0`. The timeout is generous because this harness spawns four child Godot processes.

If `BatchSmokeHost` cannot resolve `PassHarness`/`FailHarness` by name, read how it discovers harnesses (it reflects over loaded types) and put the two classes wherever that lookup can see them — a namespace or assembly move on the **demo** side. Do not change the module's discovery mechanism to suit the test.

- [ ] **Step 7: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/SmokeKitDemo.x86_64; echo "EXIT=$?"
ls -lh build/SmokeKitDemo.x86_64
```

Expected: `EXIT=0` and a binary on disk.

- [ ] **Step 8: Write the README**

`Modules/SmokeKit/README.md`, following the structure of `InputRemapKit/README.md`: a one-paragraph purpose statement, a file table (`SmokeHarness.cs`, `Smoke.cs`, `BatchSmokeHost.cs`, `Log.cs`), setup, an API sketch with real code, and a **Porting caveats** section. For this module the caveats read:

> Not an autoload — install the folder and reference the types. `BatchSmokeHost` is a `SceneTree` main loop invoked with `-s`, not a scene. Harnesses are discovered by name via reflection, so they must live in the consuming assembly. Honours a `SMOKE_TIMEOUT` env var as a per-harness watchdog. Exit codes: 0 = every harness passed, 1 = any failed, 2 = usage error.

- [ ] **Step 9: Initialise the repo and commit both**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/SmokeKit
git init -q && git add -A
git commit -q -m "SmokeKit: batch headless smoke-harness framework for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect SmokeKit.demo/* ONLY, never SmokeKit/*
git commit -q -m "Wave 1: SmokeKit demo project"
```

If `SmokeKit/` files appear in the meta-repo's `git status`, stop — the `.gitignore` is not matching and the module repo would be swallowed.

---

### Task 2: RngKit — deterministic RNG

Catalog rank 4, Cost 1, coupling to cut: **none**. The best implementation is already `using`-free of Godot.

**Files:**
- Create: `Modules/RngKit/IRng.cs`, `SplitMix64Rng.cs`, `Log.cs`, `README.md`
- Create: `Modules/RngKit.demo/` (full set + `addons/RngKit` symlink)

**Interfaces:**
- Consumes: the demo layout and `.csproj` shape from Task 1.
- Produces (namespace `RngKit`):
  - `public interface IRng`
  - `public sealed class SplitMix64Rng : IRng` — `SplitMix64Rng(ulong seed)`, `ulong State { get; set; }`, `ulong NextUlong()`, `int NextInt(int max)`, `double NextDouble()`

- [ ] **Step 1: Write the failing test**

Create `Modules/RngKit.demo/DemoHarness.cs`. The assertions carry over the cases from the host's own `Shipborn.Sim.Tests/Events/IrngTests.cs` — read that file and fold in any case this list misses:

```csharp
using Godot;
using System.Linq;
using RngKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        var a = new SplitMix64Rng(12345UL);
        var b = new SplitMix64Rng(12345UL);

        Check("same seed produces the same first value",
            a.NextUlong() == b.NextUlong());

        Check("same seed stays in lockstep over a run",
            Enumerable.Range(0, 100).All(_ => a.NextUlong() == b.NextUlong()));

        var c = new SplitMix64Rng(999UL);
        var d = new SplitMix64Rng(1000UL);
        Check("different seeds diverge", c.NextUlong() != d.NextUlong());

        var e = new SplitMix64Rng(42UL);
        e.NextUlong();
        ulong snapshot = e.State;
        ulong afterSnapshot = e.NextUlong();
        e.State = snapshot;
        Check("State round-trips: restoring replays the same next value",
            e.NextUlong() == afterSnapshot);

        var f = new SplitMix64Rng(7UL);
        Check("NextInt stays within [0, max)",
            Enumerable.Range(0, 1000).All(_ => { int v = f.NextInt(10); return v >= 0 && v < 10; }));

        var g = new SplitMix64Rng(7UL);
        Check("NextInt covers its whole range over many draws",
            Enumerable.Range(0, 1000).Select(_ => g.NextInt(10)).Distinct().Count() == 10);

        var h = new SplitMix64Rng(3UL);
        Check("NextDouble stays within [0, 1)",
            Enumerable.Range(0, 1000).All(_ => { double v = h.NextDouble(); return v >= 0.0 && v < 1.0; }));

        IRng viaInterface = new SplitMix64Rng(55UL);
        var direct = new SplitMix64Rng(55UL);
        Check("the IRng seam behaves identically to the concrete type",
            viaInterface.NextUlong() == direct.NextUlong());

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Eight assertions. The `State` round-trip is the load-bearing one: it is the property the storyteller module's save/load depends on, and the reason this implementation beat sundering's.

If `IRng` does not declare all three of `NextUlong`/`NextInt`/`NextDouble`, adjust the interface assertion to use what it does declare — and say so in your report rather than widening the interface.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/RngKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy the module out and rename the namespace**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p RngKit
cp ../OlderProjects/UntitledSpaceGame/Shipborn.Sim/Events/IRng.cs \
   ../OlderProjects/UntitledSpaceGame/Shipborn.Sim/Events/SplitMix64Rng.cs RngKit/
sed -i 's/^namespace Shipborn\.Sim\.Events;/namespace RngKit;/' RngKit/*.cs
grep -rn "Shipborn" RngKit/ || echo "CLEAN"
git -C ../OlderProjects/UntitledSpaceGame status --porcelain | wc -l   # host unchanged
```

Expect `CLEAN`. Add `RngKit/Log.cs` matching `InputRemapKit/Log.cs` with the tag `[RngKit] `.

**Note:** this module has no `using Godot` in its two source files and needs none. `Log.cs` does — that is fine and consistent with the other modules, but if you find `Log` is never called anywhere in this module, **omit `Log.cs` entirely** and record that in the README's file table. A shim nothing uses is dead code, and the spec's contract asks for the shim so that logging carries no dependency, not so every module logs.

- [ ] **Step 4: Create the demo project and run the test**

Copy `Modules/SmokeKit.demo/`'s `project.godot`, `.csproj`, `Demo.tscn`, `export_presets.cfg`, substituting `RngKit`. No `[autoload]` — this module is plain types, not a singleton. Then:

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p RngKit.demo/addons && ln -s ../../RngKit RngKit.demo/addons/RngKit
cd RngKit.demo
dotnet new sln -n "RngKit.demo" -f sln && dotnet sln "RngKit.demo.sln" add RngKit.demo.csproj
# hand-fix the six Release|* lines to Release|Any CPU
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 12/12`, `EXIT=0`.

- [ ] **Step 5: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/RngKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 6: Write the README and commit both repos**

`Modules/RngKit/README.md` per the standard structure. **Porting caveats:**

> Engine-free — no `using Godot` in either source file, so it works in a plain .NET assembly as well as inside Godot. `State` is a public get/set `ulong`: snapshot it on save and assign it back on load to make a run replayable. Seeding is the caller's job; a networked game wants one shared seed distributed by the host.

Also record in the README that `SplitMix64Rng` is the named algorithm, so a consumer can reason about its statistical properties.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/RngKit
git init -q && git add -A
git commit -q -m "RngKit: deterministic SplitMix64 RNG with save/restore for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect RngKit.demo/* ONLY
git commit -q -m "Wave 1: RngKit demo project"
```

---

### Task 3: NetClockKit — synchronized network clock, tick and timers

Catalog rank 12, Cost 1, coupling to cut: **none** (`using Godot` only; every `.Instance` is a self-reference).

**Files:**
- Create: `Modules/NetClockKit/NetworkClock.cs`, `Log.cs`, `README.md`
- Create: `Modules/NetClockKit.demo/` (full set + `addons/NetClockKit` symlink)

**Interfaces:**
- Consumes: the demo layout from Task 1.
- Produces (namespace `NetClockKit`):
  - `public readonly record struct ClockSample(int Sequence, double RttMs, double OffsetMs, ulong ServerTick)`
  - `public static class NetworkTimeMath` — `OffsetUsec(long clientSendUsec, long clientReceiveUsec, long serverReceiveUsec)`, `TickAt(long serverTimeUsec, int tickRate = NetworkClock.TickRate)`, `RemainingSeconds(long deadlineUsec, long nowUsec)`, `Progress(long deadlineUsec, long nowUsec, double durationSeconds)`
  - `public readonly record struct NetworkDeadline(long ServerDeadlineUsec)` — `RemainingSeconds`, `Expired`, `Progress(double)`
  - `public partial class NetworkClock : Node` — `const int TickRate = 60`, `const string RoundTimer = "round"`, `const string MatchTimer = "match"`, `static Instance`, events `SampleReceived`/`ProbeSent`/`TimerStarted`/`TimerExpired`, `IsSynchronized`, `ServerTimeUsec`, `ServerTimeSeconds`, `AuthoritativeTick`, `LastRttMs`, `DeadlineAfter(double)`, `ScheduleAtServerTime(long, Action)`, `ScheduleAfter(double, Action)`

- [ ] **Step 1: Write the failing test**

The `NetworkTimeMath` half is pure and testable without a peer; the `NetworkClock` node half needs a multiplayer peer, which a smoke demo has no business standing up. Assert the math thoroughly and the node's offline-safe surface lightly. Carry over the cases in `3DMultiplayerTemplate/MultiplayerTemplate.Tests/NetworkTimeMathTests.cs` — read it and fold in anything this list misses.

Create `Modules/NetClockKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using NetClockKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        // A symmetric round trip: sent at 0, server saw it at 1000, reply seen at 2000.
        // Server clock is level with ours, so the offset is 0.
        Check("a symmetric round trip yields zero offset",
            NetworkTimeMath.OffsetUsec(0, 2000, 1000) == 0);

        // Server timestamps 1000us ahead of the midpoint => offset is +1000.
        Check("a server running ahead yields a positive offset",
            NetworkTimeMath.OffsetUsec(0, 2000, 2000) == 1000);

        Check("a server running behind yields a negative offset",
            NetworkTimeMath.OffsetUsec(0, 2000, 0) == -1000);

        Check("tick 0 is at time 0",
            NetworkTimeMath.TickAt(0) == 0UL);

        Check("one second of server time is TickRate ticks",
            NetworkTimeMath.TickAt(1_000_000) == (ulong)NetworkClock.TickRate);

        Check("TickAt honours a custom tick rate",
            NetworkTimeMath.TickAt(1_000_000, 30) == 30UL);

        Check("a deadline one second out reports ~1s remaining",
            Mathf.IsEqualApprox((float)NetworkTimeMath.RemainingSeconds(1_000_000, 0), 1.0f));

        Check("an elapsed deadline reports zero or less remaining",
            NetworkTimeMath.RemainingSeconds(0, 1_000_000) <= 0.0);

        Check("progress is 0 at the start of a window",
            Mathf.IsEqualApprox(NetworkTimeMath.Progress(1_000_000, 0, 1.0), 0f));

        Check("progress is 1 at the end of a window",
            Mathf.IsEqualApprox(NetworkTimeMath.Progress(1_000_000, 1_000_000, 1.0), 1f));

        Check("the autoload singleton resolves", NetworkClock.Instance != null);
        Check("an offline clock is not synchronized", !NetworkClock.Instance.IsSynchronized);

        var deadline = new NetworkDeadline(NetworkClock.Instance.ServerTimeUsec - 1);
        Check("a deadline in the past reports Expired", deadline.Expired);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Thirteen assertions.

**On the offset assertions:** `OffsetUsec(clientSend, clientReceive, serverReceive)` is standard NTP-style offset — read the implementation and confirm the sign convention before trusting the three expected values above. If the real convention is inverted, fix the *expected values*, not the module, and note it in your report. Getting a sign backwards here is exactly the bug this module exists to prevent.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/NetClockKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy the module out and rename the namespace**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p NetClockKit
cp ../3DMultiplayerTemplate/Scripts/Network/NetworkClock.cs NetClockKit/
sed -i 's/^namespace MultiplayerTemplate\.Network;/namespace NetClockKit;/' NetClockKit/*.cs
grep -rn "MultiplayerTemplate" NetClockKit/ || echo "CLEAN"
git -C ../3DMultiplayerTemplate status --porcelain | wc -l   # host unchanged
```

Expect `CLEAN`. Add `NetClockKit/Log.cs` with the tag `[NetClockKit] `.

- [ ] **Step 4: Create the demo project and run the test**

Copy the demo file set, substituting `NetClockKit`. This module **does** need an autoload, registered script-first (it is a single `Node` + script, so no `.tscn`):

```ini
[autoload]
NetworkClock="*res://addons/NetClockKit/NetworkClock.cs"
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p NetClockKit.demo/addons && ln -s ../../NetClockKit NetClockKit.demo/addons/NetClockKit
cd NetClockKit.demo
dotnet new sln -n "NetClockKit.demo" -f sln && dotnet sln "NetClockKit.demo.sln" add NetClockKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 18/18`, `EXIT=0`.

The clock's `_Process` will run without a multiplayer peer. If it throws or spams errors offline, that is a real portability defect — the module should be inert, not broken, without a peer. Fix it in the module (guard on `Multiplayer.HasMultiplayerPeer()`) and report it.

- [ ] **Step 5: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/NetClockKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 6: Write the README and commit both repos**

**Porting caveats:**

> `NetworkTimeMath` is pure static math over `long` microseconds and is testable off the engine; `NetworkClock` is the `Node` that owns sync. The clock is inert without a multiplayer peer — `IsSynchronized` returns false and `ServerTimeUsec` falls back to local time. `TickRate` is a `const` (60): a project needing a different rate must pass one explicitly to `TickAt`, or fork the constant. The named timers `RoundTimer`/`MatchTimer` are conveniences, not a fixed vocabulary.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/NetClockKit
git init -q && git add -A
git commit -q -m "NetClockKit: synchronized network clock, ticks and deadlines for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect NetClockKit.demo/* ONLY
git commit -q -m "Wave 1: NetClockKit demo project"
```

---

### Task 4: CrashKit — crash handler, freeze watchdog and crash reports

Catalog rank 13, Cost 1. One singleton to cut and four `user://` paths to parameterise. 579 lines — the largest single file in Wave 1.

**Files:**
- Create: `Modules/CrashKit/CrashHandler.cs`, `CrashHandlerHeartbeat.cs`, `Log.cs`, `README.md`
- Create: `Modules/CrashKit.demo/` (full set + `addons/CrashKit` symlink)

**Interfaces:**
- Consumes: the demo layout from Task 1.
- Produces (namespace `CrashKit`):
  - `public static class CrashHandler` — `Initialize()`, `Breadcrumb(string category, string message)`, `Heartbeat()`, `NotifyGracefulShutdown()`
  - plus the new configuration surface added in Step 3 below.

- [ ] **Step 1: Write the failing test**

Create `Modules/CrashKit.demo/DemoHarness.cs`. Crash reporting is awkward to test because the interesting paths involve the process dying, so assert what can be asserted without killing the harness: initialisation, breadcrumb capture, the session marker's lifecycle, and report retention.

```csharp
using Godot;
using System;
using System.Linq;
using CrashKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        string reportDir = "user://crashkit_demo_reports/";
        CrashHandler.ReportDirectory = reportDir;
        CrashHandler.EngineLogPath = "";   // no engine log to attach in this demo

        bool initThrew = false;
        try { CrashHandler.Initialize(); }
        catch (Exception e) { initThrew = true; GD.Print($"  threw: {e.Message}"); }
        Check("Initialize does not throw", !initThrew);

        Check("Initialize creates the report directory",
            DirAccess.DirExistsAbsolute(reportDir));

        Check("Initialize writes a session-active marker",
            FileAccess.FileExists(reportDir + ".session_active"));

        bool crumbThrew = false;
        try
        {
            for (int i = 0; i < 200; i++)
                CrashHandler.Breadcrumb("demo", $"crumb {i}");
        }
        catch (Exception e) { crumbThrew = true; GD.Print($"  threw: {e.Message}"); }
        Check("Breadcrumb survives overflowing its ring buffer", !crumbThrew);

        bool beatThrew = false;
        try { CrashHandler.Heartbeat(); }
        catch (Exception e) { beatThrew = true; GD.Print($"  threw: {e.Message}"); }
        Check("Heartbeat does not throw", !beatThrew);

        CrashHandler.NotifyGracefulShutdown();
        Check("a graceful shutdown clears the session marker",
            !FileAccess.FileExists(reportDir + ".session_active"));

        Check("the module writes only under its configured directory",
            !DirAccess.DirExistsAbsolute("user://crash_reports/"));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Seven assertions. The last is the point of the whole task: it fails if the module still hardcodes `user://crash_reports/`, so it is what proves the path parameterisation actually happened rather than being claimed.

**If `user://crash_reports/` already exists on this machine** from a prior Astracide run, that assertion misfires. Check before running; if it exists, assert on a marker file inside it being absent instead, and say so in your report.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/CrashKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist. Once it does but before Step 3's edits, the failure becomes a compile error on `CrashHandler.ReportDirectory`, which is the red state proving the configuration surface is genuinely missing.

- [ ] **Step 3: Copy out, cut the coupling, parameterise the paths**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p CrashKit
cp ../Astracide/Autoload/GameManager/Scripts/CrashHandler.cs \
   ../Astracide/Autoload/GameManager/Scripts/CrashHandlerHeartbeat.cs CrashKit/ 2>/dev/null
ls CrashKit/
git -C ../Astracide status --porcelain | wc -l   # compare to before; host must be unchanged
```

This file has no namespace in the host (it is in the global namespace, like `DebugLogger` was in Wave 0). Add `namespace CrashKit;` as a file-scoped namespace after the `using` block in both files.

**Cut the one singleton.** The file makes a single call to `PhysicsDeferredQueue.Instance`, an Astracide autoload. Per the catalog row, swap it to an optional callback or drop it:

```csharp
    /// <summary>
    /// Optional hook invoked when a freeze is detected, before the report is written.
    /// A host project can use it to dump subsystem state. Null by default.
    /// </summary>
    public static Action? OnFreezeDetected { get; set; }
```

and replace the `PhysicsDeferredQueue.Instance` call site with `OnFreezeDetected?.Invoke();`. Read the surrounding code first — if the call is doing something other than freeze-time state capture, choose the hook name to match what it actually does and say so in your report.

**Parameterise the four `user://` paths.** Replace the four `private const string` path constants with settable statics carrying the current values as defaults:

```csharp
    /// <summary>Directory this module writes crash reports into. Must end with '/'.</summary>
    public static string ReportDirectory { get; set; } = "user://crash_reports/";

    /// <summary>
    /// Engine log to attach to a report. Empty string disables attachment.
    /// Reading it assumes Godot's `debug/file_logging` project setting is enabled.
    /// </summary>
    public static string EngineLogPath { get; set; } = "user://logs/godot.log";
```

The session marker and the rotated log (`.log.1`) derive from these two rather than being separate settings — the marker as `ReportDirectory + ".session_active"`, the rotated log by appending `.1` to `EngineLogPath`. Update every use site. Then:

```bash
grep -n 'user://' CrashKit/*.cs
```

Every remaining hit must be a default value on one of the two properties above, not a use site.

Add `CrashKit/Log.cs` with the tag `[CrashKit] `.

- [ ] **Step 4: Create the demo project and run the test**

Copy the demo file set, substituting `CrashKit`. `CrashHandler` is a **static class, not a Node**, so there is no autoload — the demo calls `Initialize()` from the harness.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p CrashKit.demo/addons && ln -s ../../CrashKit CrashKit.demo/addons/CrashKit
cd CrashKit.demo
dotnet new sln -n "CrashKit.demo" -f sln && dotnet sln "CrashKit.demo.sln" add CrashKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 180 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 7/7`, `EXIT=0`.

`Initialize()` starts a watchdog thread. If the harness hangs at exit because that thread is not a background thread, that is a real defect for a library — fix it in the module (`IsBackground = true`) and report it.

- [ ] **Step 5: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/CrashKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 6: Write the README and commit both repos**

**Porting caveats:**

> A static class, not an autoload — call `Initialize()` once at startup and `NotifyGracefulShutdown()` on a clean exit, or every run looks like a hard kill on the next boot. Hooks `AppDomain.UnhandledException`, `ProcessExit` **and** `FirstChanceException`; the last is deliberate, because Godot swallows exceptions thrown inside engine callbacks and merely prints them, so they never reach `UnhandledException`. Writes to `ReportDirectory` (default `user://crash_reports/`) and reads `EngineLogPath` (default `user://logs/godot.log`), which assumes Godot's `debug/file_logging` project setting is enabled — set `EngineLogPath` to an empty string to disable log attachment. The freeze watchdog counts 10 consecutive missed 1 s heartbeats rather than measuring elapsed time, specifically so OS suspend/resume does not false-positive; the host must call `Heartbeat()` on a timer for it to work. Retention is capped at 20 reports. `OnFreezeDetected` is an optional hook for dumping subsystem state.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/CrashKit
git init -q && git add -A
git commit -q -m "CrashKit: crash handler, freeze watchdog and crash reports for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect CrashKit.demo/* ONLY
git commit -q -m "Wave 1: CrashKit demo project"
```

---

### Task 5: PerfKit — frame-time and performance telemetry

Catalog rank 1, Cost 2, and the only Wave 1 entry whose best implementation is a **merge**: sundering's 1%-low statistic (a pure static accumulator, zero coupling) plus UntitledSpaceGame's CSV schema (post-processable, with a header comment documenting which column to trust). Astracide's version is the one with couplings and is **not** the base — take nothing from it but ideas.

**Files:**
- Create: `Modules/PerfKit/PerfMonitor.cs`, `Log.cs`, `README.md`
- Create: `Modules/PerfKit.demo/` (full set + `addons/PerfKit` symlink)

**Interfaces:**
- Consumes: the demo layout from Task 1.
- Produces (namespace `PerfKit`):
  - `public partial class PerfMonitor : Node` — `static Instance`, `static void StartCapture()`, `static void StopCapture()`, `static string DumpReport()`, `static void Clear()`, plus the CSV surface added in Step 3: `[Export] string CsvPath`, `void WriteCsv()`
  - snake_case aliases retained for GDScript callers: `start_capture()`, `stop_capture()`, `dump_report()`, `clear()`

- [ ] **Step 1: Write the failing test**

Create `Modules/PerfKit.demo/DemoHarness.cs`. Frame-time telemetry needs frames to accumulate, so this harness waits several frames before asserting — the only Wave 1 harness that does.

```csharp
using Godot;
using System.Linq;
using PerfKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override async void _Ready()
    {
        Check("the autoload singleton resolves", PerfMonitor.Instance != null);

        PerfMonitor.Clear();
        Check("a cleared report contains no samples",
            !PerfMonitor.DumpReport().Contains("1%"));

        PerfMonitor.StartCapture();
        for (int i = 0; i < 30; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        PerfMonitor.StopCapture();

        string report = PerfMonitor.DumpReport();
        GD.Print($"  report: {report.Replace("\n", " | ")}");

        Check("a report after capture is non-empty", report.Trim().Length > 0);
        Check("the report names the 1% low statistic", report.Contains("1%"));

        string csvPath = "user://perfkit_demo.csv";
        PerfMonitor.Instance.CsvPath = csvPath;
        PerfMonitor.Instance.WriteCsv();
        Check("WriteCsv writes to the configured path", FileAccess.FileExists(csvPath));

        using (var f = FileAccess.Open(csvPath, FileAccess.ModeFlags.Read))
        {
            string header = f.GetLine();
            Check("the CSV carries a header row naming frame_ms",
                header.Contains("frame_ms"));
        }

        Check("the module wrote no file outside its configured path",
            !FileAccess.FileExists("user://performance_log.csv"));

        PerfMonitor.Clear();
        Check("Clear empties the accumulator again",
            !PerfMonitor.DumpReport().Contains("1%"));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Eight assertions. The `user://performance_log.csv` check is the coupling-cut proof: that literal is Astracide's hardcoded path, and it must not appear anywhere in the merged module.

If `DumpReport()`'s output does not contain the literal `1%`, read the real format and assert on whatever token names the statistic — do not change the module's output format to satisfy the test.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/PerfKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out the base and merge in the CSV schema**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p PerfKit
cp ../sundering/Autoload/PerfMonitor.cs PerfKit/
sed -i 's/^namespace Sundering\.Autoload;/namespace PerfKit;/' PerfKit/*.cs
grep -rn "Sundering" PerfKit/ || echo "CLEAN"
```

Expect `CLEAN`. sundering's version has **no couplings** — it is `using Godot`/`System` only — so nothing needs cutting from the base.

Now read `../OlderProjects/UntitledSpaceGame/Scripts/Debug/PerfTelemetryCapture.cs` (127 ln) and port its **CSV schema** onto this base: a 9-column CSV with a header row, written to a configurable path, including the `frame_ms` column. That column exists because `Performance.TimeProcess` had diverged from real frame time in that project, and its header comment documents which column to trust — carry that comment across, it is the most valuable line in the file.

Add to `PerfMonitor`:

```csharp
    /// <summary>
    /// Where WriteCsv() writes. Empty string disables CSV output.
    /// Default is empty: a module that writes files uninvited is a bad guest.
    /// </summary>
    [Export] public string CsvPath { get; set; } = "";

    /// <summary>Writes the accumulated samples as CSV to <see cref="CsvPath"/>.</summary>
    public void WriteCsv()
```

Implement `WriteCsv()` by porting the writer out of `PerfTelemetryCapture.cs` — open that file and copy its column list, header row and formatting rather than inventing a schema. The contract the demo harness asserts against is:

- writes nothing and returns quietly when `CsvPath` is empty
- otherwise opens `CsvPath` with `FileAccess.Open(CsvPath, FileAccess.ModeFlags.Write)`
- first line is a header row whose column names include `frame_ms`
- one row per accumulated sample, comma-separated, using `System.Globalization.CultureInfo.InvariantCulture` for every number so a comma decimal separator cannot corrupt the file on a non-English locale

That last point is not in the original and is worth adding: the original ran on one developer's machine, and a module ships to other people's.

Do **not** port Astracide's 1 Hz streaming timer or its 5 s scene-object snapshot. Both are useful, both are more coupling, and neither is in this row's scope. If you think one belongs, say so in your report rather than adding it.

Add `PerfKit/Log.cs` with the tag `[PerfKit] `.

- [ ] **Step 4: Create the demo project and run the test**

Copy the demo file set, substituting `PerfKit`. This module needs an autoload, script-first:

```ini
[autoload]
PerfMonitor="*res://addons/PerfKit/PerfMonitor.cs"
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p PerfKit.demo/addons && ln -s ../../PerfKit PerfKit.demo/addons/PerfKit
cd PerfKit.demo
dotnet new sln -n "PerfKit.demo" -f sln && dotnet sln "PerfKit.demo.sln" add PerfKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 180 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 8/8`, `EXIT=0`.

Headless runs frames as fast as it can, so the captured frame times will be unrealistically small. That is fine — the assertions check that samples accumulate and the statistic is produced, not that the numbers are plausible.

- [ ] **Step 5: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/PerfKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 6: Write the README and commit both repos**

**Porting caveats:**

> A merge of two implementations: the accumulator and 1%-low statistic come from sundering, the CSV schema from UntitledSpaceGame. The 1% low is the statistic that matters for stutter — an average hides exactly the frames players notice. `CsvPath` defaults to empty, so the module writes nothing until a host opts in. The `frame_ms` column is the directly-measured frame delta and is the one to trust; `Performance.TimeProcess` has been observed to diverge from it. snake_case aliases (`start_capture`, `dump_report`, …) are retained so GDScript callers can use the module without a C# binding.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/PerfKit
git init -q && git add -A
git commit -q -m "PerfKit: frame-time telemetry with 1%-low statistic and CSV export"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect PerfKit.demo/* ONLY
git commit -q -m "Wave 1: PerfKit demo project"
```

---

### Task 6: RpcGuardKit — server-authoritative RPC guards and rate limiting

Catalog rank 2, Cost 2. Two singletons to cut. The best implementation is the only one of the three with unit tests.

**Files:**
- Create: `Modules/RpcGuardKit/RpcSecurity.cs`, `Log.cs`, `README.md`
- Create: `Modules/RpcGuardKit.demo/` (full set + `addons/RpcGuardKit` symlink)

**Interfaces:**
- Consumes: the demo layout from Task 1.
- Produces (namespace `RpcGuardKit`):
  - `public static class RpcSecurity` — `RequireServer(Node context, string action)`, `RequireKnownSender(Node context, string action, out long sender)`, `RequireSender(long sender, long expected, string action)`, `RequireState(...)` (signature changes in Step 3), `WithinDistance(Vector3 from, Vector3 to, float maximum, string action, long sender)`, `HasLineOfSight(...)`, `Reject(string action, long sender, string reason)`
  - `public sealed class RpcRateLimiter` — `RpcRateLimiter(Func<long>? nowMs = null)`, `bool Allow(long peerId, string action, int maximum, long windowMs)`, `void Forget(long peerId)`
  - `public sealed class RpcCooldowns` — `RpcCooldowns(Func<long>? nowMs = null)`, `bool TryConsume(long peerId, string action, long cooldownMs)`

- [ ] **Step 1: Write the failing test**

The `RpcRateLimiter` and `RpcCooldowns` constructors take an injectable clock (`Func<long>? nowMs`), which makes their time-dependent behaviour testable without sleeping. Use it. Carry over the cases in `3DMultiplayerTemplate/MultiplayerTemplate.Tests/RpcSecurityTests.cs` — read it and fold in anything this list misses.

Create `Modules/RpcGuardKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using RpcGuardKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;
    private long _now;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        _now = 0;
        var limiter = new RpcRateLimiter(() => _now);

        Check("the first call within a window is allowed",
            limiter.Allow(peerId: 1, action: "shoot", maximum: 3, windowMs: 1000));

        limiter.Allow(1, "shoot", 3, 1000);
        limiter.Allow(1, "shoot", 3, 1000);
        Check("a call over the cap within the window is denied",
            !limiter.Allow(1, "shoot", 3, 1000));

        _now = 1001;
        Check("the window rolls over and allows again",
            limiter.Allow(1, "shoot", 3, 1000));

        _now = 0;
        var perPeer = new RpcRateLimiter(() => _now);
        for (int i = 0; i < 3; i++) perPeer.Allow(1, "shoot", 3, 1000);
        Check("one peer's budget does not consume another's",
            perPeer.Allow(peerId: 2, action: "shoot", maximum: 3, windowMs: 1000));

        var perAction = new RpcRateLimiter(() => _now);
        for (int i = 0; i < 3; i++) perAction.Allow(1, "shoot", 3, 1000);
        Check("one action's budget does not consume another's",
            perAction.Allow(1, "reload", 3, 1000));

        var forgetful = new RpcRateLimiter(() => _now);
        for (int i = 0; i < 3; i++) forgetful.Allow(1, "shoot", 3, 1000);
        forgetful.Forget(1);
        Check("Forget clears a peer's history",
            forgetful.Allow(1, "shoot", 3, 1000));

        _now = 0;
        var cooldowns = new RpcCooldowns(() => _now);
        Check("a fresh cooldown can be consumed",
            cooldowns.TryConsume(1, "dash", 500));
        Check("a cooldown cannot be consumed twice inside its window",
            !cooldowns.TryConsume(1, "dash", 500));
        _now = 501;
        Check("a cooldown can be consumed once it has elapsed",
            cooldowns.TryConsume(1, "dash", 500));

        Check("WithinDistance accepts a point inside the radius",
            RpcSecurity.WithinDistance(Vector3.Zero, new Vector3(1, 0, 0), 2f, "grab", 1));
        Check("WithinDistance rejects a point outside the radius",
            !RpcSecurity.WithinDistance(Vector3.Zero, new Vector3(5, 0, 0), 2f, "grab", 1));

        Check("RequireSender accepts a matching sender",
            RpcSecurity.RequireSender(7, 7, "move"));
        Check("RequireSender rejects a mismatched sender",
            !RpcSecurity.RequireSender(7, 8, "move"));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Thirteen assertions. `RequireServer`, `RequireKnownSender` and `HasLineOfSight` are deliberately not asserted: the first two need a live multiplayer peer and the third needs a physics space with colliders, neither of which belongs in a smoke demo. Say so in the README rather than faking a peer.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/RpcGuardKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out and cut the two singletons**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p RpcGuardKit
cp ../3DMultiplayerTemplate/Scripts/Network/RpcSecurity.cs RpcGuardKit/
sed -i 's/^namespace MultiplayerTemplate\.Network;/namespace RpcGuardKit;/' RpcGuardKit/*.cs
grep -n "\.Instance" RpcGuardKit/RpcSecurity.cs
```

Two hits to cut, per the catalog row:

1. **`SessionManager.Instance` ×1** — inside a `RequireState` overload that reads the current session state. Parameterise it: change the overload to take the current state as an argument rather than fetching it. The caller already knows its own state; a guard library must not know what a "session" is.
2. **`DebugLogger.Instance` ×1** — replace with this module's own `Log` shim (`Log.Warn(...)`), which is exactly what the shim exists for.

After both:

```bash
grep -n "\.Instance" RpcGuardKit/RpcSecurity.cs | grep -v "RpcSecurity" || echo "CLEAN"
```

Expect `CLEAN`. Add `RpcGuardKit/Log.cs` with the tag `[RpcGuardKit] `.

Because `RequireState`'s signature changes, record the before and after in your report — it is the one public API in Wave 1 that does not port 1:1, and consumers need to know.

- [ ] **Step 4: Create the demo project and run the test**

Copy the demo file set, substituting `RpcGuardKit`. **No autoload** — this module is static helpers plus two instantiable classes.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p RpcGuardKit.demo/addons && ln -s ../../RpcGuardKit RpcGuardKit.demo/addons/RpcGuardKit
cd RpcGuardKit.demo
dotnet new sln -n "RpcGuardKit.demo" -f sln && dotnet sln "RpcGuardKit.demo.sln" add RpcGuardKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 22/22`, `EXIT=0`.

- [ ] **Step 5: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/RpcGuardKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 6: Write the README and commit both repos**

**Porting caveats:**

> Composable static predicates — no base class is forced on the caller, which is why this shape was chosen over the two alternatives found in the survey. `RequireState`'s signature differs from the original: the session state is now a parameter rather than fetched from a host singleton. `RpcRateLimiter` and `RpcCooldowns` take an injectable `Func<long> nowMs` clock, which is what makes their windows testable without sleeping; the default uses wall time. `RequireServer` and `RequireKnownSender` need a live multiplayer peer, and `HasLineOfSight` needs a physics space with colliders — none is exercised by the bundled demo, so verify them in your own project. Rate-limit budgets are keyed per (peer, action).

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/RpcGuardKit
git init -q && git add -A
git commit -q -m "RpcGuardKit: server-authoritative RPC guards, rate limiting and cooldowns"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect RpcGuardKit.demo/* ONLY
git commit -q -m "Wave 1: RpcGuardKit demo project"
```

---

### Task 7: PoolKit — object pooling

Catalog rank 8, Cost 2, and the most coupling of Wave 1: a hardcoded `res://` scene path, a duck-typed `Reset()` call, a placeholder factory, and three logger calls. The catalog row is emphatic that this implementation carries two hard-won behaviours a fresh one would not — preserve both.

**Files:**
- Create: `Modules/PoolKit/ObjectPools.cs`, `IPoolable.cs`, `Log.cs`, `README.md`
- Create: `Modules/PoolKit.demo/` (full set + `PooledThing.cs`, `TestPool.cs`, + `addons/PoolKit` symlink)

**Interfaces:**
- Consumes: the demo layout from Task 1.
- Produces (namespace `PoolKit`):
  - `public interface IPoolable` — `void Reset()` (new in this module, replacing the duck-typed call)
  - `public abstract class Pool<T> where T : Node` — `PreWarm()`, `T Acquire()`, `void Release(Node node)`, `protected abstract T _Create()`
  - `public partial class ObjectPools : Node` — `static Instance`, `[Export] bool EnableDebug`, `[Export] int ParticleBudget = 200`, `[Export] int RagdollBudget = 20`, `[Export] PackedScene ParticleScene` (new), `prewarm_all()`, `get_particle()`, `release_particle(Node)`, `get_ragdoll()`, `release_ragdoll(Node)`
  - `public class ParticlePool : Pool<Node>` — `ParticlePool(Node owner, int budget)`

- [ ] **Step 1: Write the failing test**

Three files, because Godot's C# tooling is happiest with one `Node`-derived type per file.

`Modules/PoolKit.demo/PooledThing.cs`:

```csharp
using Godot;
using PoolKit;

public partial class PooledThing : Node2D, IPoolable
{
    public int ResetCount { get; private set; }
    public void Reset() => ResetCount++;
}
```

`Modules/PoolKit.demo/TestPool.cs` — note this is **not** `partial` and not a `Node`: `Pool<T>` is a plain abstract class, so a subclass of it is an ordinary class.

```csharp
using Godot;
using PoolKit;

public class TestPool : Pool<Node>
{
    public TestPool(Node owner, int budget) : base(owner, budget) { }
    protected override Node _Create() => new PooledThing { Name = "Pooled" };
}
```

If `Pool<T>`'s constructor turns out to take a different parameter list, match the real one — `ParticlePool(Node owner, int budget) : base(owner, budget)` in the original is the evidence for this signature, but read it rather than trusting the inference.

`Modules/PoolKit.demo/DemoHarness.cs` — the two hard-won behaviours are the most important assertions here, because they are exactly what a reimplementation would lose:

```csharp
using Godot;
using System.Linq;
using PoolKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        var pool = new TestPool(this, budget: 4);
        pool.PreWarm();

        var first = pool.Acquire();
        Check("Acquire returns a node", first != null);

        // Hard-won behaviour #1: Acquire detaches from the pool owner, so the
        // caller can AddChild without Godot rejecting "node already has a parent".
        Check("an acquired node has no parent, so the caller can reparent it",
            first.GetParent() == null);

        bool addChildThrew = false;
        try { AddChild(first); }
        catch { addChildThrew = true; }
        Check("the caller can AddChild an acquired node without error", !addChildThrew);

        RemoveChild(first);
        pool.Release(first);

        // Hard-won behaviour #2: Release hides the node, or released sprites
        // freeze on-screen at their last position.
        Check("a released node is hidden",
            first is CanvasItem ci && !ci.Visible);

        Check("Release calls Reset via the IPoolable interface",
            first is PooledThing pt && pt.ResetCount == 1);

        var reused = pool.Acquire();
        Check("a released node is handed back out again", reused == first);
        pool.Release(reused);

        var taken = Enumerable.Range(0, 4).Select(_ => pool.Acquire()).ToList();
        Check("the pool serves its whole budget", taken.All(n => n != null));
        Check("the pool still serves past its budget rather than returning null",
            pool.Acquire() != null);
        foreach (var n in taken) pool.Release(n);

        Check("the autoload singleton resolves", ObjectPools.Instance != null);
        Check("ParticleScene is an export, not a hardcoded path",
            ObjectPools.Instance.ParticleScene == null);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Ten assertions. The last one fails if the module still calls `ResourceLoader.Load<PackedScene>("res://Prefabs/Effects/PoolParticle.tscn")` — an unset `[Export]` is null, a hardcoded load is not.

On "serves past its budget": read `Acquire()` before trusting that expectation. If the pool deliberately returns null when exhausted, invert the assertion to match the real contract and note it — either behaviour is defensible, but the README must say which.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/PoolKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out and cut all four couplings**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p PoolKit
cp ../sundering/Autoload/ObjectPools.cs PoolKit/
sed -i 's/^namespace Sundering\.Autoload;/namespace PoolKit;/' PoolKit/*.cs
git -C ../sundering status --porcelain | wc -l   # host unchanged
```

Then, in order:

1. **Create `PoolKit/IPoolable.cs`** and replace the duck-typed `Reset()`:

```csharp
namespace PoolKit;

/// <summary>
/// Implemented by pooled types so <see cref="Pool{T}"/> can reset them on release.
/// Replaces the duck-typed HasMethod("Reset") / Call("Reset") the original used —
/// an interface is checkable at compile time and costs no reflection at runtime.
/// </summary>
public interface IPoolable
{
    void Reset();
}
```

In `Release()`, replace the `HasMethod("Reset")` + `Call("Reset")` pair (around lines 154-156 of the original) with `if (node is IPoolable poolable) poolable.Reset();`.

2. **Replace the hardcoded scene load.** The `ResourceLoader.Load<PackedScene>("res://Prefabs/Effects/PoolParticle.tscn")` around line 193 becomes an export on `ObjectPools`:

```csharp
    /// <summary>Scene the particle pool instantiates. Must be set by the host project.</summary>
    [Export] public PackedScene? ParticleScene { get; set; }
```

`ParticlePool` takes the `PackedScene` as a constructor argument rather than loading one. If `ParticleScene` is null when the particle pool is built, log a warning through the module's own `Log` shim and skip building that pool — a module must not crash a host that has not configured an optional feature.

3. **Replace the three `DebugLogger` calls** (`RegisterModule`, `Info`, `Warn`) with this module's own `Log` shim. Drop `RegisterModule` entirely — per-module debug registration is `DebugLogKit`'s concern and depending on it would violate the zero-dependency rule.

4. **`RagdollPool._Create()` is a placeholder** returning `new Node()` (around lines 210-213). It is not a working feature. Delete `RagdollPool`, `RagdollBudget`, `get_ragdoll()` and `release_ragdoll()` rather than shipping a stub that looks functional. Note the removal in the README so anyone porting from sundering knows why it is missing. If you judge it should stay, report that rather than shipping it silently — but the spec's YAGNI rule and "no placeholders" both point at deletion.

Then verify:

```bash
grep -n 'res://\|DebugLogger\|HasMethod' PoolKit/*.cs || echo "CLEAN"
```

Expect `CLEAN`. Add `PoolKit/Log.cs` with the tag `[PoolKit] `.

- [ ] **Step 4: Create the demo project and run the test**

Copy the demo file set, substituting `PoolKit`. This module needs an autoload, script-first:

```ini
[autoload]
ObjectPools="*res://addons/PoolKit/ObjectPools.cs"
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p PoolKit.demo/addons && ln -s ../../PoolKit PoolKit.demo/addons/PoolKit
cd PoolKit.demo
dotnet new sln -n "PoolKit.demo" -f sln && dotnet sln "PoolKit.demo.sln" add PoolKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 11/11`, `EXIT=0`. (Grew to 11 in the Wave 1 final fix round, which added a double-release-guard assertion — see F-8 in the fix report.)

- [ ] **Step 5: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/PoolKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 6: Write the README and commit both repos**

**Porting caveats:**

> Two behaviours here were found by playtesting and are documented inline with the dates that found them — do not "simplify" them away. `Acquire()` detaches the node from the pool owner before returning it, without which Godot rejects the caller's `AddChild` with "node already has a parent". `Release()` sets `Visible = false`, without which released sprites freeze on-screen at their last position. Pooled types implement `IPoolable`, replacing the original's duck-typed `HasMethod("Reset")` call. `ParticleScene` is an `[Export]` the host must set; the particle pool is skipped with a warning if it is null. sundering's `RagdollPool` was **not** ported — its `_Create()` was a placeholder returning a bare `Node`, so it never worked.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/PoolKit
git init -q && git add -A
git commit -q -m "PoolKit: Node pooling with IPoolable reset and configurable scenes"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect PoolKit.demo/* ONLY
git commit -q -m "Wave 1: PoolKit demo project"
```

- [ ] **Step 7: Verify Wave 1 as a whole**

All seven modules exist now. Run every gate in the library — Wave 0's five and Wave 1's seven:

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
for m in InputRemapKit SettingsKit TransitionKit DevConsoleKit DebugLogKit \
         SmokeKit RngKit NetClockKit CrashKit PerfKit RpcGuardKit PoolKit; do
  printf '%-16s ' "$m"
  ( cd "$m.demo" && timeout 300 godot --headless --path . -- --smoke >/dev/null 2>&1 \
      && echo "smoke OK" || echo "smoke FAIL" )
done
```

Expected: twelve `smoke OK` lines. A `FAIL` in one of Wave 0's five is a regression in already-reviewed work — report it, do not fix it; the controller decides.

Then confirm the zero-dependency promise still holds across the whole library, which is the check the Wave 0 final review used and the strongest evidence available:

```bash
cd /tmp/claude-1000/-data-fast-Projects-Tech-Games-Godot-Modules/*/scratchpad 2>/dev/null || cd /tmp
rm -rf zerodep && mkdir -p zerodep/src && cd zerodep
for m in /data/fast/Projects/Tech/Games/Godot/Modules/*Kit; do
  # Each module into its own subdirectory: eight of the twelve modules ship a
  # Log.cs, so a flat copy silently overwrites seven of them and produces
  # dozens of spurious CS0103 errors for symbols that "vanished".
  name=$(basename "$m")
  mkdir -p "src/$name"
  cp "$m"/*.cs "src/$name/" 2>/dev/null
done
cat > zerodep.csproj <<'EOF'
<Project Sdk="Godot.NET.Sdk/4.6.0">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
  </PropertyGroup>
</Project>
EOF
dotnet build 2>&1 | tail -5
```

Expected: `Build succeeded. 0 Error(s)`. Every module compiling together in one assembly proves none reaches outside `Godot`/`System`, and that the per-module `Log` shims do not collide because each sits in its own namespace. Warnings about duplicate assembly attributes are acceptable; errors are not.

---

## Out of scope for this plan

- The remaining 28 catalog entries. They get their own waves.
- **A repo-level batch runner.** Now that `SmokeKit` exists, `BatchSmokeHost` could run every module's harness in one Godot boot instead of twelve, which is the payoff its catalog row describes. Worth doing — but it is a tool for this library rather than a module, and it should be built once Wave 1's twelve gates are green rather than alongside them.
- Migrating host projects onto any Wave 1 module. Extraction copies; hosts are never modified.
- The five Wave 0 modules' GitHub repo renames, which are blocked on a human decision (see `docs/superpowers/open-items-2026-08-15.md`).
- The hardcoded secrets in Astracide (same document). `CrashKit` comes from Astracide but touches neither affected file.
