# Gameplay systems catalog — the ones the first survey under-weighted

Companion to `CATALOG.md`. That file ranked candidates by

```
Priority = (Reuse × 2) + (6 − Cost)
```

which subtracts cost directly. Every large system therefore lost 2–4 points to
every small one, and the first three extraction waves drew entirely from the
Cost 1–2 tier. The result was a library of eighteen modules strong on
infrastructure — logging, settings, pooling, RPC guards, clocks — with almost
nothing a designer would recognise as a *game* system. This file corrected that.

> **Status: closed.** Fourteen of seventeen rows extracted across Waves 3–8;
> three declined with reasons, and one (`StateMachineKit`) found not to be
> extractable at all. See the bottom of this file for the verdicts and for what
> the eight waves taught.

Nothing here is a re-ranking of `CATALOG.md`'s rows. These are systems that
were either absent from it entirely (damage bus, procedural upgrade
generation, ability system, stat/status managers, run persistence) or present
as a single line that badly understated what is actually there.

## How these are ranked

For systems this size, cost is a given — they are all Cost 3–5. What actually
predicts extraction pain is **seam cleanliness**: how much of the logic is
already pure and independent of host node types. A 1,400-line system whose
maths lives in static classes is far cheaper to extract than a 700-line one
whose logic is smeared through `_PhysicsProcess` on a subclass of the host's
`BaseEnemy`.

So the tiers below are ordered by seam cleanliness first, size second.

**On the coupling counts.** They come from grepping identifier names with
comment lines stripped. They are a smell test, not a specification — Waves 1
and 2 proved that five of seven coupling lists written this way were
incomplete, each in a different shape. The reliable detector remains the
standalone demo build: a module still reaching into a host simply fails to
compile. Treat every "coupling to cut" line here as a starting point.

One count deserves discounting: **`DebugLogger` dominates almost every row and
is the cheapest coupling in the codebase to cut.** It has been replaced with a
module-local `Log` shim fourteen times already. Read `DebugLogger×165` as
"one mechanical pass", not as difficulty. `GameManager` and `BaseEnemy` are
the counts that mean real work.

---

# Tier A — ✅ EXTRACTED (Wave 3)

All four shipped as `DamageKit`, `StatusKit`, `LootKit` and `PerkKit` — 146
assertions between them, all four gates green, no cross-module coupling, and the
whole library still compiles as one zero-dependency assembly.

**What the extraction taught, and what to carry into Tier B:**

- **The coupling counts below undercounted every single row.** `DamageKit`'s
  `DamageQueries` named `NetworkEnemy` directly; `StatusKit` pulled in
  `ActiveEffect`, an `Element` enum, and the falling-sand terrain's `Material`;
  `LootKit`'s resolver reached nine host types where the grep found one. The
  standalone build found all of them and the grep found none. **Treat the tables
  in this file as a starting point only** — the caveat at the top was right, and
  three for three is not a coincidence.
- **"Left behind" grew as a result.** `LootKit` in particular is much smaller
  than this file implied: its `Resolve` is that game's *balance*, driven by a
  fourteen-field config resource and three registries. What generalised was the
  weighted-pick maths underneath. Expect the same shape in Tier B —
  `ProcGenItemKit`'s roller will extract; its effect vocabulary will not.
- **Generalizing changes behaviour, so assert the old behaviour.** Turning
  `StatusCore.ResolveWet`'s three hardcoded branches into a general amplifier
  table silently introduced compounding: two entries of the same element would
  have squared the payoff. The demo now asserts it does not.
- **Eviction methods keep getting dropped.** Two Wave 2 modules lost `Forget()`
  during extraction and leaked. `DamageKit` and `StatusKit` both *gained* one,
  plus a `Tracked*` count so a consumer can assert the table is bounded.

The original assessments follow, unchanged, for the record.

## The four, as shipped

