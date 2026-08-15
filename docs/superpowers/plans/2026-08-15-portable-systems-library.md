# Portable Systems Library — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bring the five existing modules up to the module contract, then survey all 22 Godot projects and produce a ranked `CATALOG.md` of extraction candidates.

**Architecture:** Each module becomes a standalone git repo containing only addon content, paired with a sibling `<Name>.demo/` Godot project that symlinks the module into its own `addons/`. The demo project doubles as the automated test: its harness runs assertions in `_Ready()` and quits with an exit code under `--headless`, so every module has a real pass/fail gate rather than a manual eyeball check.

**Tech Stack:** Godot 4.6 mono (`godot` → `4.6.stable.mono`), .NET SDK 10.0.110, C#. Export templates for `4.6.stable` and `4.6.stable.mono` are installed.

**Spec:** `docs/superpowers/specs/2026-08-15-portable-systems-library-design.md`

## Global Constraints

- **Zero runtime dependencies.** No module may reference another module, a host project type, or an external addon. Each carries its own `Log.cs` `GD.Print` shim.
- **One PascalCase name ending in `Kit`** per module, used identically for folder, namespace, and install directory. `InputRemapKit` → `addons/InputRemapKit` → `namespace InputRemapKit`.
- **No hardcoded `res://` paths to project content.** Targets arrive as parameters or `[Export]`s.
- **Script-first autoloads.** Ship a `.tscn` only where there is genuine node structure. A single `Node` + script is not genuine structure.
- **Only `EditorPlugin` modules require `res://addons/`.** `DebugLogKit` is the sole case.
- **Copy out, never cut out.** Host projects are never modified. Not in Wave 0, not in the survey.
- **Godot 4.6**, `config/features=PackedStringArray("4.6", "C#", "Forward Plus")` in every demo `project.godot`.
- **A module is done only when** the headless harness exits 0 **and** the headless export succeeds, with actual command output shown.

### Carried forward from Task 1 (empirically established — binding on Tasks 2–5)

These five facts were discovered by running the toolchain during Task 1, not by
reading docs. Tasks 2–5 must satisfy all five or their export gate fails.

1. **The five modules are already git repos**, each with a GitHub remote at
   `git@github.com:Yalton/<OldName>.git` and at least one prior commit. **Do not
   `git init`** — commit into the existing repo. **Do not push**; renaming the
   remotes to match the new `*Kit` names is a decision left to the human.
2. **`net8.0` works** under the .NET 10.0.110 SDK. No `TargetFramework` change.
3. **`project/assembly_name` and the `.csproj` filename must be byte-identical.**
   MSBuild derives `AssemblyName` from the `.csproj` filename; Godot loads the
   assembly by `project/assembly_name`. A mismatch fails to instantiate *every*
   C# script in the project with a misleading "class could not be found" error,
   and the smoke run hangs forever instead of exiting. So
   `SettingsKit.demo.csproj` requires `project/assembly_name="SettingsKit.demo"`.
4. **MSBuild's compile glob cannot enumerate into a symlinked directory** — not
   with the default glob and not with an explicit wildcard `Include` naming the
   symlinked path. Glob the module's real path and transform the item identities
   back onto the symlinked path:

```xml
  <ItemGroup>
    <_ModuleRealFiles Include="../<Name>Kit/**/*.cs" />
    <Compile Include="@(_ModuleRealFiles->'addons/<Name>Kit/%(RecursiveDir)%(Filename)%(Extension)')" />
  </ItemGroup>
```

5. **Each demo needs its own `.sln`**, which Godot never generates headlessly.
   `--export-release` fails without it. Generate and correct it:

```bash
dotnet new sln -n "<Name>Kit.demo" -f sln   # -f sln: dotnet 10 defaults to .slnx, which Godot's exporter rejects
dotnet sln "<Name>Kit.demo.sln" add <Name>Kit.demo.csproj
# then hand-fix: dotnet sln maps every Release|* ActiveCfg/Build.0 to Debug|Any CPU.
# Point all six Release lines at Release|Any CPU, or --export-release silently builds Debug.
```

## File Structure

Wave 0 produces, for each of five modules:

| Path | Responsibility |
|---|---|
| `Modules/<Name>Kit/` | Own git repo. Addon content only: `.cs` files, `Log.cs`, `README.md`, `.tscn` only if structural. |
| `Modules/<Name>Kit.demo/project.godot` | Demo project. Registers the autoload, defines any input actions the demo needs. |
| `Modules/<Name>Kit.demo/<Name>Kit.demo.csproj` | Builds demo + symlinked module sources. |
| `Modules/<Name>Kit.demo/Demo.tscn` | Demo scene, root runs `DemoHarness.cs`. |
| `Modules/<Name>Kit.demo/DemoHarness.cs` | Assertions + `SMOKE-SUMMARY` output + exit code. **This is the test.** |
| `Modules/<Name>Kit.demo/export_presets.cfg` | Linux preset, required by the export gate. |
| `Modules/<Name>Kit.demo/addons/<Name>Kit` | Symlink → `../../<Name>Kit`. |

The survey produces `Modules/CATALOG.md`.

### Renames locked for Wave 0

| Current folder | Current namespace | New name (folder = namespace = install dir) |
|---|---|---|
| `InputRemapManager` | `InputRemapKit` | `InputRemapKit` (namespace already correct) |
| `SettingsManager` | `SettingsKit` | `SettingsKit` (namespace already correct) |
| `TransitionManager` | `SceneTransitions` | `TransitionKit` |
| `DevConsolePlugin` | `DevConsole` | `DevConsoleKit` |
| `DebugLogger` | *(none — global namespace)* | `DebugLogKit` |

Class names are unchanged throughout. Only folder, namespace, and install path move.

---

### Task 1: InputRemapKit — retrofit, and establish the demo/test harness pattern

This task carries the pattern every later module copies. Get it right here.

