#nullable enable
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using EncounterKit;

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

    private static Func<int, int, int> Lowest => (min, _) => min;

    private static readonly ArchetypeDef[] Roster =
    {
        new("grunt", Cost: 10, Weight: 10),
        new("brute", Cost: 50, Weight: 10, MinDifficulty: 3),
        new("elite", Cost: 200, Weight: 5, MinDifficulty: 5, MaxDifficulty: 20),
    };

    public override void _Ready()
    {
        // ------------------------------------------------------------- budget curve
        var curve = BudgetCurve.Default;
        Check("step 1 is the base budget", EncounterPlanner.Budget(1, curve) == 80);
        Check("step 0 or below still yields the base", EncounterPlanner.Budget(0, curve) == 80);
        Check("step 2 adds one step's points", EncounterPlanner.Budget(2, curve) == 140);
        Check("step 3 adds another", EncounterPlanner.Budget(3, curve) == 200);

        var b5 = EncounterPlanner.Budget(5, curve);
        var b6 = EncounterPlanner.Budget(6, curve);
        var b7 = EncounterPlanner.Budget(7, curve);
        Check("growth compounds at the interval, so later steps add more than earlier ones",
            b6 - b5 > 60 && b7 - b6 > 60);
        Check("...and the curve is monotonic",
            Enumerable.Range(1, 30).Select(s => EncounterPlanner.Budget(s, curve))
                      .Zip(Enumerable.Range(2, 30).Select(s => EncounterPlanner.Budget(s, curve)))
                      .All(pair => pair.Second > pair.First));

        Check("a zero growth interval is clamped rather than dividing by zero",
            EncounterPlanner.Budget(5, new BudgetCurve(80, 60f, 0, 1.35f)) > 80);
        Check("BudgetCurve.Default is not the zeroed struct",
            BudgetCurve.Default.BasePoints == 80 && default(BudgetCurve).BasePoints == 0);

        // ------------------------------------------------------------------ duration
        var plan = ChunkPlan.Default;
        Check("duration grows per step",
            Mathf.IsEqualApprox(EncounterPlanner.Duration(1, plan), 60f)
            && Mathf.IsEqualApprox(EncounterPlanner.Duration(6, plan), 70f));

        // -------------------------------------------------------------- chunk plan
        var chunks = EncounterPlanner.PlanChunks(1000, step: 5, plan);
        Check("chunk count follows the points-per-chunk target",
            chunks.Count == 5);
        Check("chunk budgets sum to exactly the total, remainder and all",
            chunks.Sum(c => c.Budget) == 1000);
        Check("chunks are ordered and timed across the encounter",
            chunks[0].AtSeconds < chunks[^1].AtSeconds && chunks[0].Index == 0);
        Check("...starting at zero", Mathf.IsZeroApprox(chunks[0].AtSeconds));

        Check("chunk budgets are not flat — pressure comes in waves",
            chunks.Select(c => c.Budget).Distinct().Count() > 1);

        var flat = EncounterPlanner.PlanChunks(1000, 5, plan with { SineAmplitude = 0f });
        Check("zero amplitude spreads the budget evenly",
            flat.Select(c => c.Budget).Take(flat.Count - 1).Distinct().Count() == 1);

        var tiny = EncounterPlanner.PlanChunks(10, 1, plan);
        Check("a small budget still gets the minimum chunk count",
            tiny.Count == plan.MinChunks && tiny.Sum(c => c.Budget) == 10);

        var huge = EncounterPlanner.PlanChunks(100000, 1, plan);
        Check("a huge budget is capped at the maximum chunk count",
            huge.Count == plan.MaxChunks && huge.Sum(c => c.Budget) == 100000);

        var single = EncounterPlanner.PlanChunks(500, 1, plan with { MinChunks = 1, MaxChunks = 1 });
        Check("a single chunk takes the whole budget",
            single.Count == 1 && single[0].Budget == 500);

        // -------------------------------------------------------------- filling
        var spentAll = EncounterPlanner.FillChunk(100, Roster, step: 1, null, Lowest, out var picks);
        Check("a chunk spends its budget on what it can afford",
            spentAll == 100 && picks.Count == 10 && picks.All(p => p == "grunt"));

        EncounterPlanner.FillChunk(100, Roster, step: 5, null, Lowest, out var eligible);
        Check("eligibility gates archetypes by difficulty step",
            eligible.All(p => p != "elite"));
        Check("...and an over-budget archetype is never picked even when eligible",
            EncounterPlanner.FillChunk(199, Roster, 5, null, Lowest, out var under)
            is var _ && under.All(p => p != "elite"));

        EncounterPlanner.FillChunk(100, Roster, step: 1, null, Lowest, out var early);
        Check("an archetype below its minimum step cannot appear",
            early.All(p => p == "grunt"));

        var unaffordable = EncounterPlanner.FillChunk(
            5, new[] { new ArchetypeDef("brute", 50, 10) }, 1, null, Lowest, out var none);
        Check("a budget that cannot afford anything spends nothing and returns cleanly",
            unaffordable == 0 && none.Count == 0);

        var zeroCost = EncounterPlanner.FillChunk(
            100, new[] { new ArchetypeDef("free", 0, 10) }, 1, null, Lowest, out var freebies);
        Check("a zero-cost archetype cannot be picked, so filling cannot spin forever",
            zeroCost == 0 && freebies.Count == 0);

        Check("an empty roster fills nothing",
            EncounterPlanner.FillChunk(500, Array.Empty<ArchetypeDef>(), 1, null, Lowest, out _) == 0);

        // ------------------------------------------------------------- diversity
        var diversity = new ArchetypeDiversity();
        Check("an unseen archetype has no penalty",
            Mathf.IsEqualApprox(diversity.MultiplierFor("grunt"), 1f));

        diversity.Record("grunt");
        Check("an archetype used this encounter is penalised",
            Mathf.IsEqualApprox(diversity.MultiplierFor("grunt"), 0.25f));
        Check("...but never to zero — a repeat is unlikely, not impossible",
            diversity.MultiplierFor("grunt") > 0f);

        diversity.EndEncounter();
        Check("after the encounter the penalty softens to the cross-encounter one",
            Mathf.IsEqualApprox(diversity.MultiplierFor("grunt"), 0.6f));

        diversity.Record("grunt");
        Check("used in both windows, both penalties apply",
            Mathf.IsEqualApprox(diversity.MultiplierFor("grunt"), 0.15f));

        var lookback = new ArchetypeDiversity { InEncounterLookback = 2 };
        lookback.Record("a"); lookback.Record("b"); lookback.Record("c");
        Check("the in-encounter buffer forgets past its lookback",
            Mathf.IsEqualApprox(lookback.MultiplierFor("a"), 1f)
            && lookback.MultiplierFor("c") < 1f);

        diversity.Reset();
        Check("Reset clears both windows",
            Mathf.IsEqualApprox(diversity.MultiplierFor("grunt"), 1f));

        // ------------------------------------------------------------- HeatMeter
        var heat = new HeatMeter();
        Check("heat starts at zero", Mathf.IsZeroApprox(heat.Heat));
        Check("HeatSettings.Default is not the zeroed struct",
            heat.Settings.Max > 0f && default(HeatSettings).Max == 0f);
        Check("the multiplier at zero heat is the minimum",
            Mathf.IsEqualApprox(heat.Multiplier(), 1f));

        heat.Reward(100f);
        Check("rewards add heat", Mathf.IsEqualApprox(heat.Heat, 100f));
        Check("...and raise the multiplier", heat.Multiplier() > 1f);
        Check("...and the fraction tracks it", Mathf.IsEqualApprox(heat.Fraction, 0.5f));

        heat.Reward(-50f);
        Check("a negative reward is ignored — damage is the only way down",
            Mathf.IsEqualApprox(heat.Heat, 100f));

        heat.Reward(1000f);
        Check("heat is clamped to its maximum", Mathf.IsEqualApprox(heat.Heat, 200f));
        Check("...and the multiplier is clamped too",
            Mathf.IsEqualApprox(heat.Multiplier(), 2f));

        var high = heat.Heat;
        heat.Tick(1.0);
        var afterHighDecay = high - heat.Heat;
        heat.Reset();
        heat.Reward(20f);
        var low = heat.Heat;
        heat.Tick(1.0);
        var afterLowDecay = low - heat.Heat;
        Check("decay accelerates with heat, so the top of the meter cannot be parked at",
            afterHighDecay > afterLowDecay);

        // With the default tuning the untouched bonus equals the base decay rate, so going
        // untouched SLOWS the bleed rather than building on its own — kills drive the meter.
        var clean = new HeatMeter();
        clean.Reward(50f);
        var untouched = new HeatMeter();
        untouched.Reward(50f);
        clean.Tick(2.0, undamagedSinceLastHit: false);
        untouched.Tick(2.0, undamagedSinceLastHit: true);
        Check("staying untouched slows heat decay rather than building heat by itself",
            untouched.Heat > clean.Heat && untouched.Heat < 50f);
        Check("...and the encounter is still clean", !untouched.TookDamageThisEncounter);

        // Below the point where the untouched bonus and base decay cancel, the remaining
        // pull is the acceleration term alone — so heat decays toward zero asymptotically
        // rather than hitting it. A player who stops performing loses the meter either way.
        var idleDrain = new HeatMeter();
        idleDrain.Reward(50f);
        for (var i = 0; i < 60; i++) idleDrain.Tick(1.0, undamagedSinceLastHit: true);
        Check("heat bleeds away when the player stops performing, however clean they are",
            idleDrain.Heat < 20f && idleDrain.Heat > 0f);

        clean.Reward(100f);
        var beforeHit = clean.Heat;
        clean.TakeDamage();
        Check("taking damage costs a chunk of heat", clean.Heat < beforeHit - 10f);
        Check("...and marks the encounter as no longer clean", clean.TookDamageThisEncounter);

        var bonusClean = new HeatMeter();
        bonusClean.Reward(0f);
        Check("a clean encounter earns its bonus",
            bonusClean.Multiplier(cleanEncounterBonus: 0.1f) > bonusClean.Multiplier(0f));
        bonusClean.TakeDamage();
        Check("...and a damaged one does not",
            Mathf.IsEqualApprox(bonusClean.Multiplier(0.1f), bonusClean.Multiplier(0f)));

        var carry = new HeatMeter();
        carry.Reward(100f);
        carry.TakeDamage();
        carry.EndEncounter();
        Check("heat carries over between encounters, but only partly",
            carry.Heat > 0f && carry.Heat < 100f);
        Check("...and the clean flag resets", !carry.TookDamageThisEncounter);

        var reinforce = new HeatMeter();
        reinforce.Reward(150f);
        Check("heat above the threshold buys mid-encounter reinforcements",
            reinforce.BonusPoints(threshold: 50f, pointsPerHeat: 2f) == 200);
        Check("...and below it buys nothing",
            reinforce.BonusPoints(threshold: 500f, pointsPerHeat: 2f) == 0);

        reinforce.Reset();
        Check("Reset clears heat and the clean flag",
            Mathf.IsZeroApprox(reinforce.Heat) && !reinforce.TookDamageThisEncounter);

        var idle = new HeatMeter();
        idle.Tick(0.0);
        Check("a zero-length tick changes nothing", Mathf.IsZeroApprox(idle.Heat));

        // -------------------------------------------------------- end-to-end plan
        var director = new ArchetypeDiversity();
        var full = EncounterPlanner.Plan(step: 6, Roster, Lowest, curve, plan, director);
        Check("planning an encounter yields chunks", full.Count > 0);
        Check("...that spend within their budgets", full.All(c => c.Spent <= c.Budget));
        Check("...and pick only eligible archetypes",
            full.SelectMany(c => c.Picks).All(id => id is "grunt" or "brute"));

        var hot = new HeatMeter();
        hot.Reward(200f);
        var scaled = EncounterPlanner.Plan(6, Roster, Lowest, curve, plan, null, hot.Multiplier());
        var baseline = EncounterPlanner.Plan(6, Roster, Lowest, curve, plan, null, 1f);
        Check("a hot player gets a bigger encounter",
            scaled.Sum(c => c.Budget) > baseline.Sum(c => c.Budget));

        var zeroed = EncounterPlanner.Plan(6, Roster, Lowest, multiplier: 0f);
        Check("a zero multiplier yields an empty encounter rather than a negative budget",
            zeroed.All(c => c.Budget == 0 && c.Picks.Count == 0));

        Check("default curve and plan structs are substituted, not used zeroed",
            EncounterPlanner.Plan(3, Roster, Lowest).Sum(c => c.Budget) > 0);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
