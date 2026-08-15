# Deferred minors — for the final whole-branch review to triage

Every Minor finding recorded across the seven tasks, none of which entered a
fix loop. Triage which (if any) must be fixed before merge.

## Recurring across all five modules — blocked on a human decision

**M-A. The five module READMEs' "Shipping as a submodule" sections have two
different defects, not one, both rooted in the same open decision.**

- **Three of five** (`InputRemapKit`, `SettingsKit`, `TransitionKit`) hardcode
  the old concrete GitHub remote, e.g. `git submodule add
  git@github.com:Yalton/InputRemapManager.git addons/InputRemapKit`. The
  remotes genuinely still carry the old names (`InputRemapManager`,
  `SettingsManager`, `TransitionManager`), so these lines are currently
  *accurate but confusing*.
- **The other two** (`DevConsoleKit`, `DebugLogKit`) use a `<your-remote-url>`
  placeholder instead — but prepend a `git init && git add . && git commit
  -m "..." && git remote add origin <your-remote-url> && git push -u origin
  main` block that instructs the reader to create and push a brand-new repo,
  when a real repo with a real remote (`DevConsolePlugin`, `DebugLogger`)
  already exists for each. This is a different problem from the first three:
  not a stale name, but a wrong instruction (init-and-push instead of
  submodule-add-existing).

Both are the visible artifact of the same open decision left to the human:
whether to rename the five GitHub repos to match the new `*Kit` names. Nothing
has been pushed. Fixing the READMEs before that decision would churn them
twice, and the two variants would need different fixes (swap the name vs.
delete the init/push block and supply the real remote). **Recommend: leave
until the human decides.**

## Documentation polish

- **M-B (Task 4)** `DevConsoleKit/README.md` — the "Enabling / security"
  paragraph is dense and run-on; a bullet list would scan better for an
  integrator.

## Report-only inaccuracies (no code or catalog impact)

- **M-C (Task 2)** `task-2-report.md` pasted harness log is a truncated
  excerpt (two `...` elisions). The run was verified green by exit code.
- **M-D (Task 4)** `task-4-report.md:120` cites `HasCommand` at line 344, its
  pre-task location; the spawn-guard insertion moved it to 354.
- **M-E (Task 5)** `task-5-report.md:11` claims a `DebugLogger.tscn.uid` was
  deleted; no such sidecar existed (that `.tscn` carries its uid inline).

## New minors from Task 7's fix diff — NOT yet fixed, worth folding into the fix wave

- **M-F. Arithmetic error in the Storyteller row's own hedge note.** It says
  scoring Reuse=1 (Cost stays 3) "would put this at Priority 6 (rank ~28)".
  Actual: `(1×2) + (6−3) = 5`, not 6 — the correct hypothetical placement is
  the Priority-5 tier (ranks ~30–34), not rank ~28 (which is Priority 6,
  Reuse 2 / Cost 4 territory). **This one matters more than its severity
  suggests**: the catalog's credibility rests on its arithmetic, and a future
  editor acting on this row's own suggested override would misplace the entry.
  All 35 *delivered* Priority cells are correct — this is only the hypothetical
  in the prose.
- **M-G. Undercount in the Storyteller row's prose.** "`SimEventKind` /
  `EventCategory` … appearing in five files" — actual is 8–9 files
  (`EventCategory.cs`, `EventDispatcher.cs`, `ThresholdRoller.cs`,
  `CooldownRoller.cs`, `IRoller.cs`, `WeightedDailyRoller.cs`,
  `EventOrchestrator.cs`, `IncidentScheduler.cs`, `EventPayload.cs`). Does not
  change the Cost-3 conclusion, which stands independently on the
  `WorldSnapshot` argument.

## Flagged for whoever writes the extraction plan (not a defect)

- **M-H.** The Storyteller row notes that leaving `SimEvent.cs` behind disposes
  of the `TileCoord` reference — but `SimEventKind`, used throughout the
  module, is defined in that same file. Coherent only under the row's own
  stated plan that `SimEventKind` becomes a caller-supplied abstract id rather
  than the literal enum. Worth explicit attention at extraction time.

## Host-project issues found during the survey — NOT this plan's to fix

- **M-I. Hardcoded secrets in Astracide.** `BugReportService.cs:13-14`
  declares `DEFAULT_ENDPOINT_URL` and `DEFAULT_BEARER_TOKEN` as `const string`;
  `Astracide/Autoload/StatTracker/StatTracker.cs:14` declares `ENCRYPTION_KEY`
  as `const string`. Values deliberately never reproduced in any artifact.
  Astracide's remote is `git@repo.billbert.co:yalt/Astracide.git` — the human's
  own self-hosted Forgejo, not public GitHub, which contains the exposure.
  Host projects were read-only under this plan, so nothing was touched.
  Raise as a separate host-project task.
- **M-J.** `sundering/docs/architecture/ARCHITECTURE.md:6` still says "13
  content registries"; there are 16 (`ActiveAbilityRegistry` and
  `BotSkillRegistry` are the ones missing from the doc). Host-project doc
  staleness, noted by the catalog, not a catalog defect.

## Residual from the final review — surfaced, not fixed

**R-1. Other catalog rows may carry the same dependency framing that F-1 fixed.**
The final fix wave corrected two rows (Deterministic RNG, rank 4; Storyteller,
rank 15) that told the next planner one module should *depend on* another —
contradicting the spec's flat, zero-dependency rule. The scoped re-review then
noted that several other rows use similar language, and flagged it rather than
looping on it.

On inspection most are fine and should be left alone — they *describe* coupling
that exists in the host code today, which is exactly what a "Coupling to cut"
cell is for, and several already offer the compliant alternative (e.g. the
connection-quality row: "a hard dependency on the network-clock module, so these
two extract together **or the monitor takes an `IProbeSource`**"). The Steam row
is also correct: it names an external GDExtension dependency and says to "ship
the dynamic-dispatch wrapper and a version note, not the dependency."

A few lean closer to prescribing an inter-module dependency and are worth a
second look when someone next edits the catalog:

- the music-director row — "either depends on the audio module or takes an
  `IAudioSink`"
- the connection-quality-monitor row — the "extract together" option
- the dialogue row — "`DialogueRegistry` … is a dependency rather than a
  coupling"
- the mod-loader row — `ModRegistrar` "depends on" the concrete registries

None blocks anything. The rule to apply if you do revisit them: under this
spec the answer to a shared helper is duplication, the same rule that gives
every module its own `Log.cs`.