| Module | From | Assertions |
|---|---|---|
| `DamageKit` | BrutalArena `Scripts/Combat/` | 43 |
| `StatusKit` | sundering `Gameplay/Status/` | 32 |
| `LootKit` | sundering `Gameplay/Loot/` | 34 |
| `PerkKit` | sundering `Gameplay/Perks/` | 37 |

`PerkKit`'s sources were the cleanest in the whole survey — already Godot-free,
already documented as headless-testable, already mirroring an enum as ints rather
than taking the dependency.

---

# Tier A — the seam already exists

These are the ones where someone already did the hard part and separated pure
logic from node behaviour.

### A1. Damage resolution, body parts and poise — `DamageKit`

**Source:** `BrutalArena/Scripts/Combat/` — 1,471 lines, 14 files
**Coupling to cut:** none detected. This is the only candidate in the survey
that scanned clean.
**Tests already exist:** `BrutalArena/MultiplayerTemplate.Tests/` ships
`DamageResolverTests`, `ImpactDamageCalculatorTests` and `BodyStateTests`
under **xunit** — a real test project, not a smoke harness.

The extractable core is `DamageResolver` (95), `ImpactDamageCalculator` (36),
`BodyState` (61), `PoiseTracker` (33), `DamageQueries` (111), `CombatTypes`
(48), `CombatLayers` (11), `EnemyBodySpec` (60), `HumanoidBodies` (27) —
about 480 lines of pure, tested logic covering per-body-part damage
multipliers, impact force → damage conversion, dismemberment state and a
poise/stagger meter.

Leave behind `NetworkEnemy` (686), `EnemyManager`, `EnemyAnimator` and the
chunk-promotion pair — those are the game's entities, not the system.

**Why this is the single best next extraction:** zero coupling, a clean
pure/impure split someone else already drew, and it arrives with real unit
tests. It is also the system every action game re-implements badly.

### A2. Status effects with elemental interactions — `StatusKit`

**Source:** `sundering/Scripts/Gameplay/Status/` — 742 lines, 9 files
**Coupling to cut:** `Combatant×2`, `IDamageable×1`, `GameManager×1`,
`DebugLogger×2`. The `IDamageable` reference is *already an interface* — that
is the seam, and it ships with the code.

More sophisticated than the "stackable buff framework" `CATALOG.md` rank-17
row implied. It has an **inter-cooldown lane system** (`ElementIcdLanes`) so
repeated hits of the same element cannot re-proc instantly, a
**status interaction table** (`StatusInteractionTable`) for element-on-element
reactions, a **material table** (`ElementMaterialTable`) so surfaces respond
differently, and `StatusMapOps`/`StatusCore` as pure state transforms.

`StatusApplicator` (232) is the impure half; `StatusGlow` is presentation and
should be left behind or reduced to a signal.

### A3. Loot tables and drop resolution — `LootKit`

**Source:** `sundering/Scripts/Gameplay/Loot/` — 313 lines, 3 files
**Coupling to cut:** `GameManager×1`. Effectively nothing.

`LootResolver` (238) plus `DropTypes` (48) and `FramePickupCore` (27). Small
for this tier, but weighted drop resolution is a thing every run-based game
needs and this one is already pure.

Pairs naturally with `RngKit` for deterministic drops — though per the
zero-dependency rule it would take its own RNG seam, not a reference.

### A4. Reactive perks — `PerkKit`

**Source:** `sundering/Scripts/Gameplay/Perks/` (504 lines, 6 files) plus
`sundering/Scripts/Components/PerkManager.cs` (530)
**Coupling to cut:** `GameManager×8`, `GroupNames×2` in the pure half;
`DebugLogger×20`, `Combatant×2` in the manager.

A trigger→condition→effect perk engine: `ReactivePerkResolver` (218),
`ReactivePerkPolicy`, `ReactivePerkQuery`, `ReactiveHit`, and a
`KillHealResolver`/`KillHealPolicy` pair. The Resolver/Policy/Query split is
exactly the shape that extracts well — policy is data, resolver is pure, the
manager is the node.

