# Portable Systems Library — Design

**Date:** 2026-08-15
**Status:** Approved (design). Survey not yet started.

## Motivation

Twenty-two Godot projects sit under `Games/Godot/`. Most are unfinished. The
work inside them — inventories, character controllers, save systems, AI — is
real, but it is trapped: coupled to the game it was written for, and lost when
that game stalls.

This library inverts that. Instead of games that contain systems, we keep
systems that games are assembled from. A stalled game costs nothing if its
reusable parts were harvested first.

Five modules already exist and establish the pattern: `DebugLogger`,
`DevConsolePlugin`, `InputRemapManager`, `SettingsManager`, `TransitionManager`.
This design formalizes what they got right, fixes what they got wrong, and
defines how the remaining projects get harvested.

## Locked decisions

| Decision | Choice |
|---|---|
| Language | C# core. GDScript systems are hand-ported only when they earn it; port cost is scored into extraction cost. |
| Ranking | Reuse frequency primary, extraction cost secondary, best-implementation quality as tiebreaker. |
| Coupling | Flat and zero-dependency. No shared core module. Each module carries its own helpers. |
| Per-module deliverable | Addon folder plus a minimal runnable demo project. |
| Version control | One git repo per module. `Modules/` itself is a thin meta-repo for library-level docs. |
| Survey method | Tiered (see below). |

## The project pool

Seven modern C# projects, deep-scanned:

| Project | Godot | `.cs` (non-addon) |
|---|---|---|
| sundering | 4.6 | 7731 |
| Astracide | 4.6 | 507 |
| TerryLingers | 4.6 | 490 |
| UntitledSpaceGame | 4.6 | 386 |
| BrutalArena | 4.6 | 107 |
| containment | 4.7 | 106 |
| 3DMultiplayerTemplate | 4.6 | 35 |

GDScript back-catalog, shallow-scanned: Crypticism (272 `.gd`), astralpath
(233), CryptidCrusaders (212), ergosphere (203), brown-note (74), UntitledSim
(55), light-lag (46), TankGame (19), Minedot (14), PredictionMarket (11),
SomeoneCameBack (31), akashic (7), Pong (4), Cogito, FishTankSim.

## Module contract

A module is done when all of the following hold.

**Isolation**

- Zero runtime dependencies on any other module or on any host project.
- Carries its own `Log.cs` `GD.Print` shim rather than depending on a logger.
- Its own C# namespace, matching the module folder name exactly.
- Communicates outward through signals. It never reaches into host-project
  types or singletons.
- No hardcoded `res://` paths to project content. Scene and resource targets
  arrive as parameters or `[Export]`s.

**Installation**

- Where the module is a Node plus a script, the autoload registers the `.cs`
  file directly and ships no `.tscn`. This removes the install-path dependency
  that every current README has to warn about.
- A `.tscn` ships only where there is genuine node structure to carry —
  `TransitionManager`'s overlay, `DevConsolePlugin`'s UI.
- Modules containing an `EditorPlugin` must install under `res://addons/`,
  because Godot requires it. `DebugLogger` is the only current example.
  Everything else may be installed anywhere in the project tree.

**Documentation**

The README carries: a one-paragraph purpose statement, a file table, setup
steps, an API sketch with real code, and a porting-caveats section stating
what the module does *not* cleanly carry. `DebugLogger`'s existing
`DebugDraw3D` warning is the model for that last section.

**Verification**

Both checks in the Verification section below pass.

### Naming

Namespaces are currently ad hoc — `InputRemapKit`, `SettingsKit`,
`SceneTransitions`, `DevConsole` — and install directories are inconsistently
cased (`addons/InputRemapManager` but `addons/dev_console`, `addons/debug_manager`).

The convention going forward: a module has **one** PascalCase name ending in
`Kit`, used identically for its folder, its namespace, and its install
directory. `InventoryKit` installs to `addons/InventoryKit` and declares
`namespace InventoryKit`. Existing modules are retrofitted when they are
touched for other reasons, not as standalone churn.

## Wave 0 — retrofit the existing five

Before extracting anything new, bring `DebugLogger`, `DevConsolePlugin`,
`InputRemapManager`, `SettingsManager`, and `TransitionManager` up to the
contract: demo project, `git init`, script-first autoload where applicable,
namespace rename.

This is deliberately first. It is small, and it proves the contract is
workable before it is applied twenty more times. If the demo-project layout or
the script-first autoload turns out to be wrong, we find out at a cost of five
modules rather than twenty-five.

## Survey

### Method

Tiered, to spend reading effort where extraction will actually happen.

**Deep pass** over the seven modern C# projects: read `project.godot` autoload
blocks, walk script directory structure, then read the source of anything that
looks self-contained.

**Shallow pass** over the GDScript back-catalog using structural signals only —
autoload lists, directory names, class names, scene names. This is enough to
count independent implementations, which is all reuse-frequency scoring needs.
A GDScript system is promoted to a deep read only when the C# projects contain
no equivalent.