**Files:**
- Rename: `Modules/InputRemapManager/` → `Modules/InputRemapKit/`
- Delete: `Modules/InputRemapKit/InputRemapManager.tscn`
- Modify: `Modules/.gitignore`
- Create: `Modules/InputRemapKit.demo/project.godot`
- Create: `Modules/InputRemapKit.demo/InputRemapKit.demo.csproj`
- Create: `Modules/InputRemapKit.demo/Demo.tscn`
- Create: `Modules/InputRemapKit.demo/DemoHarness.cs`
- Create: `Modules/InputRemapKit.demo/export_presets.cfg`
- Create: `Modules/InputRemapKit.demo/addons/InputRemapKit` (symlink)
- Modify: `Modules/InputRemapKit/README.md`

**Interfaces:**
- Consumes: nothing.
- Produces: the demo-harness pattern reused by Tasks 2–5 — `DemoHarness.Check(string label, bool ok)`, `SMOKE-SUMMARY: <passed>/<total>` on stdout, exit 0 on all-pass and exit 1 otherwise; the `godot --headless --path <demo> -- --smoke` invocation; and the symlink layout.
- The module's own public API is unchanged: `InputRemapManager.Instance`, `.RebindableActions`, `.GetDisplayName(string)`, `.GetCurrentEvent(string)`, `.RemapAction(string, InputEvent)`, `.ResetAction(string)`, `.ResetAllActions()`, `.GetConflictingAction(InputEvent, string)`, signal `BindingChanged(string actionName)`.

- [ ] **Step 1: Fix the `.gitignore` export-preset conflict**