The `GameManager×8` in the pure half is the one thing to look at first; if
those are round-state reads they become a small injected context interface.

---

# Tier B — seven extracted, one remaining

`DamageBusKit` (B1), `InteractKit` (B5) and `ProcGenItemKit` (B2) shipped in Wave
4; `StatKit` (B4) and `AbilityKit` (B3) in Wave 5; `RunSaveKit` (B7) and
`EncounterKit` (B6) in Wave 6. 294 assertions between them.

**`EncounterKit` is the biggest reduction in the library and confirms the warning
attached to it:** 6,687 source lines yielded roughly 450. The two largest files —
`WaveManager` and `SpawnManager`, 4,109 lines together — are not extractable at
all, being the wave state machine and the spawner. What came out is the
interesting part: the budget curve, the pressure shape, the diversity rule and the
heat model. The `GameManager×102` estimate was not wrong so much as beside the
point.

**What Tier B taught, beyond Tier A's lessons:**

- **Sometimes the seam is "don't extract that half".** B1's estimate was that
  `BaseEnemy` needed an interface. The real answer: the *routing* — finding a
  hurtbox, walking a bone hierarchy, deciding what is the player — cannot be
  extracted and does not need to be. Separating the decision from the lookup left
  a policy layer that is smaller, fully testable, and the part worth reusing. Try
  that split before designing an interface.
- **Reading three implementations together beat reading the best one.** No single
  interaction implementation had all of identity coercion, fail-closed reach,
  rate limiting and session-state gating. The gate's check order came from the
  union, and its ordering rationale (identity first, so a spoof is not masked by
  a distance failure) came from comparing them.
- **The Cost 5 estimate was right about difficulty and wrong about volume.**
  `ProcGenItemKit` came from 4,264 lines; the portable mechanism is under 400.
  Almost all of the rest was vocabulary — twelve game-specific enums and twelve
  `.tres` value tables. Budget Tier B rows by *how much is vocabulary*, not lines.

The original assessments follow, unchanged.

## Tier B, as shipped

| Module | From | Assertions |
|---|---|---|
| `DamageBusKit` | Astracide `Autoload/DamageBus.cs` | 43 |
| `InteractKit` | TerryLingers + BrutalArena + Astracide | 40 |
| `ProcGenItemKit` | Astracide `ModuleGeneration/` | 29 |
| `StatKit` | Astracide `Components/StatManager/` | 35 |
| `AbilityKit` | Astracide `Subsystems/AbilitySystem/` | 54 |
| `RunSaveKit` | Astracide `Autoload/RunPersistence/` | 32 |
| `EncounterKit` | Astracide `.../WaveManagement/` | 61 |

---

# Tier B — high value, needs a seam designed

Bigger, and each needs one interface invented to break its hold on a host
type. This is where the systems you actually named live.

### B1. Damage bus — `DamageBusKit`

**Source:** `Astracide/Autoload/DamageBus.cs` — 358 lines
**Coupling to cut:** `DebugLogger×12`, `BaseEnemy×8`, `GameManager×3`,
`StatTracker×2`, `CrashHandler×1`

Its own doc comment states the case better than I can: *"Centralized damage
routing system that handles ALL damage dealing in the game. No more
copy-pasted damage logic across 6 different files."* One static
`DealDamage(target, damage, armorPenetration, impactForce, hitPoint,
hitNormal, damageSource, damageId)` returning a `DamageResult` of
Hit/ArmorBlocked/Miss, plus `PlayerHitDealt`/`PlayerHitReceived` events that
drive hit markers and directional damage indicators, and a ricochet-SFX
cooldown table with periodic pruning.

**The seam:** `BaseEnemy×8` is the whole problem. The bus resolves what a
target *is* to decide how to damage it. That becomes an `IDamageTarget`
interface the consumer implements — the same move sundering already made with
`IDamageable`.

Worth pairing with A1: BrutalArena has the *resolution maths*, Astracide has
the *routing and eventing*. They are complementary halves of one module, and
extracting both lets you pick the better of each.