The survey is conducted by direct reading, not by fanning out subagents.

### Catalog format

`Modules/CATALOG.md`, one row per candidate system:

| Field | Content |
|---|---|
| System | Short name, e.g. "Save/load persistence" |
| Appears in | One line per project: path, marked `(C#)` or `(GD)` |
| Reuse | Count of independent implementations |
| Best impl | Which project's version, and why |
| Coupling to cut | Concrete list, e.g. "reaches `GameManager.Instance`, takes a `PlayerStats`, three hardcoded scene paths" |
| Cost | 1–5, derived from the coupling list plus GDScript port cost |
| Priority | Score and tier |

Cost scale:

| Cost | Meaning |
|---|---|
| 1 | Already self-contained. Copy, rename the namespace, done. |
| 2 | One or two couplings, each a mechanical swap to an `[Export]` or parameter. |
| 3 | Several couplings, or one host type that needs replacing with an interface. |
| 4 | Tangled — touches host singletons in many places, or needs a GDScript port. |
| 5 | Would need redesign, not extraction. Recorded for the record; not scheduled. |

### Priority score

```
Priority = (Reuse × 2) + (6 − Cost)
```

Best-implementation quality breaks ties only. The doubled reuse term keeps
frequency dominant, while the cost term prevents a 5-cost tangle from
outranking a clean win.

The score is a sorting aid, not an authority. Any row where the number
disagrees with judgment is flagged as such in the catalog.

## Extraction cycle

One module at a time. Each cycle is independently shippable.

1. **Copy out, never cut out.** The best implementation is copied into
   `Modules/<Name>/`. The host project is left untouched and working. No
   refactoring in place.
2. **Cut the couplings** listed in the catalog row. Project singletons become
   `[Export]`s or parameters. Project types become primitives, generics, or a
   small interface defined inside the module. Hardcoded paths become
   parameters.
3. **Apply the contract** — namespace, `Log.cs`, script-first autoload, README
   including the porting-caveats section.
4. **Build the demo project** and its assertion harness.
5. **Export smoke-test.**
6. **`git init` and first commit.**

Step 2 is where the work and the surprises are. A system that proves
untangleable at reasonable cost returns to the catalog marked as such, with the
reason recorded. It is not silently downgraded into a partial extraction.

## Repo layout

```
Modules/                        meta-repo: CATALOG.md, docs/
├── .gitignore                  ignores module repos, tracks *.demo/
├── CATALOG.md
├── InventoryKit/               its own git repo; pure addon content
│   ├── InventoryKit.cs
│   ├── Log.cs
│   └── README.md
└── InventoryKit.demo/          tracked in the meta-repo
    ├── project.godot
    ├── Demo.tscn
    └── addons/InventoryKit  -> ../../InventoryKit    (symlink)
```

The meta-repo's `.gitignore` ignores module folders — they carry their own
history — while keeping `*.demo/` tracked, since demos are library-level and
never ship to consumers.

Consumers install with `git submodule add <url> addons/InventoryKit` and
receive only addon content.

### Why the demo sits outside the module repo

Placing the demo inside the module repo requires symlinking the addon into the
demo's own `addons/` directory, which creates a scan loop: Godot walks
`demo/addons/<name>/demo/addons/<name>/…` without terminating. Keeping the demo
as a sibling avoids the loop and keeps consumer checkouts free of dead weight.

The cost is that cloning a module alone does not bring its demo; the demo lives
in the meta-repo. This was chosen over making the repo root a demo project —
the common layout for published Godot addons — because that layout pushes
consumers toward copying the addon folder instead of submoduling it, which
would lose the two-way fix flow that per-module repos exist to provide.

## Verification

Two automated checks per module, both cheap because modules are zero-dependency.

1. **Headless smoke run of the demo project.** The demo's root node runs a
   harness that asserts against the module's public API in `_Ready()`, prints
   `SMOKE-SUMMARY: <passed>/<total>`, and quits with exit 0 only when every
   assertion passed. The harness quits only when passed `--smoke`, so
   `godot --headless --path <demo> -- --smoke` is the automated gate while
   pressing F5 still opens the demo for visual inspection.

   This replaces a manual "press F5 and look at it" check. Making the demo
   project double as the test is what turns each module's verification into
   something repeatable rather than something remembered.
2. **Headless export of the demo project** —
   `godot --headless --export-release`. Systems that work in-editor and break
   on export are the specific failure the source material warns about. Running
   the export at extraction time surfaces it immediately rather than during a
   future game's first build.

A module is not done until both pass, and the actual command output is shown
rather than the result asserted.

## Out of scope

- Refactoring host projects. Extraction copies; hosts are never modified.
- Migrating existing games onto extracted modules. A game adopts a module when
  there is a reason to, not as part of extraction.
- Publishing to the Godot Asset Library. Per-module repos make it possible
  later; it is not part of this work.
- Art, audio, and shader assets. This library is systems only. Shaders ship
  only when a module needs one to function, as `TransitionManager` does.