`Modules/.gitignore` currently ignores `export_presets.cfg`, but the export gate requires each demo to commit one. Remove that line.

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
sed -i '/^export_presets\.cfg$/d' .gitignore
grep -c export_presets .gitignore   # expect: 0
```

- [ ] **Step 2: Write the failing test — the demo harness**

Create `Modules/InputRemapKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using InputRemapKit;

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
        var mgr = InputRemapManager.Instance;

        Check("autoload singleton resolves", mgr != null);
        if (mgr != null)
        {
            Check("auto-discovers demo actions, excludes ui_*",
                mgr.RebindableActions.Contains("demo_jump")
                && mgr.RebindableActions.Contains("demo_fire")
                && !mgr.RebindableActions.Any(a => a.StartsWith("ui_")));

            Check("prettifies action names",
                mgr.GetDisplayName("demo_jump") == "Demo Jump");

            Check("reports the bound event",
                mgr.GetCurrentEvent("demo_jump") is InputEventKey);

            var newEvent = new InputEventKey { PhysicalKeycode = Key.K };
            mgr.RemapAction("demo_jump", newEvent);
            Check("remap takes effect",
                mgr.GetCurrentEvent("demo_jump") is InputEventKey k
                && k.PhysicalKeycode == Key.K);

            Check("detects a conflict against the other action",
                mgr.GetConflictingAction(
                    new InputEventKey { PhysicalKeycode = Key.F }, "demo_jump") == "demo_fire");

            mgr.ResetAllActions();
            Check("reset restores the original binding",
                mgr.GetCurrentEvent("demo_jump") is InputEventKey r
                && r.PhysicalKeycode == Key.Space);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

The harness only quits under `--smoke`, so pressing F5 leaves the demo open for visual inspection while headless runs get a real exit code.

- [ ] **Step 3: Create the rest of the demo project**

`Modules/InputRemapKit.demo/project.godot` — note the autoload points at the `.cs` directly, no `.tscn`:

```ini
config_version=5

[application]
config/name="InputRemapKit Demo"
run/main_scene="res://Demo.tscn"
config/features=PackedStringArray("4.6", "C#", "Forward Plus")

[autoload]
InputRemapManager="*res://addons/InputRemapKit/InputRemapManager.cs"

[dotnet]
project/assembly_name="InputRemapKitDemo"

[input]
demo_jump={
"deadzone": 0.2,
"events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":0,"physical_keycode":32,"key_label":0,"unicode":32,"location":0,"echo":false,"script":null)
]
}
demo_fire={
"deadzone": 0.2,
"events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":0,"physical_keycode":70,"key_label":0,"unicode":102,"location":0,"echo":false,"script":null)
]
}
```

`physical_keycode` 32 is Space, 70 is F — matching the harness assertions.

`Modules/InputRemapKit.demo/InputRemapKit.demo.csproj`:

```xml
<Project Sdk="Godot.NET.Sdk/4.6.0">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <RootNamespace>InputRemapKitDemo</RootNamespace>
  </PropertyGroup>
</Project>
```

`Modules/InputRemapKit.demo/Demo.tscn`:

```ini
[gd_scene load_steps=2 format=3]

[ext_resource type="Script" path="res://DemoHarness.cs" id="1_harness"]

[node name="Demo" type="Node"]
script = ExtResource("1_harness")
```

`Modules/InputRemapKit.demo/export_presets.cfg`:

```ini
[preset.0]

name="Linux"
platform="Linux"
runnable=true
advanced_options=false
dedicated_server=false
custom_features=""
export_filter="all_resources"
include_filter=""
exclude_filter=""
export_path="build/InputRemapKitDemo.x86_64"
encryption_include_filters=""
encryption_exclude_filters=""
seed=0
encrypt_pck=false
encrypt_directory=false
script_export_mode=2

[preset.0.options]

binary_format/embed_pck=true
binary_format/architecture="x86_64"
```

- [ ] **Step 4: Rename the module and create the symlink**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git mv InputRemapManager InputRemapKit 2>/dev/null || mv InputRemapManager InputRemapKit
rm -f InputRemapKit/InputRemapManager.tscn InputRemapKit/InputRemapManager.tscn.uid
mkdir -p InputRemapKit.demo/addons
ln -s ../../InputRemapKit InputRemapKit.demo/addons/InputRemapKit
ls -l InputRemapKit.demo/addons/   # expect: InputRemapKit -> ../../InputRemapKit
```

The namespace is already `InputRemapKit`, so no source edit is needed. Deleting the `.tscn` is safe because the autoload now targets the `.cs`.

- [ ] **Step 5: Run the test and verify it passes**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/InputRemapKit.demo
godot --headless --path . --import          # first run imports assets and builds
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: seven `PASS` lines, `SMOKE-SUMMARY: 7/7`, `EXIT=0`.

**Two known risk points, each with a fallback — check these before assuming a real failure:**

1. *`NETSDK1045` or "targeting pack not found" on `net8.0`* — only .NET 10.0.110 is installed. If the net8.0 targeting pack is absent, change `<TargetFramework>` to `net10.0` in the `.csproj` and re-run. Whichever value works becomes the standard for Tasks 2–5.
2. *`InputRemapManager` type not found at compile time* — MSBuild's default glob may not traverse the `addons/` symlink. If so, add to the `.csproj` `PropertyGroup`/`ItemGroup`:

```xml
  <ItemGroup>
    <Compile Include="addons/InputRemapKit/**/*.cs" />
  </ItemGroup>
```

Do **not** set `EnableDefaultCompileItems=false` — the default glob still picks up `DemoHarness.cs`, and duplicate-include errors would mean the glob *did* traverse, which resolves the question the other way.

Do not proceed until `EXIT=0` with the real output visible.

- [ ] **Step 6: Run the export gate**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/InputRemapKit.demo
mkdir -p build
godot --headless --path . --export-release "Linux" build/InputRemapKitDemo.x86_64; echo "EXIT=$?"
ls -lh build/InputRemapKitDemo.x86_64
```

Expected: `EXIT=0` and a binary on disk. This is the check the source material specifically warns about — a module that works in-editor and breaks on export.

- [ ] **Step 7: Update the README**

In `Modules/InputRemapKit/README.md`: change every `res://addons/InputRemapManager/` to `res://addons/InputRemapKit/`; replace the `.tscn` row of the file table and the autoload registration line with the script-first form:

```
InputRemapManager = "*res://addons/InputRemapKit/InputRemapManager.cs"
```

Delete the blockquote warning that the folder must be installed at exactly that path — it is no longer true, which is the whole point of going script-first. Add a **Porting caveats** section; for this module it reads: *"None. Depends only on Godot's `InputMap` and writes `user://input_bindings.cfg`."*

- [ ] **Step 8: Initialize the module repo and commit**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/InputRemapKit
git init -q
git add -A
git commit -q -m "InputRemapKit: portable runtime input rebinding for Godot 4 C#"
git log --oneline -1
```

- [ ] **Step 9: Commit the demo to the meta-repo**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A
git status --short    # expect .gitignore + InputRemapKit.demo/* ONLY; no InputRemapKit/ files
git commit -q -m "Wave 0: InputRemapKit demo project and harness pattern"
```

If `InputRemapKit/` files appear in `git status`, the `.gitignore` is not matching — stop and fix before committing.

---

### Task 2: SettingsKit — retrofit

**Files:**
- Rename: `Modules/SettingsManager/` → `Modules/SettingsKit/`
- Delete: `Modules/SettingsKit/SettingsManager.tscn`
- Create: `Modules/SettingsKit.demo/` (`project.godot`, `SettingsKit.demo.csproj`, `Demo.tscn`, `DemoHarness.cs`, `export_presets.cfg`, `addons/SettingsKit` symlink)
- Modify: `Modules/SettingsKit/README.md`

**Interfaces:**
- Consumes: the harness pattern from Task 1 — `Check(string, bool)`, `SMOKE-SUMMARY: <passed>/<total>`, quit-on-`--smoke`, and whichever `<TargetFramework>` Task 1 settled on.
- Produces: nothing later tasks depend on.
- Module API unchanged: `SettingsManager.Instance`, `GetMasterVolume()`/`SetMasterVolume(float)` and the Music/Sfx/Ambience equivalents, `GetVsync()`/`SetVsync(bool)`, `GetFullscreenMode()`/`SetFullscreenMode(int)`, `GetCurrentResolution()`/`SetResolution(Vector2I)`, `GetMouseSensitivity()`/`SetMouseSensitivity(float)`, `GetCurrentLanguage()`/`SetLanguage(string)`, `ResetToDefaults()`, `LoadSettings()`, signals `MouseSensitivityChanged(float)`, `FovChanged(float)`, `BrightnessChanged(float)`, `HudScaleChanged(float)`, `ColorblindModeChanged(int)`, `DamageFlashChanged(bool)`, `DebugInfoChanged(bool)`, `LanguageChanged()`.

- [ ] **Step 1: Write the failing test**

Create `Modules/SettingsKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using SettingsKit;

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
        var s = SettingsManager.Instance;

        Check("autoload singleton resolves", s != null);
        if (s != null)
        {
            s.SetMasterVolume(80f);
            Check("master volume round-trips",
                Mathf.IsEqualApprox(s.GetMasterVolume(), 80f));

            Check("creates the Music bus when absent",
                AudioServer.GetBusIndex("Music") >= 0);
            Check("creates the SFX bus when absent",
                AudioServer.GetBusIndex("SFX") >= 0);
            Check("creates the Ambience bus when absent",
                AudioServer.GetBusIndex("Ambience") >= 0);

            s.SetMouseSensitivity(2.5f);
            Check("mouse sensitivity round-trips",
                Mathf.IsEqualApprox(s.GetMouseSensitivity(), 2.5f));

            s.SetVsync(false);
            Check("vsync round-trips", s.GetVsync() == false);

            Check("offers at least one resolution",
                s.GetAvailableResolutions().Length > 0);

            s.ResetToDefaults();
            Check("reset changes master volume away from 80",
                !Mathf.IsEqualApprox(s.GetMasterVolume(), 80f));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

If `ResetToDefaults()` legitimately defaults master volume to 80, the last assertion is wrong rather than the module — read `SettingsManager.cs` around line 268, and change the assertion to compare against the actual default constant.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/SettingsKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — the project does not exist yet, so Godot errors out. This confirms you are running the right path before the code exists to satisfy it.

- [ ] **Step 3: Create the demo project files**

Copy Task 1's `project.godot`, `.csproj`, `Demo.tscn`, and `export_presets.cfg`, substituting `SettingsKit` for `InputRemapKit` throughout — including `config/name`, `assembly_name`, `export_path`, and `RootNamespace`. Drop the entire `[input]` section; this module needs no input actions. The autoload line becomes:

```ini
[autoload]
SettingsManager="*res://addons/SettingsKit/SettingsManager.cs"
```

- [ ] **Step 4: Rename the module and symlink**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mv SettingsManager SettingsKit
rm -f SettingsKit/SettingsManager.tscn SettingsKit/SettingsManager.tscn.uid
mkdir -p SettingsKit.demo/addons
ln -s ../../SettingsKit SettingsKit.demo/addons/SettingsKit
```

The namespace is already `SettingsKit`; no source edit needed.

- [ ] **Step 5: Run the test and verify it passes**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/SettingsKit.demo
godot --headless --path . --import
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 9/9`, `EXIT=0`.

Note: this module applies video settings on load. Under `--headless` there is no real window, so calls like `SetFullscreenMode` may emit warnings. Warnings are acceptable; a non-zero exit or a `FAIL` line is not.

- [ ] **Step 6: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/SettingsKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 7: Update the README**

Rewrite `res://addons/SettingsManager/` → `res://addons/SettingsKit/`, replace the `.tscn` file-table row and autoload line with the script-first form, delete the exact-install-path warning, and add **Porting caveats**: *"Creates Music/SFX/Ambience audio buses at startup if absent. Writes `user://settings.cfg`. Video settings are applied to the running engine on load, so a host project should not also apply its own on the same frame."*

- [ ] **Step 8: Commit both repos**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/SettingsKit
git add -A   # repo already exists (GitHub remote); do NOT git init
git commit -q -m "SettingsKit: portable user-settings autoload for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect SettingsKit.demo/* only
git commit -q -m "Wave 0: SettingsKit demo project"
```

---

### Task 3: TransitionKit — retrofit (keeps its scene)

This is the first module that keeps a `.tscn`, so the install path still matters and the README warning stays.

**Files:**
- Rename: `Modules/TransitionManager/` → `Modules/TransitionKit/`
- Modify: `Modules/TransitionKit/TransitionManager.cs` (namespace)
- Modify: `Modules/TransitionKit/Log.cs` (namespace)
- Modify: `Modules/TransitionKit/TransitionManager.tscn` (ext_resource paths)
- Create: `Modules/TransitionKit.demo/` (full set + `addons/TransitionKit` symlink)
- Modify: `Modules/TransitionKit/README.md`

**Interfaces:**
- Consumes: the harness pattern from Task 1.
- Produces: nothing later tasks depend on.
- Module API unchanged, namespace moves `SceneTransitions` → `TransitionKit`: `TransitionManager.Instance`, `FadeToBlack()`, `FadeFromBlack()`, `FadeToKaleidoscope()`, `FadeFromKaleidoscope()`, `ShowTransitionMessage(string)`, `TransitionToScene(string path)` — all awaitable.

- [ ] **Step 1: Write the failing test**

Create `Modules/TransitionKit.demo/DemoHarness.cs`. Transitions are async, so the harness awaits them:

```csharp
using Godot;
using System.Linq;
using TransitionKit;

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
        var t = TransitionManager.Instance;

        Check("autoload singleton resolves", t != null);
        if (t != null)
        {
            Check("overlay is a Control", t is Control);

            await t.FadeToBlack();
            Check("fade to black completes", true);

            await t.ShowTransitionMessage("[center]Smoke Test[/center]");
            Check("transition message completes", true);

            await t.FadeFromBlack();
            Check("fade from black completes", true);

            await t.FadeToKaleidoscope();
            Check("kaleidoscope shader loads and completes", true);

            await t.FadeFromKaleidoscope();
            Check("kaleidoscope reverse completes", true);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

These assertions are deliberately reachability checks — each `Check(..., true)` only runs if the preceding `await` actually returned. A transition that never completes hangs the harness, and a shader that fails to compile prints a Godot error. Both are real failures worth catching, and neither can be asserted on a return value because these methods return no state.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/TransitionKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — project does not exist yet.

- [ ] **Step 3: Rename the module and rewrite namespace + scene paths**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mv TransitionManager TransitionKit
sed -i 's/^namespace SceneTransitions;/namespace TransitionKit;/' TransitionKit/*.cs
sed -i 's|res://addons/TransitionManager/|res://addons/TransitionKit/|g' TransitionKit/TransitionManager.tscn
grep -rn "SceneTransitions\|addons/TransitionManager" TransitionKit/ || echo "CLEAN"
```

Expected: `CLEAN`, apart from any occurrences inside `README.md`, which Step 7 handles.

- [ ] **Step 4: Create the demo project**

Copy Task 1's file set, substituting `TransitionKit`. No `[input]` section. The autoload keeps its scene, because this module has real node structure:

```ini
[autoload]
TransitionManager="*res://addons/TransitionKit/TransitionManager.tscn"
```

```bash
mkdir -p TransitionKit.demo/addons
ln -s ../../TransitionKit TransitionKit.demo/addons/TransitionKit
```

- [ ] **Step 5: Run the test and verify it passes**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/TransitionKit.demo
godot --headless --path . --import
timeout 120 godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 7/7`, `EXIT=0`. The `timeout` guards the hang case described in Step 1 — `EXIT=124` means a transition never completed, which is a genuine bug in the module, not a harness problem.

Headless has no rendering, so the shader may warn. Warnings are fine; `FAIL` lines and non-zero exits are not.

- [ ] **Step 6: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/TransitionKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`. Confirm `fractal_spheres.gdshader` was packed — `export_filter="all_resources"` in the preset covers it, and a missing shader would surface as a runtime error in the exported binary rather than an export failure.

- [ ] **Step 7: Update the README**

Rewrite `res://addons/TransitionManager/` → `res://addons/TransitionKit/` and `using SceneTransitions;` → `using TransitionKit;`. **Keep** the blockquote warning about installing at exactly that path — unlike Tasks 1 and 2, it is still true here, because the `.tscn` carries `ext_resource` paths. Add **Porting caveats**: *"Ships a `.tscn`, so it must be installed at `res://addons/TransitionKit/` exactly. Bundles `fractal_spheres.gdshader`. Draws over everything via a full-rect Control at high z_index — a host project's own overlays need a higher layer."*

- [ ] **Step 8: Commit both repos**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/TransitionKit
git add -A   # repo already exists (GitHub remote); do NOT git init
git commit -q -m "TransitionKit: portable scene-transition overlay for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect TransitionKit.demo/* only
git commit -q -m "Wave 0: TransitionKit demo project"
```

---

### Task 4: DevConsoleKit — retrofit, manager goes script-first

`DevConsoleManager.tscn` holds two nodes: the manager and a `CoreCommands` child. That child is reproducible in one line of code, so it does not meet the "genuine node structure" bar — the manager goes script-first and spawns its own child. `DevConsole.tscn` (the UI) is real structure and stays.

**Files:**
- Rename: `Modules/DevConsolePlugin/` → `Modules/DevConsoleKit/`
- Modify: `Modules/DevConsoleKit/*.cs` (namespace `DevConsole` → `DevConsoleKit`)
- Modify: `Modules/DevConsoleKit/DevConsoleManager.cs` (spawn `CoreCommandHandler` in `_Ready`)
- Delete: `Modules/DevConsoleKit/DevConsoleManager.tscn`
- Modify: `Modules/DevConsoleKit/DevConsole.tscn` (ext_resource paths)
- Create: `Modules/DevConsoleKit.demo/` (full set + symlink)
- Modify: `Modules/DevConsoleKit/README.md`

**Interfaces:**
- Consumes: the harness pattern from Task 1.
- Produces: nothing later tasks depend on.
- Module API, namespace moves `DevConsole` → `DevConsoleKit`: `DevConsoleManager.Instance`, `BaseCommandHandler` (abstract `Node` subclassed by host projects to add commands), `CoreCommandHandler` (help/clear/exit/echo/list), `DevConsoleUI`.

- [ ] **Step 1: Read the manager's registration API before writing the test**

The harness must assert on real method names. Read them first:

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/DevConsolePlugin
grep -n "public \|protected " DevConsoleManager.cs BaseCommandHandler.cs
```

Write down the exact command-registration signature and the name of whatever the registry is keyed on. The harness in Step 2 asserts through a single method, `HasCommand(string)`; **if a differently-named equivalent already exists, use the real name** — do not rename the module's methods to match this plan.

- [ ] **Step 2: Write the failing test**

Create `Modules/DevConsoleKit.demo/DemoHarness.cs`, substituting the real method names found in Step 1:

```csharp
using Godot;
using System.Linq;
using DevConsoleKit;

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
        var c = DevConsoleManager.Instance;

        Check("autoload singleton resolves", c != null);
        if (c != null)
        {
            Check("spawns its CoreCommands child without a .tscn",
                c.GetNodeOrNull("CoreCommands") != null);

            Check("core command 'help' is registered", c.HasCommand("help"));
            Check("core command 'echo' is registered", c.HasCommand("echo"));
            Check("core command 'list' is registered", c.HasCommand("list"));
            Check("unknown command is not registered", !c.HasCommand("definitely_not_a_command"));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

If `DevConsoleManager` has no public membership query, add one — `public bool HasCommand(string name)` returning whether the registry contains the key. That is a legitimate addition: a module with a command registry and no way to ask what is in it is under-specified, and the host projects that add their own handlers need it too.

Note that command *execution* is deliberately not asserted. `DevConsoleManager` dispatches via `CallDeferred`, so results are not available in the same frame; asserting on them would need a frame wait and would test Godot's deferred-call machinery rather than this module.

- [ ] **Step 3: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/DevConsoleKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — project does not exist yet.

- [ ] **Step 4: Rename and rewrite namespaces and paths**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mv DevConsolePlugin DevConsoleKit
sed -i 's/^namespace DevConsole;/namespace DevConsoleKit;/' DevConsoleKit/*.cs
sed -i 's|res://addons/dev_console/|res://addons/DevConsoleKit/|g' DevConsoleKit/*.tscn
grep -rn "namespace DevConsole;\|addons/dev_console" DevConsoleKit/ --include=*.cs --include=*.tscn || echo "CLEAN"
```

Expected: `CLEAN`.

- [ ] **Step 5: Make the manager spawn its own CoreCommands child**

In `DevConsoleKit/DevConsoleManager.cs`, inside `_Ready()`, before any command dispatch can occur:

```csharp
        if (GetNodeOrNull("CoreCommands") == null)
        {
            var core = new CoreCommandHandler { Name = "CoreCommands" };
            AddChild(core);
        }
```

Then delete the now-redundant scene:

```bash
rm -f DevConsoleKit/DevConsoleManager.tscn DevConsoleKit/DevConsoleManager.tscn.uid
```

The guard makes this safe if a host project still instances a scene with its own `CoreCommands` child.

- [ ] **Step 6: Create the demo project**

Copy Task 1's file set, substituting `DevConsoleKit`. The manager autoload is script-first; the UI scene is not autoloaded — instance it in `Demo.tscn` under a `CanvasLayer`, matching how a host project uses it:

```ini
[autoload]
DevConsoleManager="*res://addons/DevConsoleKit/DevConsoleManager.cs"

[input]
toggle_dev_console={
"deadzone": 0.2,
"events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":0,"physical_keycode":96,"key_label":0,"unicode":96,"location":0,"echo":false,"script":null)
]
}
```

`physical_keycode` 96 is the backtick. `Demo.tscn` gains the console UI:

```ini
[gd_scene load_steps=3 format=3]

[ext_resource type="Script" path="res://DemoHarness.cs" id="1_harness"]
[ext_resource type="PackedScene" path="res://addons/DevConsoleKit/DevConsole.tscn" id="2_console"]

[node name="Demo" type="Node"]
script = ExtResource("1_harness")

[node name="ConsoleLayer" type="CanvasLayer" parent="."]

[node name="DevConsole" parent="ConsoleLayer" instance=ExtResource("2_console")]
```

```bash
mkdir -p DevConsoleKit.demo/addons
ln -s ../../DevConsoleKit DevConsoleKit.demo/addons/DevConsoleKit
```

- [ ] **Step 7: Run the test and verify it passes**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/DevConsoleKit.demo
godot --headless --path . --import
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 6/6`, `EXIT=0`.

The console gates itself on the editor or the `enable_console_dev` feature tag. If the UI stays hidden headless that is correct behaviour and the harness does not assert on visibility — but if `DevConsoleManager.Instance` is null because the gate skips construction entirely, that is a real portability bug: the manager should always exist and only the UI should be gated. Fix it in the module, not the harness.

- [ ] **Step 8: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/DevConsoleKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`.

- [ ] **Step 9: Update the README**

Rewrite `res://addons/dev_console/` → `res://addons/DevConsoleKit/` and `DevConsole` → `DevConsoleKit` in the namespace/`using` references. Update the file table: remove the `DevConsoleManager.tscn` row, and change the autoload line to the script-first form. Document that `CoreCommands` is now created in code. Keep the install-path warning but narrow it to `DevConsole.tscn`, which still carries `ext_resource` paths. Add **Porting caveats**: *"`DevConsole.tscn` hardcodes `res://addons/DevConsoleKit/` script paths, so the UI scene requires that exact install path. The console is gated on the editor or the `enable_console_dev` feature tag. Ships theme-free."*

- [ ] **Step 10: Commit both repos**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/DevConsoleKit
git add -A   # repo already exists (GitHub remote); do NOT git init
git commit -q -m "DevConsoleKit: portable in-game developer console for Godot 4 C#"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect DevConsoleKit.demo/* only
git commit -q -m "Wave 0: DevConsoleKit demo project"
```

---

### Task 5: DebugLogKit — retrofit, and cut the DebugDraw3D dependency

The hardest of the five. This module has no namespace at all, contains an `EditorPlugin` (so it must install under `res://addons/`), and `DebugLogger.cs:46` hard-references the external `DebugDraw3D` addon — meaning it does not currently compile standalone and already violates the zero-dependency constraint.

**Files:**
- Rename: `Modules/DebugLogger/` → `Modules/DebugLogKit/`
- Modify: `Modules/DebugLogKit/DebugLogger.cs` (add namespace, cut `DebugDraw3D`, add signal)
- Modify: `Modules/DebugLogKit/DebugManagerPlugin.cs`, `ModuleDebugConfig.cs`, `DebugManagerUI.cs` (add namespace)
- Modify: `Modules/DebugLogKit/DebugLogger.tscn`, `debug_manager_ui.tscn` (ext_resource paths)
- Delete: `Modules/DebugLogKit/DebugLogger.tscn` (script-first)
- Create: `Modules/DebugLogKit.demo/` (full set + symlink)
- Modify: `Modules/DebugLogKit/README.md`

**Interfaces:**
- Consumes: the harness pattern from Task 1.
- Produces: nothing later tasks depend on.
- Module API gains a namespace `DebugLogKit` and one new signal. Existing API: `DebugLogger.Instance`, `RegisterModule(string, bool defaultEnabled = true)`, `UnregisterModule(string)`, `SetModuleEnabled(string, bool)`, `SetAllModulesEnabled(bool)`, `IsModuleEnabled(string)`, `Debug/Info/Warning/Error(string moduleName, string message)`, `LogMessage(string, string, LogLevel)`, `ListModules()`, `SaveAllConfigurations()`, `ResetAllModules()`, `DeleteAllConfigFiles()`, `SetFileWritingEnabled(bool)`, `[Export] DebugEnabled`, `[Export] DisableFileWriting`.
- **New:** `[Signal] public delegate void DebugEnabledChangedEventHandler(bool enabled);`

- [ ] **Step 1: Write the failing test**

Create `Modules/DebugLogKit.demo/DemoHarness.cs`:

```csharp
using Godot;
using System.Linq;
using DebugLogKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;
    private bool _sawSignal;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        var d = DebugLogger.Instance;

        Check("autoload singleton resolves", d != null);
        if (d != null)
        {
            d.DisableFileWriting = true;

            d.DebugEnabledChanged += _ => _sawSignal = true;
            d.DebugEnabled = !d.DebugEnabled;
            Check("DebugEnabled emits DebugEnabledChanged instead of touching DebugDraw3D",
                _sawSignal);

            d.RegisterModule("SmokeTest", defaultEnabled: true);
            Check("registered module reports enabled", d.IsModuleEnabled("SmokeTest"));

            d.SetModuleEnabled("SmokeTest", false);
            Check("module can be disabled", !d.IsModuleEnabled("SmokeTest"));

            d.SetModuleEnabled("SmokeTest", true);
            d.Debug("SmokeTest", "debug line");
            d.Warning("SmokeTest", "warning line");
            d.Error("SmokeTest", "error line");
            Check("logging through a registered module does not throw", true);

            d.UnregisterModule("SmokeTest");
            Check("unregistered module reports disabled", !d.IsModuleEnabled("SmokeTest"));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
```

The first assertion is the real point of this task: it fails while `DebugDraw3D` is still referenced, because the demo project has no such addon and the module will not compile.

- [ ] **Step 2: Run it to verify it fails**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/DebugLogKit.demo
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: failure — project does not exist yet. After Step 4 creates it but before Step 5 cuts the dependency, the failure becomes a compile error naming `DebugDraw3D`. Both are the expected red state.

- [ ] **Step 3: Rename and add the namespace**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
mv DebugLogger DebugLogKit
sed -i 's|res://addons/debug_manager/|res://addons/DebugLogKit/|g' DebugLogKit/*.tscn
```

Add `namespace DebugLogKit;` to each of `DebugLogger.cs`, `DebugManagerPlugin.cs`, `ModuleDebugConfig.cs`, and `DebugManagerUI.cs` — as a file-scoped namespace on the line immediately after the `using` block, matching the style the other four modules use.

`ModuleDebugConfig` is `[GlobalClass]`. Namespacing a `[GlobalClass]` resource changes how existing `.tres` files resolve their script. Any `user://debug_modules/*.tres` written by a pre-rename build will fail to load; the module already tolerates missing configs by falling back to defaults, so this degrades to "toggles reset once" rather than a crash. Note it in the README caveats.

- [ ] **Step 4: Create the demo project**

Copy Task 1's file set, substituting `DebugLogKit`. This module contains an `EditorPlugin`, so unlike Tasks 1–4 the install path is mandatory and the symlink must land under `addons/`:

```ini
[autoload]
DebugLogger="*res://addons/DebugLogKit/DebugLogger.cs"

[editor_plugins]
enabled=PackedStringArray("res://addons/DebugLogKit/plugin.cfg")
```

```bash
mkdir -p DebugLogKit.demo/addons
ln -s ../../DebugLogKit DebugLogKit.demo/addons/DebugLogKit
```

`plugin.cfg` needs no edit — its `script="DebugManagerPlugin.cs"` is relative to the plugin folder.

- [ ] **Step 5: Cut the DebugDraw3D dependency**

In `DebugLogKit/DebugLogger.cs`, add the signal alongside the existing members:

```csharp
    [Signal]
    public delegate void DebugEnabledChangedEventHandler(bool enabled);
```

Convert `DebugEnabled` from an auto-property into one that emits on change:

```csharp
    private bool _debugEnabled;

    [Export]
    public bool DebugEnabled
    {
        get => _debugEnabled;
        set
        {
            if (_debugEnabled == value) return;
            _debugEnabled = value;
            EmitSignal(SignalName.DebugEnabledChanged, value);
        }
    }
```

Then delete line 46 and its comment:

```csharp
        // Sync DebugDraw3D with our global debug state
        DebugDraw3D.DebugEnabled = DebugEnabled;
```

Verify nothing else references it:

```bash
grep -rn "DebugDraw3D" DebugLogKit/ || echo "CLEAN"
```

Expected: `CLEAN` except for the README, which Step 8 rewrites.

A host project that wants the old behaviour wires it in one line, which is exactly what the contract's "communicates outward through signals" rule is for:

```csharp
DebugLogger.Instance.DebugEnabledChanged += on => DebugDraw3D.DebugEnabled = on;
```

- [ ] **Step 6: Go script-first and run the test**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
rm -f DebugLogKit/DebugLogger.tscn DebugLogKit/DebugLogger.tscn.uid
cd DebugLogKit.demo
godot --headless --path . --import
godot --headless --path . -- --smoke; echo "EXIT=$?"
```

Expected: `SMOKE-SUMMARY: 6/6`, `EXIT=0`.

`debug_manager_ui.tscn` stays — it is the editor dock's real structure and is loaded by the plugin, not autoloaded.

- [ ] **Step 7: Run the export gate**

```bash
mkdir -p build
godot --headless --path . --export-release "Linux" build/DebugLogKitDemo.x86_64; echo "EXIT=$?"
```

Expected: `EXIT=0`. `[Tool]` scripts and the editor dock are editor-only; if the export fails naming `DebugManagerPlugin` or `DebugManagerUI`, the fix is to guard editor-only code with `#if TOOLS`, not to delete the dock.

- [ ] **Step 8: Update the README**

Rewrite `res://addons/debug_manager/` → `res://addons/DebugLogKit/`. Add `using DebugLogKit;` to the usage examples. Replace the autoload line with the script-first form. **Replace** the existing "⚠️ Porting note: DebugDraw3D dependency" section with a **Porting caveats** section documenting the resolution: *"The former hard dependency on the DebugDraw3D addon is gone; `DebugEnabled` now emits `DebugEnabledChanged(bool)` and a host project wires its own sync if it wants one. This module contains an EditorPlugin, so unlike the other modules it must be installed at `res://addons/DebugLogKit/` exactly. Namespacing `ModuleDebugConfig` invalidates `.tres` toggle files written by pre-rename builds — toggles reset once, then persist normally. Writes `user://debug_modules/`. Force-enables all modules when `OS.HasFeature(\"dev\")`."*

- [ ] **Step 9: Commit both repos**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules/DebugLogKit
git add -A   # repo already exists (GitHub remote); do NOT git init
git commit -q -m "DebugLogKit: portable per-module debug logging, DebugDraw3D dependency removed"

cd /data/fast/Projects/Tech/Games/Godot/Modules
git add -A && git status --short   # expect DebugLogKit.demo/* only
git commit -q -m "Wave 0: DebugLogKit demo project"
```

- [ ] **Step 10: Verify Wave 0 as a whole**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
for m in InputRemapKit SettingsKit TransitionKit DevConsoleKit DebugLogKit; do
  printf '%-16s ' "$m"
  ( cd "$m.demo" && timeout 120 godot --headless --path . -- --smoke >/dev/null 2>&1 && echo "smoke OK" || echo "smoke FAIL" )
done
```

Expected: five `smoke OK` lines. Any `FAIL` blocks the survey — the contract is not proven until all five pass.

---

### Task 6: Survey — deep pass over the seven C# projects

Produces the draft catalog. No code changes; host projects are read-only.

**Files:**
- Create: `Modules/CATALOG.md`

**Interfaces:**
- Consumes: nothing from Tasks 1–5. (Wave 0 gates this task only to prove the contract is workable before the catalog commits to it.)
- Produces: `Modules/CATALOG.md` with the row schema below, which Task 7 extends and scores.

- [ ] **Step 1: Inventory each project's autoloads and script tree**

For each of `sundering`, `Astracide`, `TerryLingers`, `UntitledSpaceGame`, `BrutalArena`, `containment`, `3DMultiplayerTemplate`:

```bash
cd /data/fast/Projects/Tech/Games/Godot
for p in sundering Astracide TerryLingers OlderProjects/UntitledSpaceGame BrutalArena containment 3DMultiplayerTemplate; do
  echo "######## $p"
  sed -n '/^\[autoload\]/,/^\[/p' "$p/project.godot" | grep -v '^\[' | grep .
  echo "---- script dirs:"
  find "$p" -maxdepth 2 -type d \( -name Scripts -o -name scripts -o -name Autoload -o -name Core \) -not -path "*/.git/*"
done
```

Autoloads are the highest-signal list in a Godot project — an autoload is by definition something the author considered a standalone system.

- [ ] **Step 2: Enumerate candidate systems per project**

For each project, list the second-level directories under its script root, which is where system boundaries usually already exist:

```bash
cd /data/fast/Projects/Tech/Games/Godot
for p in sundering Astracide TerryLingers OlderProjects/UntitledSpaceGame BrutalArena containment 3DMultiplayerTemplate; do
  echo "######## $p"
  find "$p"/{Scripts,scripts,Core,Autoload} -maxdepth 1 -type d 2>/dev/null | sort
done
```

`sundering` is 7731 files and will dominate. Do not read it exhaustively — work from its directory structure and `CLAUDE.md`, and read source only for directories that look like self-contained systems.

- [ ] **Step 3: Read the candidates and record couplings**

For each candidate that looks self-contained, read enough source to fill the row. The coupling list is the part that decides cost, so record it concretely — not "some coupling" but the actual names:

```bash
# Example shape of the check, per candidate directory:
grep -rn "\.Instance\|GetNode(\"/root/\|res://" <candidate-dir> --include=*.cs | head -30
```

Three signals map onto cost: `X.Instance` references to host singletons, `GetNode("/root/...")` autoload lookups, and hardcoded `res://` paths to project content.

- [ ] **Step 4: Write the draft catalog**

Create `Modules/CATALOG.md`. Header, then one section per system:

```markdown
# Extraction Catalog

Ranked candidates for extraction into portable modules.
Scoring and method: see `docs/superpowers/specs/2026-08-15-portable-systems-library-design.md`.

Status: DRAFT — C# deep pass complete, GDScript shallow pass pending.

## <System name>

| | |
|---|---|
| **Appears in** | `sundering/Scripts/Foo/` (C#)<br>`TerryLingers/Scripts/Bar/` (C#) |
| **Reuse** | 2 |
| **Best impl** | `sundering` — <one sentence on why> |
| **Coupling to cut** | reaches `GameManager.Instance`; takes a `PlayerStats`; 3 hardcoded `res://` scene paths |
| **Cost** | 3 |
| **Priority** | — (scored in Task 7) |
```

Count an implementation toward **Reuse** only when it was written independently. Code copy-pasted between two of your own projects is one implementation appearing twice, not two — say so in the row rather than inflating the count.

- [ ] **Step 5: Commit the draft**

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git add CATALOG.md
git commit -q -m "Catalog: C# deep pass over the seven modern projects"
```

---

### Task 7: Survey — GDScript shallow pass, scoring, and final catalog

**Files:**
- Modify: `Modules/CATALOG.md`

**Interfaces:**
- Consumes: `Modules/CATALOG.md` from Task 6, with `Appears in`, `Reuse`, `Best impl`, `Coupling to cut`, and `Cost` filled and `Priority` blank.
- Produces: the final ranked `CATALOG.md`, which the follow-on extraction plan consumes.

- [ ] **Step 1: Shallow-scan the GDScript back-catalog**

Structural signals only — autoloads, directory names, class names, scene names. Do not read GDScript source at this step.

```bash
cd /data/fast/Projects/Tech/Games/Godot/OlderProjects
for p in Crypticism astralpath CryptidCrusaders ergosphere brown-note light-lag TankGame Minedot PredictionMarket SomeoneCameBack akashic Pong; do
  echo "######## $p"
  sed -n '/^\[autoload\]/,/^\[/p' "$p/project.godot" 2>/dev/null | grep -v '^\[' | grep .
  find "$p" -maxdepth 2 -type d -not -path "*/.git/*" -not -path "*/addons/*" -not -path "*/.godot/*" | sort | head -25
done
echo "######## UntitledSim"; find ../UntitledSim/scripts -maxdepth 1 -type d | sort
echo "######## FishTankSim"; find ../Simulations/FishTankSim -maxdepth 2 -type d -not -path "*/.godot/*" | sort
```

- [ ] **Step 2: Update Reuse counts, and promote only where warranted**

For each GDScript system found, add it to the `Appears in` row of the matching existing catalog entry and increment `Reuse`. A GDScript system gets its **own** new entry — and a deep read — only when no C# entry covers it. That is the promotion rule from the spec, and it is the only thing that justifies reading `.gd` source in this task.

For any entry whose best implementation is GDScript, add `+1` to **Cost** for the hand-port and note `(GD port)` in the Cost cell.

- [ ] **Step 3: Score and rank**

Apply `Priority = (Reuse × 2) + (6 − Cost)` to every entry. Fill the `Priority` cell with the number and show the arithmetic, e.g. `7 — (2×2) + (6−3)`.

Reorder the document by descending Priority. Add a summary table at the top:

```markdown
| Rank | System | Reuse | Cost | Priority |
|---|---|---|---|---|
```

Any entry where the number disagrees with judgment gets a one-line note saying so and why — the score is a sorting aid, not an authority. Entries at Cost 5 are listed for the record under a separate **Not scheduled** heading, excluded from the ranking.

- [ ] **Step 4: Flip the status line and commit**

Change the header's status line to:

```markdown
Status: COMPLETE — C# deep pass and GDScript shallow pass done, all entries scored.
```

```bash
cd /data/fast/Projects/Tech/Games/Godot/Modules
git add CATALOG.md
git commit -q -m "Catalog: GDScript shallow pass, scoring, and final ranking"
```

- [ ] **Step 5: Report for review**

Present the summary table with the top entries and their coupling lists. The catalog is a decision document — the next plan (per-module extractions) is written against whichever entries get approved, not automatically against the top N.

---

## Out of scope for this plan

- The per-module extractions themselves. They get their own plan, written against the approved catalog.
- Migrating host projects onto the retrofitted modules. Wave 0 does not touch host projects.
- Publishing to the Godot Asset Library.