### B2. Procedural affix/upgrade generator — `ProcGenItemKit`

**Source:** `Astracide/Autoload/GameManager/Scripts/ModuleGeneration/` —
**4,264 lines, 5 files**
**Coupling to cut:** `DebugLogger×165`, `GameManager×22`, `ShopManager×2`,
`LootManager×2`

The largest single-purpose system found, and the one I would guess you meant
by "upgrade systems". `ModuleGenerator` (2,288) rolls items as
**trigger + condition + action** triples against a `ModuleValueDatabase`, with
tunable `ConditionChance` and `PermanentTriggerChance` deciding whether a
rolled effect becomes a permanent stat boost or a triggered temporary buff,
and a weight multiplier that stops stat-mods dominating active triggers.
Alongside it: `ModuleFusionManager` (combine two items), `ModuleNameGenerator`
and `ModuleDescriptionGenerator` (generate readable names and descriptions
from the rolled effects).

That last pair is unusual and valuable — most affix systems generate mechanics
and leave you to write the copy by hand.

**The seam:** the effect vocabulary is game-specific (`FriendlyEntityIds`,
`MissileScene`). Extraction means the *roller* is the module and the effect
table is caller-supplied data — the same shape `CATALOG.md`'s storyteller row
proposed for `SimEventKind`.

Genuinely Cost 5. Also the highest-ceiling item in this file.

### B3. Ability system — `AbilityKit`

**Source:** `Astracide/Subsystems/AbilitySystem/` — 3,436 lines, 19 files
**Coupling to cut:** `DebugLogger×155`, `GameManager×51`, `BaseEnemy×8`,
`ShopManager×3`

`AbilityManager` (566) plus `BaseAbility` (587) and ~16 concrete abilities
(frost nova, gravity well, decoy, siphon, shift, heal, ignite, beam…).

**Extract the framework, not the content.** `BaseAbility` + `AbilityManager` +
`ContinuousAbility` is the module — cooldowns, charges, targeting, slotting,
activation lifecycle. The 16 concrete abilities are Astracide's, and should
ship at most as one or two demo examples. That reframes it from 3,436 lines to
roughly 1,300.

`GameManager×51` is the real cost here and needs looking at before committing.

### B4. Stats and status managers — `StatKit`

**Source:** `Astracide/Scripts/Components/StatManager/` (764 lines, 3 files)
and `.../StatusManager/` (626 lines, 3 files)
**Coupling to cut:** `DebugLogger×33`, `GameManager×3`, `BaseEnemy×3`, plus
the `PlayerStatManager`/`EntityStatManager` split itself

A base `StatsManager` (218) with player and entity subclasses — modifier
folding, derived stats, and a parallel status-manager trio in the same shape.

The inheritance split is the interesting decision: `PlayerStatManager` and
`EntityStatManager` exist because players and enemies fold stats differently.
A portable version probably wants composition and a supplied stat schema
instead. Compare against A2 before extracting — sundering's status half is
cleaner, so this may end up as *stats only*, with `StatusKit` coming from
sundering.

### B5. World interaction — `InteractKit`

**Sources — three independent implementations:**

| Source | Size | Coupling |
|---|---|---|
| `TerryLingers/scripts/managers/InteractionManager.cs` | 82 | `DebugLogger×2` |
| `BrutalArena/Scripts/Interaction/` (+ identical `3DMultiplayerTemplate/`) | 324, 4 files | `SessionManager×2` |
| `Astracide/Scripts/Environment/Interactions/` | 2,213, 15 files | via `BaseInteractable` |

You have written this three times. The BrutalArena/3DMultiplayerTemplate copy
is the networked one (`NetworkInteractable`, `NetworkPhysicsObject`,
host-validated); TerryLingers' is a lean local raycast-and-prompt; Astracide's
is a large family of concrete terminals (shop, crafter, fusion, upgrade, slot
machine) over a `BaseInteractable`.

