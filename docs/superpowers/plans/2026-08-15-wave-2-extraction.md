# Wave 2 Extraction Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Extend `InputRemapKit` with device tracking, and extract six more portable modules — the remaining C# entries in the catalog's Cost 1–2 tier, ending with `Content registry`, the highest-priority unextracted row.

**Architecture:** Same cycle proven twice. Each module is copied (never cut) out of its host project into `Modules/<Name>Kit/`, stripped of the couplings its catalog row names, brought up to the spec's module contract, and paired with a `<Name>Kit.demo/` Godot project whose `DemoHarness.cs` asserts against the public API and exits 0/1 under `--smoke`. Task 1 is the exception: it **modifies an existing Wave 0 module** rather than creating a new one.

**Tech Stack:** Godot 4.6 mono (`godot` → `4.6.stable.mono`), .NET SDK 10.0.110, C#.

**Spec:** `docs/superpowers/specs/2026-08-15-portable-systems-library-design.md`
**Catalog:** `CATALOG.md` — each task corresponds to one row, which carries the coupling list this plan works from.
**Open items:** `docs/superpowers/open-items-wave-1.md` — four design decisions still with the human. None blocks this wave.

## Global Constraints

- **Zero runtime dependencies.** No module may reference another module, a host project type, or an external addon. Each carries its own `Log.cs` `GD.Print` shim — **or omits it when nothing in the module calls it**, recorded in the README's file table. Four Wave 1 modules omitted it legitimately.
- **One PascalCase name ending in `Kit`** per module, used identically for folder, namespace, and install directory.
- **No hardcoded `res://` paths to project content, and no hardcoded `user://` paths.** Targets and output paths arrive as parameters or `[Export]`s.
- **Script-first autoloads.** Ship a `.tscn` only where there is genuine node structure. `ScreenshotKit` is this wave's one legitimate exception (a `CanvasLayer` with a typed `node_paths` `[Export]`).
- **Copy out, never cut out.** Host projects are NEVER modified. Nothing outside `/data/fast/Projects/Tech/Games/Godot/Modules/` is written. Expected dirty baselines: `sundering` 0, `3DMultiplayerTemplate` 0, `TerryLingers` 0, `OlderProjects/UntitledSpaceGame` 3 (pre-existing `.godot/` cache), `Astracide` 5 (pre-existing unrelated tooling).
- **Godot 4.6**, `config/features=PackedStringArray("4.6", "C#", "Forward Plus")` in every demo `project.godot`.
- **A module is done only when** its headless smoke harness exits 0 **and** its headless export succeeds, with actual command output shown.
- **Build output must be clean.** A module that emits compiler warnings puts a wart in every consuming project's build the consumer cannot fix. If you hit `CS8632`, the remedy that worked twice is a scoped `#nullable enable` / `#nullable restore` pair around **just** the offending declaration — never a file-wide enable. **Verify with `dotnet build -t:Rebuild`**; an incremental build hides warnings.
- **`net8.0`** under the .NET 10.0.110 SDK. No `TargetFramework` change.
- **`project/assembly_name` and the `.csproj` filename must be byte-identical.** A mismatch fails to instantiate *every* C# script with a misleading "class could not be found" error, and the smoke run hangs rather than failing.
- **MSBuild's compile glob cannot enumerate into a symlinked directory.** Glob the module's real path and transform item identities back onto the symlinked path. Every existing demo's `.csproj` shows the pattern and all twelve are byte-identical modulo the name.
- **Each demo needs its own `.sln`.** `dotnet new sln -n "<Name>Kit.demo" -f sln` (the `-f sln` matters — dotnet 10 defaults to `.slnx`, which Godot's exporter rejects), `dotnet sln add`, then hand-fix the six `Release|*` lines `dotnet sln add` wrongly maps to `Debug|Any CPU`.
- **Run `dotnet build` BEFORE `godot --headless --path . --import`.**
- **New modules: `git init` is correct.** Tasks 2–7 create new repos. **Task 1 does not** — `InputRemapKit` already exists with a GitHub remote and prior commits. **Do NOT push anything**, in any task.

### The trap that bit two Wave 1 modules — applies to Tasks 5 and 6

Godot 4.6 auto-attaches an `OfflineMultiplayerPeer` to every `SceneTree`, so **`Multiplayer.HasMultiplayerPeer()` and `Multiplayer.IsServer()` both return `true` with no peer connected.** In Wave 1 this made `NetClockKit` report itself synchronized offline, and made `RpcGuardKit`'s `RequireServer` — a server-authority guard — silently pass in a single-player build.

The exclusion both use:

```csharp
Multiplayer.MultiplayerPeer is not null and not OfflineMultiplayerPeer
```

`ChatKit` and `ConnQualityKit` both touch multiplayer. **Check rather than assume**, and if the trap applies, fix it and add a covering assertion. If it does not apply, say why in your report.

### The other trap: "depend on the module we already built" is forbidden

Two tasks in this wave have a coupling that points at a module the library already ships:

- `ConnQualityKit` reads `NetworkClock.Instance.ProbeSent` / `.SampleReceived`. `NetClockKit` exists — **do not depend on it.** Define an `IProbeSource` seam the host wires up.
- `ChatKit` reads `LocalInputContext.Instance`. That type is `CursorKit`'s own source (Task 2) — **do not depend on `CursorKit` either.** Define an interface.

The spec's coupling rule is *flat and zero-dependency*: the answer to a shared concern is a seam or a duplicate, never an inter-module reference. This is the same rule that gives every module its own `Log.cs`, and the same mistake the Wave 1 catalog made and had corrected.

## Wave 2 scope and order

Ordered by ascending risk, so the cycle re-proves itself on cheap work before the hard rows.

| # | Module | Catalog row | Rank | Cost | Source of best impl |
|---|---|---|---|---|---|
| 1 | `InputRemapKit` (**extend**) | Input device tracker | 14 | 1 | sundering |
| 2 | `CursorKit` | Cursor / input-mode ownership stack | 10 | 2 | TerryLingers |
| 3 | `ScreenshotKit` | Screenshot capture | 25 | 2 | sundering |
| 4 | `BuildIdKit` | Build identity, protocol handshake and build overlay | 9 | 2 | sundering |
| 5 | `ConnQualityKit` | Connection quality monitor | 26 | 2 | 3DMultiplayerTemplate |
| 6 | `ChatKit` | Text chat | 11 | 2 | 3DMultiplayerTemplate |
| 7 | `RegistryKit` | Content registry | 3 | 2 (behaves like 3) | sundering |

**Deferred to a later wave:** `Weather & day/night cycle` and `WFC GridMap level generator`, both Cost 2 (1 + 1 GD port). Hand-porting GDScript to C# is different work from extracting C#, and mixing them into a seven-task wave would blur the review signal. They are the only Cost 1–2 rows left after this.

## File Structure

Tasks 2–7 produce the standard layout, identical to all twelve existing modules:

| Path | Responsibility |
|---|---|
| `Modules/<Name>Kit/` | Its own new git repo. Addon content only. |
| `Modules/<Name>Kit.demo/` | `project.godot`, `<Name>Kit.demo.csproj`, `<Name>Kit.demo.sln`, `Demo.tscn`, `DemoHarness.cs`, `export_presets.cfg`, `addons/<Name>Kit` symlink |

Copy the demo shape from `Modules/PoolKit.demo/` — it is the most recently reviewed, and registers a script-first autoload as most of this wave does.

Task 1 produces no new demo; it extends `Modules/InputRemapKit/` and adds assertions to the existing `Modules/InputRemapKit.demo/DemoHarness.cs`.

---

### Task 1: Extend InputRemapKit with the input device tracker

The only task in three waves that **modifies an already-shipped, already-reviewed module**. Cost 1, zero couplings to cut. The catalog's own judgment note argues this belongs beside rebinding rather than in a thirteenth repo, and the human agreed.

**Files:**
- Create: `Modules/InputRemapKit/InputDeviceTracker.cs`
- Modify: `Modules/InputRemapKit/README.md`
- Modify: `Modules/InputRemapKit.demo/project.godot` (second autoload)
- Modify: `Modules/InputRemapKit.demo/DemoHarness.cs` (new assertions)

**Interfaces:**
- Consumes: nothing.
- Produces (namespace `InputRemapKit`, joining `InputRemapManager`):
  - `public enum ActiveInputDevice { KeyboardMouse = 0, Gamepad = 1 }`
  - `public partial class InputDeviceTracker : Node` — `static InputDeviceTracker? Instance`, `ActiveInputDevice ActiveDevice { get; private set; }`, `[Signal] void DeviceChangedEventHandler(int device)`

- [ ] **Step 1: Copy the source out and rename the namespace**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../sundering status --porcelain | wc -l    # expect 0, record it
cp ../sundering/Autoload/InputDeviceTracker.cs InputRemapKit/
sed -i 's/^namespace Sundering\.Autoload;/namespace InputRemapKit;/' InputRemapKit/InputDeviceTracker.cs
grep -n "Sundering" InputRemapKit/InputDeviceTracker.cs || echo "CLEAN"
git -C ../sundering status --porcelain | wc -l    # expect 0 again
```

The catalog records this file as having **no couplings** — `using Godot;` only, no `.Instance` references to host types, no `res://`, no autoload lookups. Verify that holds:

```bash
grep -n '\.Instance\|res://\|GetNode(' InputRemapKit/InputDeviceTracker.cs
```

The only `.Instance` hit should be its own `InputDeviceTracker.Instance`. Anything else is a finding — report it rather than cutting silently, because the catalog would then be wrong.

`InputRemapKit` already ships a `Log.cs`. If `InputDeviceTracker` logs, route it through that shim; if it does not, leave it alone.

- [ ] **Step 2: Register the second autoload**

In `Modules/InputRemapKit.demo/project.godot`, add to the existing `[autoload]` section (do not replace the existing entry):

```ini
InputDeviceTracker="*res://addons/InputRemapKit/InputDeviceTracker.cs"
```

- [ ] **Step 3: Add the failing assertions**

`Modules/InputRemapKit.demo/DemoHarness.cs` currently makes 7 assertions and reports `SMOKE-SUMMARY: 7/7`. Add these four inside `_Ready()`, after the existing `InputRemapManager` block and before the `SMOKE-SUMMARY` print:

```csharp
        var tracker = InputDeviceTracker.Instance;

        Check("device tracker autoload resolves", tracker != null);
        if (tracker != null)
        {
            Check("defaults to keyboard/mouse",
                tracker.ActiveDevice == ActiveInputDevice.KeyboardMouse);

            bool sawDeviceChange = false;
            tracker.DeviceChanged += _ => sawDeviceChange = true;

            var pad = new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = true };
            Input.ParseInputEvent(pad);

            Check("a gamepad event switches the active device",
                tracker.ActiveDevice == ActiveInputDevice.Gamepad);
            Check("switching devices emits DeviceChanged", sawDeviceChange);
        }
```

Expected total becomes **11**.

`Input.ParseInputEvent` feeds a synthetic event through the same path a real one takes, which is what makes this a real test rather than a direct property poke. If the tracker reads device state some other way and the synthetic event does not reach it, read `_Input` and drive it the way it actually listens — do not weaken the assertion to a property assignment.

- [ ] **Step 4: Run it and verify it fails, then passes**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/InputRemapKit.demo
dotnet build 2>&1 | tail -3
```

Before Step 1's file exists the build fails on `InputDeviceTracker`; after it, build and run:

```bash
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 11/11`, `EXIT=0`.

- [ ] **Step 5: Export gate and clean-build check**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/InputRemapKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`, and zero warnings. `InputRemapKit` built clean before this task; keep it that way.

- [ ] **Step 6: Update the README**

Add `InputDeviceTracker.cs` to the file table. Add a short section covering the new autoload registration line and the `DeviceChanged` signal with real code. Extend **Porting caveats** with: *"Ships two autoloads — `InputRemapManager` for rebinding and `InputDeviceTracker` for last-used-device. They are independent; register either or both. `DeviceChanged` passes the device as an `int` because Godot signals cannot carry a C# enum — cast to `ActiveInputDevice` at the receiving end."*

Verify that last claim against the source before writing it; if the signal carries something else, describe what it actually carries.

- [ ] **Step 7: Commit both repos**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/InputRemapKit
git add -A   # repo already exists with a GitHub remote — do NOT git init
git commit -q -m "InputRemapKit: add InputDeviceTracker for last-used-device detection"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect InputRemapKit.demo/* ONLY
git commit -q -m "Wave 2: InputRemapKit demo covers the device tracker"
```

---

### Task 2: CursorKit — cursor / input-mode ownership stack

Catalog rank 10, Cost 2. Two couplings. The row is emphatic that the *stack ordering* is the property that matters — when the ESC menu opens over a card panel over the game, whoever is on top wins, and pop restores the one beneath.

**Files:**
- Create: `Modules/CursorKit/InputModeManager.cs`, `Log.cs`, `README.md`
- Create: `Modules/CursorKit.demo/` (full set + `addons/CursorKit` symlink)

**Interfaces:**
- Consumes: the demo layout from `PoolKit.demo`.
- Produces (namespace `CursorKit`):
  - `public enum InputMode` — the mode values from the source; read them, do not invent them
  - `public partial class InputModeManager : Node` — `static Instance`, `InputMode CurrentMode`, `Push(InputMode)`, `Pop()`, `RegisterOverlay()`, `UnregisterOverlay()`, `[Signal] void ModeChangedEventHandler(int newMode)`

- [ ] **Step 1: Write the failing test**

Create `Modules/CursorKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using CursorKit;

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
        var m = InputModeManager.Instance;

        Check("autoload singleton resolves", m != null);
        if (m != null)
        {
            InputMode baseline = m.CurrentMode;

            int changes = 0;
            m.ModeChanged += _ => changes++;

            m.Push(InputMode.Captured);
            Check("push makes the pushed mode current",
                m.CurrentMode == InputMode.Captured);
            Check("push emits ModeChanged", changes == 1);

            m.Push(InputMode.Visible);
            Check("a second push wins over the first",
                m.CurrentMode == InputMode.Visible);

            m.Pop();
            Check("pop restores the mode beneath, not the baseline",
                m.CurrentMode == InputMode.Captured);

            m.Pop();
            Check("popping the last entry returns to the baseline",
                m.CurrentMode == baseline);

            int beforeStray = changes;
            m.Pop();
            Check("popping an empty stack is safe and changes nothing",
                m.CurrentMode == baseline && changes == beforeStray);

            bool overlayThrew = false;
            try { m.RegisterOverlay(); m.UnregisterOverlay(); }
            catch (System.Exception e) { overlayThrew = true; GD.Print($"  threw: {e.Message}"); }
            Check("overlay register/unregister round-trips without throwing", !overlayThrew);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Eight assertions. **Two things to resolve by reading the source before trusting this harness:**

1. **The `InputMode` enum's actual member names.** `Captured` and `Visible` are inferred from the row's description and `CurrentMode`'s fallback (`InputMode.Visible`). Read `TerryLingers/scripts/managers/InputModeManager.cs:177` for the real list and use it. Do not add members to the enum to satisfy the test.
2. **The last assertion is the weakest and should be strengthened if it can be.** As written it only proves the overlay pair does not throw. Read what `RegisterOverlay`/`UnregisterOverlay` actually do — if they affect `CurrentMode`, `Input.MouseMode`, or an observable count, assert on *that* instead and delete the try/catch. Fall back to assert-no-throw only if they genuinely expose nothing.

Also read whether `Pop()` on an empty stack is guarded in the source. If it throws or underflows, that is a **real portability defect** — a module whose cleanup path can throw during teardown is dangerous. Fix it in the module and report it.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/CursorKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out and cut the two couplings**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../TerryLingers status --porcelain | wc -l   # record before
mkdir -p CursorKit
cp ../TerryLingers/scripts/managers/InputModeManager.cs CursorKit/
git -C ../TerryLingers status --porcelain | wc -l   # expect unchanged
```

Add `namespace CursorKit;` (read the original first — if it already declares a namespace, rewrite it rather than adding a second).

Per the catalog row, the only couplings are **`DebugLogger.Instance` ×2**. Replace both with this module's own `Log` shim (create `CursorKit/Log.cs` matching `PoolKit/Log.cs` with the tag `[CursorKit] `). Then:

```bash
grep -n '\.Instance\|res://\|DebugLogger' CursorKit/*.cs
```

Every remaining `.Instance` must be `InputModeManager.Instance` itself.

- [ ] **Step 4: Create the demo project and run the test**

Copy `PoolKit.demo`'s file set, substituting `CursorKit`. Script-first autoload:

```ini
[autoload]
InputModeManager="*res://addons/CursorKit/InputModeManager.cs"
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p CursorKit.demo/addons && ln -s ../../CursorKit CursorKit.demo/addons/CursorKit
cd CursorKit.demo
dotnet new sln -n "CursorKit.demo" -f sln && dotnet sln "CursorKit.demo.sln" add CursorKit.demo.csproj
# hand-fix the six Release|* lines to Release|Any CPU
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 8/8`, `EXIT=0` — or your corrected total if the enum names or the last assertion changed the count. Report the number either way.

The manager sets `Input.MouseMode`. Headless has no window; if that throws rather than being a no-op, guard it and report — a module that cannot be constructed headless cannot be smoke-tested by anyone.

- [ ] **Step 5: Export gate**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/CursorKitDemo.x86_64; echo "EXIT=$?"
```

- [ ] **Step 6: README and commit**

**Porting caveats:** *"A push/pop stack — the top entry wins, and every overlay must `Push` on `_Ready` and `Pop` on exit or the stack desyncs and the cursor gets stuck. That discipline is the module's whole contract; the class doc names it. Sets `Input.MouseMode` directly, so a host that also sets it will fight this module. `ModeChanged` passes an `int` because Godot signals cannot carry a C# enum."*

Verify the enum/int claim against the source before writing it.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/CursorKit
git init -q && git add -A
git commit -q -m "CursorKit: push/pop input-mode ownership stack for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect CursorKit.demo/* ONLY
git commit -q -m "Wave 2: CursorKit demo project"
```

---

### Task 3: ScreenshotKit — screenshot capture with toast

Catalog rank 25, Cost 2. This wave's one module that legitimately ships a `.tscn`: a `CanvasLayer` with a typed `node_paths` `[Export]` for the toast `Label`, which is genuine node structure per the spec.

**Files:**
- Create: `Modules/ScreenshotKit/ScreenshotManager.cs`, `screenshot_manager.tscn`, `Log.cs`, `README.md`
- Create: `Modules/ScreenshotKit.demo/` (full set + `addons/ScreenshotKit` symlink)

**Interfaces:**
- Consumes: the demo layout from `PoolKit.demo`.
- Produces (namespace `ScreenshotKit`): `public partial class ScreenshotManager : CanvasLayer` with `[Export] internal Label? _toastLabel`, plus the output-path and input-action configuration added in Step 3.

- [ ] **Step 1: Write the failing test**

Create `Modules/ScreenshotKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using ScreenshotKit;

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
        var s = ScreenshotManager.Instance;

        Check("autoload singleton resolves", s != null);
        if (s != null)
        {
            string dir = "user://screenshotkit_demo/";
            s.OutputDirectory = dir;

            Check("the toast label was wired through node_paths",
                s.ToastLabel != null);

            Check("the toast starts hidden",
                s.ToastLabel != null && !s.ToastLabel.Visible);

            // Wait a frame before capturing, matching realistic usage (call sites triggered
            // from _Input fire after the tree is already running). FramePostDraw never fires
            // on a headless build, so the harness waits on SceneTree.ProcessFrame instead.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            string path = s.CaptureNow();

            Check("CaptureNow returns a path under the configured directory",
                path != null && path.StartsWith(dir));
            Check("the file exists on disk", path != null && FileAccess.FileExists(path));
            Check("the module wrote nothing to the hardcoded default",
                !DirAccess.DirExistsAbsolute("user://screenshots/"));

            string second = s.CaptureNow();
            Check("a second capture does not overwrite the first",
                second != path && FileAccess.FileExists(path));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Seven assertions. The `user://screenshots/` check is the coupling-cut proof — that is the source's hardcoded path and it must not appear in the module.

**If `user://screenshots/` already exists on this machine** from a prior sundering run, that assertion misfires. Check first; if it exists, assert instead that no *new* file appeared in it, and say which form you used.

**Headless has no rendering.** If `CaptureNow()` cannot produce an image without a real viewport, say so plainly and adapt: assert what *is* observable headless (the path is computed under the configured directory, the directory is created, the toast state machine behaves) and state in the report and README that image content is not covered by the gate. Do **not** fake a texture to make an assertion pass.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/ScreenshotKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out, cut couplings, add the configuration surface**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../sundering status --porcelain | wc -l   # record before
mkdir -p ScreenshotKit
cp ../sundering/Autoload/ScreenshotManager/*.cs ../sundering/Autoload/ScreenshotManager/*.tscn ScreenshotKit/
sed -i 's/^namespace Sundering\.Autoload;/namespace ScreenshotKit;/' ScreenshotKit/*.cs
sed -i 's|res://Autoload/ScreenshotManager/|res://addons/ScreenshotKit/|g' ScreenshotKit/*.tscn
git -C ../sundering status --porcelain | wc -l   # expect unchanged
```

(Adjust the `.tscn` `sed` to whatever path the file actually contains — read it first.)

Three changes:

1. **Cut `DebugLogger.RegisterModule/Info` ×2** — replace with this module's own `Log` shim (`ScreenshotKit/Log.cs`, tag `[ScreenshotKit] `). Drop `RegisterModule` entirely; per-module debug registration belongs to `DebugLogKit` and depending on it would violate zero-dependency.
2. **Parameterise the output directory.** Replace the hardcoded `user://screenshots/` with:

```csharp
    /// <summary>Directory screenshots are written to. Must end with '/'.</summary>
    [Export] public string OutputDirectory { get; set; } = "user://screenshots/";
```

Every write site goes through it.

3. **Expose what the harness needs.** The toast label is `[Export] internal Label? _toastLabel`; add a public read-only accessor (`public Label? ToastLabel => _toastLabel;`) and a public `public string CaptureNow()` that performs a capture and returns the path written. If a capture method already exists with a different name or return type, use the real one and adjust the harness — do not add a duplicate.

The row notes the module **requires an InputMap action named `screenshot`**. That is a host responsibility; document it, and define the action in the demo's `project.godot` so the module's `_Input` path is exercised rather than dead.

Preserve two behaviours the row calls out, both deliberate: the capture is taken *before* the toast is shown so the toast is never in the shot, and a monotonic generation token means a second screenshot restarts the hide countdown rather than the first timer hiding the second toast early. Do not simplify either away.

- [ ] **Step 4: Create the demo project and run the test**

Copy `PoolKit.demo`'s file set, substituting `ScreenshotKit`. This module's autoload is the **scene**, because it has real node structure:

```ini
[autoload]
ScreenshotManager="*res://addons/ScreenshotKit/screenshot_manager.tscn"

[input]
screenshot={
"deadzone": 0.2,
"events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":0,"physical_keycode":4194342,"key_label":0,"unicode":0,"location":0,"echo":false,"script":null)
]
}
```

`physical_keycode` 4194342 is F12.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p ScreenshotKit.demo/addons && ln -s ../../ScreenshotKit ScreenshotKit.demo/addons/ScreenshotKit
cd ScreenshotKit.demo
dotnet new sln -n "ScreenshotKit.demo" -f sln && dotnet sln "ScreenshotKit.demo.sln" add ScreenshotKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 180 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Report the final assertion total, which may differ from 7 if headless rendering forced an adaptation.

- [ ] **Step 5: Export gate**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/ScreenshotKitDemo.x86_64; echo "EXIT=$?"
```

Confirm `screenshot_manager.tscn` was packed.

- [ ] **Step 6: README and commit**

**Porting caveats:** *"Ships a `.tscn` because the toast `Label` is wired as a typed `node_paths` `[Export]`, so this module must be installed at `res://addons/ScreenshotKit/` exactly. Requires an InputMap action named `screenshot`. Writes to `OutputDirectory` (default `user://screenshots/`). The capture is taken before the toast is shown so the toast never appears in the shot, and a generation token means a second capture restarts the hide countdown rather than the first timer hiding the second toast early — both are deliberate. Image capture needs a real viewport; the bundled gate cannot verify image content headless."*

Adjust that last sentence to match what you actually found.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/ScreenshotKit
git init -q && git add -A
git commit -q -m "ScreenshotKit: F12 screenshot capture with non-intrusive toast"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect ScreenshotKit.demo/* ONLY
git commit -q -m "Wave 2: ScreenshotKit demo project"
```

---

### Task 4: BuildIdKit — build identity and protocol handshake

Catalog rank 9, Cost 2. Unusual: the code has **no couplings**, but the extraction must carry an **MSBuild target** that stamps the git hash at compile time. That build-system integration is the only non-trivial part, and no other module in the library has one.

The row records the motivating bug, which is worth understanding before you touch it: Godot 4 dispatches RPCs by a class's `[Rpc]` method table, so two builds from different commits silently misroute or drop that class's RPCs. It cost a playtest ghost — "grenades never detonate", 2026-07-15. A hand-incremented `ProtocolVersion int` (3DMPT's approach) relies on remembering to bump it; the git hash cannot be forgotten.

**Files:**
- Create: `Modules/BuildIdKit/BuildInfo.cs`, `BuildIdKit.targets`, `Log.cs` (only if something logs), `README.md`
- Create: `Modules/BuildIdKit.demo/` (full set + `addons/BuildIdKit` symlink)

**Interfaces:**
- Consumes: the demo layout from `PoolKit.demo`.
- Produces (namespace `BuildIdKit`):
  - `public static class BuildInfo` — `Version`, `Hash`, `ShortHash`, `BuildTime`, `BuildId`, `BuildDetail` (all `string` properties), `CompatKey(string buildId)`, `Shorten(string buildId)`

- [ ] **Step 1: Write the failing test**

Create `Modules/BuildIdKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using BuildIdKit;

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
        GD.Print($"  BuildId = {BuildInfo.BuildId}");
        GD.Print($"  Detail  = {BuildInfo.BuildDetail}");

        Check("Version is non-empty", !string.IsNullOrWhiteSpace(BuildInfo.Version));
        Check("Hash is non-empty", !string.IsNullOrWhiteSpace(BuildInfo.Hash));

        Check("BuildId is Version+Hash",
            BuildInfo.BuildId == $"{BuildInfo.Version}+{BuildInfo.Hash}");

        Check("ShortHash is a prefix of Hash",
            BuildInfo.Hash.StartsWith(BuildInfo.ShortHash));
        Check("ShortHash is at most 8 characters",
            BuildInfo.ShortHash.Length <= 8);

        Check("two identical build ids share a compat key",
            BuildInfo.CompatKey("1.0+abc123") == BuildInfo.CompatKey("1.0+abc123"));
        Check("two different commits do NOT share a compat key",
            BuildInfo.CompatKey("1.0+abc123") != BuildInfo.CompatKey("1.0+def456"));

        Check("Shorten produces something shorter than the full id",
            BuildInfo.Shorten("1.0+abcdef0123456789").Length
                < "1.0+abcdef0123456789".Length);

        Check("BuildDetail is non-empty",
            !string.IsNullOrWhiteSpace(BuildInfo.BuildDetail));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Nine assertions. The compat-key pair is the load-bearing one — it is the whole point of the module, and it would fail if `CompatKey` ignored the hash.

**Read `CompatKey`'s real semantics before trusting those two assertions.** If it deliberately treats some builds as compatible across hashes (e.g. only the version matters for a given release channel), the second assertion is wrong about the module rather than the module being wrong. Fix the assertion, and say so.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/BuildIdKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out and carry the MSBuild target**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../sundering status --porcelain | wc -l   # record before
mkdir -p BuildIdKit
cp ../sundering/Scripts/Multiplayer/BuildInfo.cs BuildIdKit/
sed -i 's/^namespace Sundering\.Multiplayer;/namespace BuildIdKit;/' BuildIdKit/BuildInfo.cs
git -C ../sundering status --porcelain | wc -l   # expect unchanged
```

`BuildInfo` reads `ProjectSettings` `application/config/version` plus a generated `GitBuildStamp.Hash`. **Find the `EmbedGitBuildId` MSBuild target in sundering's `.csproj`** and port it into a standalone `BuildIdKit/BuildIdKit.targets` file that a consumer imports with one line:

```xml
<Import Project="addons/BuildIdKit/BuildIdKit.targets" />
```

The target must generate the `GitBuildStamp` source file before compile. Requirements:

- **It must not fail the build outside a git repo.** A consumer might build from a source tarball or a CI export with no `.git`. Fall back to a placeholder hash and keep going — a build system that breaks when git is absent is worse than an unknown hash. Verify this by testing it.
- Generate into `obj/` (intermediate output), not into the module folder — a build must not dirty the source tree.
- Keep the `-dirty` suffix behaviour if the original has it; an uncommitted working tree producing a clean-looking build id is exactly the failure mode this module exists to prevent.

**Do not port `BuildOverlay`.** The row lists its couplings — `using Sundering.Autoload`, `using Sundering.Multiplayer`, an F3 toggle and a `CanvasLayer` autoload — and it is game UI rather than build identity. Note the exclusion in the README so anyone porting from sundering knows why it is absent. If you judge it should be included, report that rather than adding it.

- [ ] **Step 4: Create the demo project and run the test**

Copy `PoolKit.demo`'s file set, substituting `BuildIdKit`. **No autoload** — `BuildInfo` is a static class. The demo's `.csproj` must import the targets file, which is what proves the MSBuild half actually works:

```xml
  <Import Project="addons/BuildIdKit/BuildIdKit.targets" />
```

Set a real version so `Version` is not empty:

```ini
[application]
config/version="0.1.0"
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p BuildIdKit.demo/addons && ln -s ../../BuildIdKit BuildIdKit.demo/addons/BuildIdKit
cd BuildIdKit.demo
dotnet new sln -n "BuildIdKit.demo" -f sln && dotnet sln "BuildIdKit.demo.sln" add BuildIdKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -5
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 9/9`, `EXIT=0`.

Note the demo lives inside the `Modules` meta-repo, which **is** a git repo, so the hash will resolve. Also test the no-git fallback explicitly — build with `GIT_DIR` pointed at nothing, or temporarily from a copy outside a repo — and report what happened.

- [ ] **Step 5: Export gate**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/BuildIdKitDemo.x86_64; echo "EXIT=$?"
```

The export runs its own `dotnet publish`, so this also proves the target works in the export pipeline — which is where a build-time code generator is most likely to break.

- [ ] **Step 6: README and commit**

The README needs a **Setup** section covering the `.targets` import, because this module needs more than dropping a folder — it is the only one in the library with a build-system step.

**Porting caveats:** *"Requires importing `BuildIdKit.targets` from the consuming `.csproj`; the git hash is stamped at compile time, so without that import `Hash` falls back to a placeholder. Falls back gracefully outside a git repo rather than failing the build. Reads `application/config/version` from `ProjectSettings`. sundering's `BuildOverlay` (the F3 on-screen readout) was deliberately not ported — it is game UI with host couplings, not build identity. The reason this module exists: Godot 4 dispatches RPCs by a class's `[Rpc]` method table, so two builds from different commits silently misroute or drop that class's RPCs — a hand-incremented protocol int relies on remembering to bump it."*

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/BuildIdKit
git init -q && git add -A
git commit -q -m "BuildIdKit: compile-time git build identity and compatibility keys"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect BuildIdKit.demo/* ONLY
git commit -q -m "Wave 2: BuildIdKit demo project"
```

---

### Task 5: ConnQualityKit — connection quality monitor

Catalog rank 26, Cost 2. **This is the first of two tasks where a coupling points at a module the library already ships**, and the answer is a seam, not a dependency.

**Files:**
- Create: `Modules/ConnQualityKit/ConnectionQualityMonitor.cs`, `IProbeSource.cs`, `Log.cs`, `README.md`
- Create: `Modules/ConnQualityKit.demo/` (full set + `addons/ConnQualityKit` symlink)

**Interfaces:**
- Consumes: the demo layout from `PoolKit.demo`.
- Produces (namespace `ConnQualityKit`):
  - `public enum ConnectionHealth { Excellent, Good, Degraded, Timeout }`
  - `public readonly record struct ConnectionQuality(...)` — `static Host`, `string ShortText`
  - `public static class ConnectionQualityPolicy` — `Calculate(...)`, `Sanitize(double ping, double jitter, double loss, int health)`
  - `public interface IProbeSource` — **new in this module**, the seam replacing the `NetworkClock` dependency
  - `public partial class ConnectionQualityMonitor : CanvasLayer` — `static Instance`, `event Action<long, ConnectionQuality>? QualityChanged`, `ConnectionQuality LocalQuality`, `IReadOnlyDictionary<long, ConnectionQuality> PeerQuality`, `ForPeer(long)`, and a public `Reset()`

- [ ] **Step 1: Write the failing test**

`ConnectionQualityPolicy` is pure and is where the real logic lives, so most assertions go there. Carry over the cases in `3DMultiplayerTemplate/MultiplayerTemplate.Tests/ConnectionQualityPolicyTests.cs` — read it and fold in anything this list misses, but do not pad: a higher count is only better if each assertion fails for a distinct reason.

Create `Modules/ConnQualityKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using ConnQualityKit;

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
        Check("a host reports Excellent",
            ConnectionQuality.Host.Health == ConnectionHealth.Excellent);

        Check("Host has zero ping",
            Mathf.IsEqualApprox((float)ConnectionQuality.Host.PingMs, 0f));

        var good = ConnectionQualityPolicy.Sanitize(30, 5, 0, (int)ConnectionHealth.Good);
        Check("Sanitize round-trips a sane reading",
            good.Health == ConnectionHealth.Good
            && Mathf.IsEqualApprox((float)good.PingMs, 30f));

        var negative = ConnectionQualityPolicy.Sanitize(-5, -1, -0.5, (int)ConnectionHealth.Good);
        Check("Sanitize clamps negative values to zero",
            negative.PingMs >= 0 && negative.JitterMs >= 0 && negative.PacketLoss >= 0);

        var bogusHealth = ConnectionQualityPolicy.Sanitize(30, 5, 0, 999);
        Check("Sanitize coerces an out-of-range health enum to something valid",
            System.Enum.IsDefined(typeof(ConnectionHealth), bogusHealth.Health));

        Check("a timed-out reading renders differently from a healthy one",
            ConnectionQualityPolicy.Sanitize(0, 0, 1, (int)ConnectionHealth.Timeout).ShortText
                != good.ShortText);

        var m = ConnectionQualityMonitor.Instance;
        Check("autoload singleton resolves", m != null);
        if (m != null)
        {
            Check("with no peers, the peer table is empty", m.PeerQuality.Count == 0);
            Check("an unknown peer returns a defined health",
                System.Enum.IsDefined(typeof(ConnectionHealth), m.ForPeer(12345).Health));

            m.Reset();
            Check("Reset is public and does not throw", m.PeerQuality.Count == 0);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Ten assertions. **`ConnectionQuality`'s real field names are not confirmed** — the record's positional parameters were not read in full. Read the declaration and use the actual names (`PingMs`/`JitterMs`/`PacketLoss` are inferred). Adjust the assertions, not the record.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/ConnQualityKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out and cut both couplings**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../3DMultiplayerTemplate status --porcelain | wc -l   # record before
mkdir -p ConnQualityKit
cp ../3DMultiplayerTemplate/Scripts/Network/ConnectionQualityMonitor.cs ConnQualityKit/
sed -i 's/^namespace MultiplayerTemplate\.Network;/namespace ConnQualityKit;/' ConnQualityKit/*.cs
git -C ../3DMultiplayerTemplate status --porcelain | wc -l   # expect unchanged
```

**Coupling 1 — `NetworkClock.Instance.ProbeSent` / `.SampleReceived` ×3.** The catalog says "these two extract together or the monitor takes an `IProbeSource`". `NetClockKit` already ships, so extracting together is not an option and depending on it is forbidden. Define the seam in `ConnQualityKit/IProbeSource.cs`:

```csharp
using System;

namespace ConnQualityKit;

/// <summary>
/// Supplies probe traffic for the monitor to derive ping/jitter/loss from.
/// Deliberately an interface rather than a reference to a clock module: the
/// spec's coupling rule is flat and zero-dependency, so the host wires whatever
/// it already has (NetClockKit's NetworkClock, its own clock, or a test fake).
/// </summary>
public interface IProbeSource
{
    /// <summary>Raised when a probe is sent. (sequence, sentUsec)</summary>
    event Action<int, long>? ProbeSent;

    /// <summary>Raised when a reply arrives. (sequence, rttMs)</summary>
    event Action<int, double>? SampleReceived;
}
```

Match the real event signatures from `NetworkClock` so a host can adapt it in a few lines — read `NetClockKit/NetworkClock.cs` for the shapes (`event Action<int, long>? ProbeSent` and `event Action<ClockSample>? SampleReceived` are what Wave 1 recorded; if `SampleReceived` carries a `ClockSample`, do **not** import that type, define the seam over primitives and let the host unpack). Give the monitor a public way to attach a source (an `[Export]`-free `public void AttachProbeSource(IProbeSource source)` or a settable property), and document that without one the monitor stays inert rather than throwing.

**Coupling 2 — `SessionManager.Instance.MatchEnded += Reset` ×1.** Delete the subscription and expose `public void Reset()` for the host to call.

Then:

```bash
grep -n '\.Instance\|NetworkClock\|SessionManager' ConnQualityKit/*.cs
```

Every remaining `.Instance` must be `ConnectionQualityMonitor.Instance` itself.

Add `ConnQualityKit/Log.cs` (tag `[ConnQualityKit] `) if anything logs; omit it and record that in the README file table if nothing does.

- [ ] **Step 4: Check the offline-peer trap**

This module touches multiplayer. Read every use of `Multiplayer` in it and determine what happens with no real peer. If it treats the auto-attached `OfflineMultiplayerPeer` as a live connection — for example by reporting peer qualities for a session that does not exist — apply the exclusion:

```csharp
Multiplayer.MultiplayerPeer is not null and not OfflineMultiplayerPeer
```

and add a covering assertion. If the trap does not apply here, **say why in your report** rather than asserting it is fine. Two Wave 1 modules were bitten by this.

- [ ] **Step 5: Create the demo project and run the test**

Copy `PoolKit.demo`'s file set, substituting `ConnQualityKit`. Script-first autoload:

```ini
[autoload]
ConnectionQualityMonitor="*res://addons/ConnQualityKit/ConnectionQualityMonitor.cs"
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p ConnQualityKit.demo/addons && ln -s ../../ConnQualityKit ConnQualityKit.demo/addons/ConnQualityKit
cd ConnQualityKit.demo
dotnet new sln -n "ConnQualityKit.demo" -f sln && dotnet sln "ConnQualityKit.demo.sln" add ConnQualityKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Report the final total. `ConnectionQualityMonitor` is a `CanvasLayer` with `_UnhandledInput` and `_Process`; if it needs a rendering context to construct, guard it and report.

- [ ] **Step 6: Export gate, README and commit**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/ConnQualityKitDemo.x86_64; echo "EXIT=$?"
```

**Porting caveats:** *"Derives ping/jitter/loss from probe traffic supplied by an `IProbeSource` the host attaches — it deliberately does not depend on any clock module, per the library's flat zero-dependency rule. Adapting `NetClockKit`'s `NetworkClock` to it takes a few lines; a paragraph of example code belongs here. Without a source attached the monitor stays inert. `Reset()` is public because the original subscribed to a host session's match-ended event; call it when a match ends. `ConnectionQualityPolicy` is pure and unit-testable off the engine."*

Include the actual adapter snippet — that is the piece a consumer will otherwise have to work out.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/ConnQualityKit
git init -q && git add -A
git commit -q -m "ConnQualityKit: ping/jitter/loss monitor over an IProbeSource seam"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect ConnQualityKit.demo/* ONLY
git commit -q -m "Wave 2: ConnQualityKit demo project"
```

---

### Task 6: ChatKit — text chat with a pure policy layer

Catalog rank 11, Cost 2, and the heaviest coupling in the wave: **eight references across three host singletons.** The row is clear about why 3DMPT wins over sundering's: the sanitize/length policy is a pure static class with tests, separated from the `Node` that relays over RPC. sundering has the better *mute* model but bakes policy into the manager.

**Files:**
- Create: `Modules/ChatKit/TextChatManager.cs`, `IChatContext.cs`, `Log.cs`, `README.md`
- Create: `Modules/ChatKit.demo/` (full set + `addons/ChatKit` symlink)

**Interfaces:**
- Consumes: the demo layout from `PoolKit.demo`.
- Produces (namespace `ChatKit`):
  - `public static class ChatPolicy` — `const int MaxLength = 256`, `Sanitize(string text)`, `EscapeBbCode(string value)`
  - `public interface IChatContext` — **new**, the seam replacing three host singletons
  - `public partial class TextChatManager : CanvasLayer` — `static Instance`, `static bool IsTyping`, `bool ClientUiEnabled`, `event Action<long, string, string>? MessageReceived`, `SubmitText(string text)`

- [ ] **Step 1: Write the failing test**

`ChatPolicy` is pure and is where most assertions belong. Carry over the cases in `3DMultiplayerTemplate/MultiplayerTemplate.Tests/ChatPolicyTests.cs` — read it and fold in what this list misses, without padding.

Create `Modules/ChatKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using ChatKit;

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
        Check("MaxLength is 256", ChatPolicy.MaxLength == 256);

        Check("Sanitize trims surrounding whitespace",
            ChatPolicy.Sanitize("  hello  ") == "hello");

        Check("Sanitize collapses newlines",
            !ChatPolicy.Sanitize("a\nb\r\nc").Contains('\n'));

        string tooLong = new string('x', ChatPolicy.MaxLength + 50);
        Check("Sanitize truncates to MaxLength",
            ChatPolicy.Sanitize(tooLong).Length <= ChatPolicy.MaxLength);

        Check("Sanitize handles an empty string without throwing",
            ChatPolicy.Sanitize("") == "");

        Check("EscapeBbCode neutralises a bbcode open bracket",
            ChatPolicy.EscapeBbCode("[b]bold[/b]") != "[b]bold[/b]");

        Check("EscapeBbCode leaves plain text alone",
            ChatPolicy.EscapeBbCode("plain text") == "plain text");

        var m = TextChatManager.Instance;
        Check("autoload singleton resolves", m != null);
        if (m != null)
        {
            Check("IsTyping is false when nothing is focused", !TextChatManager.IsTyping);

            bool submitThrew = false;
            try { m.SubmitText("hello from the smoke test"); }
            catch (System.Exception e) { submitThrew = true; GD.Print($"  threw: {e.Message}"); }
            Check("SubmitText with no peer does not throw", !submitThrew);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Ten assertions. Verify each `ChatPolicy` expectation against the real implementation before trusting it — trim/collapse/truncate order and the exact escape strategy are inferred from the row's description. **Fix the assertions to match real behaviour, never the reverse.**

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/ChatKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out and cut all three host singletons**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../3DMultiplayerTemplate status --porcelain | wc -l   # record before
mkdir -p ChatKit
cp ../3DMultiplayerTemplate/Scripts/Communication/TextChatManager.cs ChatKit/
sed -i 's/^namespace MultiplayerTemplate\.Communication;/namespace ChatKit;/' ChatKit/*.cs
git -C ../3DMultiplayerTemplate status --porcelain | wc -l   # expect unchanged
```

Per the catalog row the couplings are `SessionManager.Instance` ×5 (state gate + peer roster), `LocalInputContext.Instance` ×2 (suppress gameplay input while typing), and `PlayerIdentityService.Instance` ×1 (display name). Collapse all three into one seam in `ChatKit/IChatContext.cs`:

```csharp
namespace ChatKit;

/// <summary>
/// Everything this module needs from its host. Deliberately one interface
/// rather than three references: the spec's coupling rule is flat and
/// zero-dependency, so the host adapts whatever it already has.
/// Note `LocalInputContext` is CursorKit's source — this module must NOT
/// depend on CursorKit; a host using both wires them together itself.
/// </summary>
public interface IChatContext
{
    /// <summary>False while chat should be refused (wrong session state).</summary>
    bool ChatAllowed { get; }

    /// <summary>Display name for a peer id, for message attribution.</summary>
    string DisplayNameFor(long peerId);

    /// <summary>Called with true while the chat input has focus, so the host can suppress gameplay input.</summary>
    void SetGameplaySuppressed(bool suppressed);
}
```

Read the five `SessionManager` uses before finalising this shape — if the manager needs the peer *roster* (to iterate, not just gate), add a member for it rather than forcing the host to fake a state flag. Getting the seam right matters more than matching this listing exactly; report the final interface.

Give the manager a way to receive the context (`public void AttachContext(IChatContext context)` or a settable property) and make the module **inert but safe** without one — no throwing, and say what it does instead. A module that requires configuration before it can be constructed cannot be smoke-tested.

Then:

```bash
grep -n '\.Instance\|SessionManager\|LocalInputContext\|PlayerIdentityService' ChatKit/*.cs
```

Every remaining `.Instance` must be `TextChatManager.Instance` itself.

- [ ] **Step 4: Check the offline-peer trap**

This module relays over RPC and gates on session state. Read every `Multiplayer` use. If it treats the auto-attached `OfflineMultiplayerPeer` as a live session — for example by attempting a relay in single-player, or reporting itself connected — apply the exclusion and add a covering assertion. If it does not apply, say why in your report.

- [ ] **Step 5: Create the demo project and run the test**

Copy `PoolKit.demo`'s file set, substituting `ChatKit`. Script-first autoload:

```ini
[autoload]
TextChatManager="*res://addons/ChatKit/TextChatManager.cs"
```

The manager's `_UnhandledInput` likely wants an InputMap action to open chat; if the source references one, define it in the demo's `project.godot` so that path is exercised rather than dead. Read the source and report which action name it expects.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p ChatKit.demo/addons && ln -s ../../ChatKit ChatKit.demo/addons/ChatKit
cd ChatKit.demo
dotnet new sln -n "ChatKit.demo" -f sln && dotnet sln "ChatKit.demo.sln" add ChatKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Report the final total.

- [ ] **Step 6: Export gate, README and commit**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/ChatKitDemo.x86_64; echo "EXIT=$?"
```

**Porting caveats:** *"`ChatPolicy` is pure and unit-testable off the engine; the `Node` only relays. The host supplies an `IChatContext` covering session gating, display names and gameplay-input suppression — three host singletons in the original collapsed into one seam. Without a context attached the module is inert. Note the suppression hook exists because chat must stop gameplay input while typing; if you also use `CursorKit`, wire them together yourself — this module deliberately does not depend on it. sundering's mute model (`ChatMuteList` + `ChatRateLimiter`) is better than this one's and was NOT ported; add it as host-side policy or a follow-up module."*

That last sentence matters — the row explicitly says sundering has the better mute model, and a consumer should know it exists rather than assuming this module covers muting.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/ChatKit
git init -q && git add -A
git commit -q -m "ChatKit: text chat with a pure sanitize/length policy and a host seam"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect ChatKit.demo/* ONLY
git commit -q -m "Wave 2: ChatKit demo project"
```

---

### Task 7: RegistryKit — the content-registry pattern

Catalog rank 3, Priority 10 — the highest-priority unextracted row, and the one Wave 1 deliberately skipped. Its own judgment note warns it will behave like a Cost 3: `RegistryIndex.cs` has **zero couplings** (`using System` / `System.Collections.Generic` only, no Godot import), but the deliverable is a *pattern* — an abstract registry autoload plus a `.tscn` `[Export]`-array wiring convention — rather than one droppable class. It is last in the wave for that reason.

**Files:**
- Create: `Modules/RegistryKit/RegistryIndex.cs`, `IdRegistry.cs`, `README.md`
- Create: `Modules/RegistryKit.demo/` (full set + a concrete example registry + `addons/RegistryKit` symlink)

**Interfaces:**
- Consumes: the demo layout from `PoolKit.demo`.
- Produces (namespace `RegistryKit`):
  - `public sealed class RegistryIndex<T> where T : class` — `RegistryIndex(string moduleName)`, `int Count`, `Rebuild(IEnumerable<T> items, Func<T, string> idOf)`, `TryRegister(T? item, Func<T, string> idOf)`, `TryRegisterExternal(T? item, Func<T, string> idOf, string modId, out string error)`, `Contains(string id)`, `T? Get(string id)`, `T Require(string id)`
  - `public abstract partial class IdRegistry<T> : Node where T : Resource` — **new in this module**, the autoload base that teaches the pattern

- [ ] **Step 1: Write the failing test**

The demo must exercise the *pattern*, not just the index — that is the whole reason this row is expensive. It needs a concrete example registry with a real `Resource` type, wired the way a game would wire one.

Create `Modules/RegistryKit.demo/DemoItem.cs`:

```csharp
using Godot;

[GlobalClass]
public partial class DemoItem : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
}
```

Create `Modules/RegistryKit.demo/DemoItemRegistry.cs`:

```csharp
using Godot;
using RegistryKit;

public partial class DemoItemRegistry : IdRegistry<DemoItem>
{
    protected override string IdOf(DemoItem item) => item.Id;
}
```

Create `Modules/RegistryKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using RegistryKit;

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
        // --- the index, exercised directly ---
        var index = new RegistryIndex<DemoItem>("DemoHarness");
        var sword = new DemoItem { Id = "sword", DisplayName = "Sword" };
        var shield = new DemoItem { Id = "shield", DisplayName = "Shield" };

        index.Rebuild(new[] { sword, shield }, i => i.Id);
        Check("Rebuild indexes every item", index.Count == 2);
        Check("Contains finds a registered id", index.Contains("sword"));
        Check("Get returns the registered item", index.Get("sword") == sword);

        Check("Get returns null for an absent id rather than throwing",
            index.Get("no_such_id") == null);

        bool requireThrew = false;
        try { index.Require("no_such_id"); }
        catch { requireThrew = true; }
        Check("Require throws for an absent id — the two-lookup discipline",
            requireThrew);

        Check("Require returns the item for a present id",
            index.Require("shield") == shield);

        var collision = new DemoItem { Id = "sword", DisplayName = "Impostor" };
        Check("TryRegister refuses a colliding id",
            !index.TryRegister(collision, i => i.Id));
        Check("the original survives a refused collision",
            index.Get("sword") == sword);

        Check("TryRegisterExternal namespaces a mod's id",
            index.TryRegisterExternal(
                new DemoItem { Id = "axe", DisplayName = "Axe" },
                i => i.Id, "coolmod", out _));
        Check("an external id does not collide with the base id",
            index.Contains("sword"));

        // --- the pattern, exercised through the autoload ---
        var registry = GetNodeOrNull<DemoItemRegistry>("/root/DemoItemRegistry");
        Check("the example registry autoload resolves", registry != null);
        if (registry != null)
        {
            Check("the registry indexed its exported array",
                registry.Count > 0);
            Check("the registry resolves an authored id",
                registry.Get("demo_alpha") != null);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

Thirteen assertions. The last three are the ones that justify this task's cost — they exercise the *pattern* (an autoload carrying an `[Export]` array of authored resources), not just the index class.

**Read `TryRegisterExternal`'s real namespacing behaviour before trusting those assertions** — the row says it "rejects ANY collision with a loud reason — never last-writer-wins", and it has an `out string error`. Check whether an external id becomes `coolmod:axe` or similar, and assert on the real shape.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/RegistryKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet.

- [ ] **Step 3: Copy out the index and write the pattern half**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git -C ../sundering status --porcelain | wc -l   # record before
mkdir -p RegistryKit
cp ../sundering/Autoload/Registries/RegistryIndex.cs RegistryKit/
sed -i 's/^namespace Sundering\.Autoload\.Registries;/namespace RegistryKit;/' RegistryKit/RegistryIndex.cs
grep -n "Sundering" RegistryKit/*.cs || echo "CLEAN"
git -C ../sundering status --porcelain | wc -l   # expect unchanged
```

`RegistryIndex.cs` needs no coupling cuts. The work is the **second half**: `RegistryKit/IdRegistry.cs`, an abstract autoload base that turns the index into the pattern a game actually uses:

```csharp
using Godot;
using System.Collections.Generic;

namespace RegistryKit;

/// <summary>
/// Base for a content-registry autoload. Subclass it, override <see cref="IdOf"/>,
/// and wire an [Export] array of authored resources in the subclass's .tscn.
/// </summary>
/// <remarks>
/// Composition over inheritance for the index itself is deliberate: Godot's C#
/// source generator does not reliably support generic Node bases, and a
/// serialization break there would silently empty a registry rather than fail
/// loudly. This class is a non-generic-facing Node that OWNS a
/// RegistryIndex&lt;T&gt; rather than being one.
/// </remarks>
public abstract partial class IdRegistry<T> : Node where T : Resource
{
    [Export] public Godot.Collections.Array<T> Items { get; set; } = new();

    private RegistryIndex<T> _index = null!;

    /// <summary>How to read an item's id. The one thing a subclass must supply.</summary>
    protected abstract string IdOf(T item);

    public int Count => _index.Count;
    public bool Contains(string id) => _index.Contains(id);

#nullable enable
    public T? Get(string id) => _index.Get(id);
#nullable restore

    public T Require(string id) => _index.Require(id);

    public override void _Ready()
    {
        _index = new RegistryIndex<T>(GetType().Name);
        Rebuild();
    }

    /// <summary>Re-indexes from <see cref="Items"/>. Call after mutating it at runtime.</summary>
    public void Rebuild()
    {
        var list = new List<T>();
        foreach (T item in Items) if (item != null) list.Add(item);
        _index.Rebuild(list, IdOf);
    }
}
```

Note the scoped `#nullable enable`/`restore` around `Get` — a `T?` reference annotation outside a nullable context emits `CS8632`, which this library treats as a defect. **Check `RegistryIndex.cs` for the same problem when you copy it in**: its `T? Get(string id)` and `TryRegister(T? item, …)` carry the same annotations, and whether they warn depends on what the host file's context was. Force a rebuild and scope any that fire.

**The generic-`Node`-base caveat in that remark is the crux of this task and must be verified, not assumed.** The catalog says sundering deliberately composed rather than inherited *because* Godot's source generator does not reliably support generic `Node` bases. This plan's `IdRegistry<T> : Node` is itself a generic Node base — exactly the thing the source note warns about.

**Test it early, before writing the rest.** If `IdRegistry<T> : Node` does not work (source generator errors, `[Export]` not surfacing, the autoload failing to instantiate), do **not** fight it. Fall back to a non-generic base plus a documented convention, or to shipping `RegistryIndex<T>` alone with the pattern documented in the README rather than encoded in a class. **Report which shape you landed on and what the generic base actually did** — that finding is worth more than the code, and it is the thing that makes this row a Cost 3.

- [ ] **Step 4: Create the demo project with an authored resource**

Copy `PoolKit.demo`'s file set, substituting `RegistryKit`. The demo needs two authored `.tres` files so the exported array has real content, e.g. `Modules/RegistryKit.demo/items/demo_alpha.tres`:

```ini
[gd_resource type="Resource" script_class="DemoItem" load_steps=2 format=3]

[ext_resource type="Script" path="res://DemoItem.cs" id="1_item"]

[resource]
script = ExtResource("1_item")
Id = "demo_alpha"
DisplayName = "Demo Alpha"
```

and a second with `Id = "demo_beta"`. Then a `demo_item_registry.tscn` carrying the `[Export]` array, registered as the autoload:

```ini
[autoload]
DemoItemRegistry="*res://demo_item_registry.tscn"
```

The registry autoload is a **scene**, not a script, precisely because the `[Export]` array is authored in the editor — that is the wiring convention this module exists to teach, and the demo must demonstrate it rather than building the array in code. If you build it in code because the scene route fights you, that is a finding worth reporting, not a shortcut to take quietly.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mkdir -p RegistryKit.demo/addons && ln -s ../../RegistryKit RegistryKit.demo/addons/RegistryKit
cd RegistryKit.demo
dotnet new sln -n "RegistryKit.demo" -f sln && dotnet sln "RegistryKit.demo.sln" add RegistryKit.demo.csproj
# hand-fix the six Release|* lines
dotnet build 2>&1 | tail -3
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Report the final total.

- [ ] **Step 5: Export gate**

```bash
dotnet build -t:Rebuild 2>&1 | tail -3      # expect 0 Warning(s)
mkdir -p build
godot --headless --path . --export-release "Linux" build/RegistryKitDemo.x86_64; echo "EXIT=$?"
```

Confirm the `.tres` files were packed — a registry whose content vanishes on export is precisely the failure the export gate exists to catch.

- [ ] **Step 6: README — this one carries more than usual**

Most of this module's value is documentation, because the deliverable is a pattern. Beyond the standard sections, the README must cover:

- **The two-lookup discipline**: `Get(id)` logs and returns null for ids that may legitimately be absent (UI, network); `Require(id)` throws for ids that must exist. This is the distinction the row singles out as what matters.
- **The wiring convention**: subclass `IdRegistry<T>`, author a `.tscn` for it, populate the `[Export]` array, register the scene as an autoload. With a worked example, since the demo already contains one.
- **The `node_paths` caveat** the catalog names.
- **Why composition over inheritance** for the index, and whatever you found about generic `Node` bases in Step 3.
- **Collision policy**: `TryRegister` refuses collisions rather than last-writer-wins, and `TryRegisterExternal` namespaces mod content with a loud error.

**Porting caveats** should state plainly that this module ships a pattern plus a base class, not a drop-in system: every concrete registry is game content and stays in the consuming project.

- [ ] **Step 7: Commit both repos**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/RegistryKit
git init -q && git add -A
git commit -q -m "RegistryKit: id-indexed content registry pattern with a two-lookup discipline"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect RegistryKit.demo/* ONLY
git commit -q -m "Wave 2: RegistryKit demo project"
```

- [ ] **Step 8: Verify the whole library**

You are the last task. Run every gate — Wave 0's five, Wave 1's seven, and Wave 2's six new ones (plus the extended `InputRemapKit`):

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
for m in InputRemapKit SettingsKit TransitionKit DevConsoleKit DebugLogKit \
         SmokeKit RngKit NetClockKit CrashKit PerfKit RpcGuardKit PoolKit \
         CursorKit ScreenshotKit BuildIdKit ConnQualityKit ChatKit RegistryKit; do
  printf '%-18s ' "$m"
  ( cd "$m.demo" && timeout 300 godot --headless --path . -- --smoke 2>&1 \
      | grep -o 'SMOKE-SUMMARY: [0-9]*/[0-9]*' || echo "FAIL" )
done
```

Expected: eighteen `SMOKE-SUMMARY` lines, all fully passing. `InputRemapKit` should now read `11/11` rather than `7/7`.

**If any module other than yours reports FAIL, do NOT fix it** — report it. That is a regression in already-reviewed work and the controller decides.

Then the cross-module coupling check, which is the one the single-assembly build **cannot** do (compiling everything together makes all modules mutually visible, so it proves no host/external references but not the absence of cross-module references):

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
KITS="InputRemapKit SettingsKit TransitionKit DevConsoleKit DebugLogKit SmokeKit RngKit NetClockKit CrashKit PerfKit RpcGuardKit PoolKit CursorKit ScreenshotKit BuildIdKit ConnQualityKit ChatKit RegistryKit"
for m in $KITS; do
  for other in $KITS; do
    [ "$m" = "$other" ] && continue
    grep -ln "\b$other\b" "$m"/*.cs 2>/dev/null | sed "s|^|  $m references $other in |"
  done
done
echo "(no output above means clean)"
```

Expected: no output. `ConnQualityKit` and `ChatKit` are the two most likely to fail this — both had a coupling pointing at a module the library already ships, and both were required to define a seam instead.

Finally, the single-assembly build, with **per-module subdirectories** — a flat copy silently overwrites the shared `Log.cs` basenames and produces spurious `CS0103` errors that look exactly like coupling violations:

```bash
cd /tmp && rm -rf zerodep && mkdir -p zerodep/src && cd zerodep
for m in /data/fast/Projects/Tech/Games/Godot/Modules/*Kit; do
  name=$(basename "$m"); mkdir -p "src/$name"; cp "$m"/*.cs "src/$name/" 2>/dev/null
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

Expected: `Build succeeded. 0 Error(s)`.

---

## Out of scope for this plan

- **`Weather & day/night cycle` and `WFC GridMap level generator`** — the last two Cost 1–2 rows, both GDScript hand-ports. Different work; they get their own wave.
- The Cost 3+ tier (19 entries), which is everything after this.
- Migrating any host project onto any extracted module. Extraction copies; hosts are never modified.
- The four design decisions in `docs/superpowers/open-items-wave-1.md` — repo homes, whether the library targets GDScript, `Log.cs` shape convergence, and `NetClockKit`'s offline scheduler. None blocks this wave, and Task 6's `IChatContext` deliberately sidesteps the `CursorKit` question rather than resolving it.
- sundering's `ChatMuteList`/`ChatRateLimiter` mute model, which the catalog rates above 3DMPT's. Noted in `ChatKit`'s README as a known gap.