**Extract the base:** raycast/area detection, prompt text, focus tracking,
host-validated activation, and the `IInteractable` contract. The 13 Astracide
terminals stay behind — but they are the proof the base needs to be
extensible.

`CATALOG.md` rank-22 "Host-validated world interaction" covers only the
BrutalArena copy and misses the other two.

### B6. Adaptive encounter director — `EncounterKit`

**Source:** `Astracide/Autoload/GameManager/Scripts/WaveManagement/` —
**6,687 lines, 12 files**
**Coupling to cut:** `DebugLogger×231`, `GameManager×102`, `BaseEnemy×27`,
`WaveManager×22`

`CATALOG.md` has this at rank 31 as one line. What is actually there:
`WaveCompositionBuilder`, `WavePointsCalculator` (budget-based spawning),
`SquadDiversityTracker` (stops the same squad repeating),
`WavePerformanceTracker` (reads how the player is doing and adapts),
`WaveSquadTemplate`, `WaveChunk`, `ChampionManager` and `ChampionSpawnInfo`.

That is a genuine adaptive director — points budget, composition rules,
diversity pressure and difficulty feedback — not a spawn timer.

`GameManager×102` is the highest coupling count in this file and is the reason
this sits in Tier B rather than A despite being the most interesting system
here. Budget a real refactor.

### B7. Run persistence — `RunSaveKit`

**Source:** `Astracide/Autoload/RunPersistence/` — 1,303 lines, 2 files
**Coupling to cut:** `DebugLogger×12`, `StatTracker×4`, `ShopManager×4`,
`GameManager×2`

Mid-run save/restore for a roguelike: `RunSaveData` plus the manager. Distinct
from `CATALOG.md`'s rank-10 "atomic versioned save/load", which is about
file-write safety. This is about *what a run is* — and the two would compose
well, one as the container format and one as the schema.

⚠️ `StatTracker.cs:14` in this project declares a hardcoded `ENCRYPTION_KEY`.
Any extraction touching persistence must not carry it across, and the key
should be rotated independently — see `docs/superpowers/OPEN-ITEMS.md`.

### B8. Shop and economy — `ShopKit`

**Source:** `Astracide/Autoload/ShopManager/ShopManager.cs` (711 lines);
compare `TerryLingers/scripts/managers/AuctionManager.cs` (755) and
`containment/Core/Sim/Economy.cs`

Three different takes on in-game economy. Astracide's is a reroll-and-buy run
shop; TerryLingers' is a live auction; containment's is a pure simulation with
tests. Probably one module with the pricing/stock/reroll core and a demo per
shape — or, honestly, the weakest Tier B row and fine to skip.

---

# Tier C — CLOSED: three extracted, three declined

`BotSkillKit` (C1a), `SolvabilityKit` (C5) and `PhysPropKit` (C4) shipped — 155
assertions between them.

**The other three are declined, with reasons, and this tier is closed.**

| Row | Verdict |
|---|---|
| C1a `BotSkillKit` | ✅ extracted — the cheapest extraction in the library |
| C4 `PhysPropKit` | ✅ extracted — two implementations unified |
| C5 `SolvabilityKit` | ✅ extracted — 251 lines of a 3,916-line project |
| C1b `StateMachineKit` | ❌ the framework is a third-party addon; see below |
| C2 `GunKit` | ❌ declined — see below |
| C3 `ScenarioKit` | ❌ declined — see below |

**C2 `GunKit`** — 8,385 lines built around sundering's poker-hand weapon
resolution (`HandResolver`, `HandValidator`, `ResolvedHand`), which is that
game's design and not a weapon system. `WeaponMods`, `FrameUpgrade` and
`LoadoutSnapshot` might extract on their own, but they are thin, and
`ProcGenItemKit` already covers procedural weapon modification.

**C3 `ScenarioKit`** — ~4,500 lines of objective, rating and heat direction from
TerryLingers. The concepts are specific enough to that game that portability is
speculative, and `EncounterKit`'s heat meter already generalises the adaptive
difficulty idea underneath it. `RoundEventLog` and `ComplexityGate` may be worth
a look individually if a need ever arises.

**What actually closed this tier** is the same test in all three cases: is there
a decision layer that survives losing the game's vocabulary? For the three
extracted, yes. For these three, what is left after the cut is either someone
else's framework, one game's mechanic, or something another module already does.

---

## The original tier assessments follow

### C1a. Tunable bot competence — `BotSkillKit` ✅ EXTRACTED (Wave 7)

Shipped from `sundering/Scripts/Gameplay/Ai/` — 48 assertions. The prediction that
this was the more reusable half of C1 held, and the extraction cost was close to
zero: **five of the ten source files had no `using` statements at all** and moved
across with only the namespace changed. No renames, no signature changes.

The lesson for the rest of Tier C: the cheapest rows are the ones whose author
already separated decisions from the engine, and that is visible from the import
list alone. Grep for files with no `using` before estimating anything.

`AiBrain` (1,276 lines), `ManeuverExecutor`, `BotShopPlanner`, `BotPerfReporter`
and `BotNameGenerator` stayed behind.

### C1b. AI behaviour-state framework — ❌ NOT EXTRACTABLE (checked Wave 8)

**The row below was wrong, and this is why.** It was written from a file listing
without opening `EnemyState.cs`, and its "perhaps 600 lines" of extractable base
does not exist as your code.

- **The state machine framework is a third-party addon.** `EnemyState` extends
  `GodotParadiseState`, from **`GodotParadiseFSM` by BananaHolograma**, vendored at
  `Astracide/addons/finite_state_machine/`. That addon *is* the framework — 322
  lines across `GodotParadiseState` (52), `GodotParadiseFiniteStateMachine` (246)
  and its plugin registration (24). Republishing it is redistributing someone
  else's work, and **no LICENSE file is vendored with it**, so the terms cannot
  even be confirmed. Do not ship it.
- **What you wrote is `EnemyState.cs` — thirteen lines.** A subclass that does
  `GetOwner<BaseEnemy>()` in `Enter` and holds a shared empty dictionary.
- **The concrete states are yours and are welded to the entity.** Measured
  coupling, comments stripped: `ChaseState` 172 lines with `Enemy×64`;
  `IdleState` 247 with `Enemy×39`, `BaseEnemy×4`; `PatrolState` 130 with
  `Enemy×17`; `StaggerState` 79 with `Enemy×11`; `PhaseTransitionState` 60 with
  `Enemy×9`. Sixty-four entity references in a 172-line file is not a state that
  touches the entity — it *is* enemy behaviour.

Cut the entity out and what remains is the `Enter`/`Exit`/`Tick` shape, which
belongs to the addon. A generic finite state machine is also the single most
available thing on the asset library, so writing one from scratch and calling it
an extraction would be dishonest about where the value came from.

**The lesson, for any future row: check what a base class actually extends before
costing it.** An `extends` pointing into `addons/` means the framework is not
yours, however much code sits on top of it.

The `sundering` half of this row was extracted instead — see **C1a `BotSkillKit`**,
which is where the reusable AI work in the back-catalog actually was.

#### The original assessment, for the record

> `Astracide/Scripts/AI/BehaviorStates/` is 7,534 lines across 48 files, but
> that is 45 concrete boss/enemy states over a small base: `EnemyState` plus
> generic `IdleState`, `PatrolState`, `ChaseState`, `AttackState`,
> `KnockbackState`, `StaggerState`, `PhaseTransitionState`, `SummonState`.
> Extract that base — perhaps 600 lines — and leave every named boss behind.
>
> Compare `sundering/Scripts/Gameplay/Ai/` (2,587 lines) … That is a *bot player*
> rather than an enemy AI — different system, arguably more reusable.

### C2. Weapon/loadout system — `GunKit`

`sundering/Scripts/Gun/` — 8,385 lines, 23 files. `GunCore`, `GunState`,
`HandResolver`/`HandValidator`/`ResolvedHand` (a poker-hand weapon mechanic),
`WeaponMods`, `FrameUpgrade`, `LoadoutSnapshot`, `WealthWallet`.

Deeply tied to sundering's specific design — the poker-hand resolution is not
a generic weapon system. `WeaponMods`, `FrameUpgrade` and `LoadoutSnapshot`
might extract on their own; the rest probably should not.

### C3. Show/scenario direction — `ScenarioKit`

TerryLingers' manager layer: `ObjectiveManager` (651), `ScenarioManager` (469),
`RatingsManager` (361), `HeatManager` (830), `ComplexityGate` (307),
`RoundEventLog` (373), `TutorialManager` (1,054), `TipManager` (484).

An objective/rating/heat director for a systemic sim. Interesting and large,
but the concepts are specific enough to that game that portability is
speculative. `RoundEventLog` and `ComplexityGate` may be individually useful.

### C4. Networked physics props — `PhysPropKit` ✅ EXTRACTED (Wave 7)

Shipped from BrutalArena + TerryLingers — 67 assertions. Reading both together is
what produced the split between per-prop maths and server-side bookkeeping;
neither source had all of it. `CATALOG.md`'s rank-24 row knew only about the
BrutalArena half.

The find worth keeping: Godot flushes collision signals at the START of a physics
frame, reporting the PREVIOUS step's contacts, so `LinearVelocity` in a contact
handler is already post-bounce. The source measured a 14 m/s throw reading 6.67 —
and since impact damage goes as velocity squared, that quarters it. Sampling at
the end of `_PhysicsProcess` is the fix, and it is now a named type rather than a
field with a comment.

### C4 (original assessment). Networked physics props

`TerryLingers/scripts/managers/PhysicsPropManager.cs` (590) plus
`BrutalArena/Scripts/Interaction/NetworkPhysicsObject.cs`. Already
`CATALOG.md` rank 24; noted here because the TerryLingers half was missed.

### C5. Solvability gate — `SolvabilityKit` ✅ EXTRACTED (Wave 7)

Shipped from `containment/Core/Generation/` — 40 assertions. The row's own
assessment held exactly: 251 lines of generation code yielded a module, and the
surrounding 3,665 lines of simulation stayed where they were. All three concrete
predicates were left behind — they key off that game's sensor/deduction model.

Two things were added because the source's failure mode was unusable: predicates
now carry a `Name`, and a failed generation returns a per-rule rejection tally, so
`"could not generate in 200 attempts"` becomes `"needs-key rejected 200 of 200"`.

### C5b. The rest of the simulation core — `SimKit`

`containment/Core/` — 3,916 lines, 46 files, **zero host coupling and a full
test suite** (`Core.Tests/` has ~34 test files). `Sim/Economy`,
`Generation/SolvabilityGate`, `Generation/ISolvabilityPredicate`,
`SeparabilityPredicate`, `Model/EnvState`, `Presentation/ClockState`.

Mechanically the cleanest thing in this document — it is already a
Godot-independent C# library. But it is a *specific* simulation, not a
framework. The genuinely portable idea inside it is the
**solvability gate**: generate a puzzle/level, then prove it is solvable
against pluggable predicates before shipping it to the player. That pattern
generalises to any procedural generator and could be a small module on its
own.

---

## Summary

| # | Module | Source | Size | Seam | Tier |
|---|---|---|---|---|---|
| A1 | `DamageKit` | BrutalArena Combat | ~480 useful / 1,471 | clean, tested | A |
| A2 | `StatusKit` | sundering Status | 742 | `IDamageable` exists | A |
| A3 | `LootKit` | sundering Loot | 313 | clean | A |
| A4 | `PerkKit` | sundering Perks + PerkManager | 1,034 | Resolver/Policy split | A |
| B1 | `DamageBusKit` | Astracide DamageBus | 358 | needs `IDamageTarget` | B |
| B2 | `ProcGenItemKit` | Astracide ModuleGeneration | 4,264 | needs data-driven effects | B |
| B3 | `AbilityKit` | Astracide AbilitySystem | ~1,300 of 3,436 | framework only | B |
| B4 | `StatKit` | Astracide Stat/StatusManager | 1,390 | composition over inheritance | B |
| B5 | `InteractKit` | 3 projects | 82 / 324 / 2,213 | `IInteractable` | B |
| B6 | `EncounterKit` | Astracide WaveManagement | 6,687 | heavy `GameManager` | B |
| B7 | `RunSaveKit` | Astracide RunPersistence | 1,303 | ⚠ secret nearby | B |
| B8 | ❌ `ShopKit` | Astracide / TerryLingers / containment | 711+ | declined — three unrelated economies | B |
| C1a | ✅ `BotSkillKit` | sundering `Gameplay/Ai` | 2,587 | 5 files had no `using` at all | C |
| C1b | ❌ `StateMachineKit` | Astracide AI base | — | framework is a third-party addon | C |
| C2 | ❌ `GunKit` | sundering Gun | 8,385 | declined — one game's mechanic | C |
| C3 | ❌ `ScenarioKit` | TerryLingers managers | ~4,500 | declined — `EncounterKit` covers it | C |
| C4 | ✅ `PhysPropKit` | TerryLingers + BrutalArena | ~900 | two implementations unified | C |
| C5 | ✅ `SolvabilityKit` | containment `Core/Generation` | 251 of 3,916 | the gate generalised | C |

**Wave 3** took all four Tier A rows. **Wave 4** took B1, B5 and B2 — the three
systems named in the original request: damage buses, interaction systems, upgrade
systems. **Wave 5** took B4 and B3. **Wave 6** took B7 and B6. **Wave 7** took
C1a, C5 and C4. **Wave 8** took the two GDScript hand-ports in `CATALOG.md`.

## This catalog is closed

**Fourteen of seventeen rows extracted.** The three declined are `ShopKit` (B8),
`GunKit` (C2) and `ScenarioKit` (C3); `StateMachineKit` (C1b) turned out not to be
extractable at all. Every verdict is written up beside its row.

**What the eight waves taught, in order of how much it cost to learn:**

1. **The coupling counts in this file undercounted almost every row.** A name grep
   found one host type where the standalone build found nine. The build is the
   detector of record; treat every "coupling to cut" cell as a starting point.
2. **Check what a base class extends before costing it.** C1b's "600 lines of
   extractable base" was a third-party addon. One `extends` line, unread, produced
   a whole wrong recommendation.
3. **Volume is not cost — vocabulary is.** `ProcGenItemKit` came from 4,264 lines
   and is under 400. `EncounterKit` came from 6,687 and is about 450. Both times
   the bulk was game-specific enums and tables. Budget by how much is vocabulary.
4. **The cheapest rows are visible from the import list.** `BotSkillKit` moved
   across with only the namespace changed, because five of its ten source files
   had no `using` statements. Grep for that before estimating anything.
5. **Generalising changes behaviour, so assert the old behaviour.** Turning three
   hardcoded branches into a table silently introduced compounding in `StatusKit`;
   the demo now asserts it does not.
6. **Sometimes the seam is "do not extract that half".** `DamageBusKit`'s routing
   could not move and did not need to; separating the decision from the lookup
   left something smaller and fully testable.
7. **Porting finds bugs.** Both GDScript ports shipped with a real one — weights
   below 1.0 silently impossible in the WFC picker, and a weather roll that
   re-rolled every frame when it drew the current weather.

**What is left is not extraction.** The three hardcoded secrets in Astracide
(`RunPersistence.cs:8`, `StatTracker.cs:14`, `BugReportService.cs:13-14`) want
rotating — the run-save key in particular, since every existing save is encrypted
with a key that is in the repository. That is recorded in
`docs/superpowers/OPEN-ITEMS.md` and is the host project's job, not this
library's.
