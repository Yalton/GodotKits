#nullable enable
using Godot;
using System.Collections.Generic;
using System.Linq;
using ProcGenItemKit;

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

    /// <summary>A roll source with scripted values, so every roll in this harness is exact
    /// rather than statistical.</summary>
    private sealed class Scripted : IRollSource
    {
        private readonly Queue<int> _ints;
        private readonly Queue<float> _floats;
        public Scripted(int[]? ints = null, float[]? floats = null)
        {
            _ints = new Queue<int>(ints ?? System.Array.Empty<int>());
            _floats = new Queue<float>(floats ?? System.Array.Empty<float>());
        }
        public int NextInt(int min, int max) => _ints.Count > 0 ? _ints.Dequeue() : min;
        public float NextFloat(float min, float max) => _floats.Count > 0 ? _floats.Dequeue() : min;
    }

    private static readonly TriggerDef[] Triggers =
    {
        new("on_attach", PowerMultiplier: 1.8f, Weight: 10, IsPermanent: true),
        new("on_hit", PowerMultiplier: 2.2f, Weight: 10),
        new("on_kill", PowerMultiplier: 1.4f, Weight: 10),
    };

    private static readonly ConditionDef[] Conditions =
    {
        new("while_low_health", Weight: 10, PowerMultiplier: 1.5f),
    };

    private static readonly ActionDef[] Actions =
    {
        new("ignite", Weight: 10),
        new("add_damage", Weight: 10, IsStatModifier: true),
    };

    private static readonly QualityTier Common = new("common", 1f, 1f, 1, 1);

    public override void _Ready()
    {
        // ------------------------------------------------------------ magnitude maths
        // permanent? no (0.9 >= 0.5) -> trigger pick 2 lands on on_hit -> action pick 1 ->
        // condition? no (0.9) -> base value 1.0 -> 1.0 * 2.2 = 2.2
        var roller = new ItemRoller(Triggers, Conditions, Actions,
            new RollSettings(ConditionChance: 0.5f, PermanentChance: 0.5f,
                             StatModWeightMultiplierOnActive: 0.25f));

        var onHit = roller.RollAffix(Common,
            new Scripted(ints: new[] { 11, 1 }, floats: new[] { 0.9f, 0.9f, 1f }));
        Check("an affix's magnitude is scaled by its trigger's power multiplier",
            onHit is { } a && Mathf.IsEqualApprox(a.Magnitude, 2.2f) && a.TriggerId == "on_hit");

        // condition? yes (0.1 < 0.5) -> 1.0 * 2.2 * 1.5 = 3.3
        var conditioned = roller.RollAffix(Common,
            new Scripted(ints: new[] { 11, 1, 1 }, floats: new[] { 0.9f, 0.1f, 1f }));
        Check("a condition scales magnitude further, since it fires less often",
            conditioned is { } c && Mathf.IsEqualApprox(c.Magnitude, 3.3f)
            && c.ConditionId == "while_low_health");

        // ------------------------------------------------------- permanent vs active
        var permanent = roller.RollAffix(Common,
            new Scripted(ints: new[] { 1, 1 }, floats: new[] { 0.1f, 0.9f, 1f }));
        Check("a permanent roll picks a permanent trigger",
            permanent is { IsPermanent: true, TriggerId: "on_attach" });

        var active = roller.RollAffix(Common,
            new Scripted(ints: new[] { 11, 1 }, floats: new[] { 0.9f, 0.9f, 1f }));
        Check("an active roll picks a non-permanent trigger",
            active is { IsPermanent: false });

        // With an active trigger, add_damage (a stat modifier) is weighted 10 * 0.25 = 2.5 -> 3,
        // so bands are ignite 1-10 and add_damage 11-13.
        var suppressed = roller.RollAffix(Common,
            new Scripted(ints: new[] { 11, 10 }, floats: new[] { 0.9f, 0.9f, 1f }));
        Check("a stat-modifier action is suppressed on an active trigger",
            suppressed is { ActionId: "ignite" });
        var stillPossible = roller.RollAffix(Common,
            new Scripted(ints: new[] { 11, 13 }, floats: new[] { 0.9f, 0.9f, 1f }));
        Check("...suppressed, never excluded — it stays possible and therefore interesting",
            stillPossible is { ActionId: "add_damage" });

        // On a permanent trigger it keeps its full weight: bands are 1-10 and 11-20.
        var unsuppressed = roller.RollAffix(Common,
            new Scripted(ints: new[] { 1, 11 }, floats: new[] { 0.1f, 0.9f, 1f }));
        Check("on a permanent trigger a stat modifier keeps its full weight",
            unsuppressed is { ActionId: "add_damage", IsPermanent: true });

        Check("a weight that would round to zero is floored at one, never to impossible",
            new ItemRoller(Triggers, Conditions, new[] { new ActionDef("only_stat", 1, true) },
                    new RollSettings(0f, 0f, 0.01f))
                .RollAffix(Common, new Scripted(new[] { 11, 1 }, new[] { 0.9f, 0.9f, 1f }))
                is { ActionId: "only_stat" });

        // ----------------------------------------------------------------- affix count
        var threeToFive = new QualityTier("rare", 1f, 2f, 3, 5);
        Check("affix count is rolled within the tier's range",
            roller.RollAffixCount(threeToFive, new Scripted(new[] { 4 })) == 4);
        Check("a fixed range needs no roll",
            roller.RollAffixCount(new QualityTier("t", 1f, 1f, 2, 2), new Scripted()) == 2);
        Check("an inverted range is clamped rather than throwing",
            roller.RollAffixCount(new QualityTier("bad", 1f, 1f, 5, 2), new Scripted(new[] { 5 })) == 5);
        Check("a negative minimum is clamped to zero",
            roller.RollAffixCount(new QualityTier("neg", 1f, 1f, -3, 0), new Scripted()) == 0);

        // -------------------------------------------------------------------- Roll
        var item = roller.Roll(threeToFive,
            new Scripted(new[] { 3, 11, 1, 11, 1, 11, 1 },
                         new[] { 0.9f, 0.9f, 1f, 0.9f, 0.9f, 1f, 0.9f, 0.9f, 1f }));
        Check("rolling an item produces the rolled number of affixes", item.Affixes.Count == 3);
        Check("...and reports its tier", item.TierId == "rare");

        var emptyTables = new ItemRoller(System.Array.Empty<TriggerDef>(), Conditions, Actions);
        Check("tables that cannot produce an affix yield an empty item rather than throwing",
            emptyTables.Roll(Common, new Scripted(new[] { 1 })).IsEmpty);

        Check("default RollSettings are replaced with usable ones rather than zeroing everything",
            new ItemRoller(Triggers, Conditions, Actions).Settings.PermanentChance > 0f);

        // ------------------------------------------------------------- NameComposer
        var names = new NameComposer()
            .AddAdjectives("ignite", "Scorching")
            .AddAdjectives("add_damage", "Honed")
            .AddNouns("rare", "Module")
            .AddFallbackNouns("Fragment");

        var fiery = new RolledItem("rare", new[]
        {
            new RolledAffix("on_hit", null, "add_damage", 2f, false),
            new RolledAffix("on_hit", null, "ignite", 9f, false),
        });
        Check("the name comes from the item's strongest affix, not a random one",
            names.Compose(fiery, new Scripted(new[] { 0, 0 })) == "Scorching Module");

        var unknownAction = new RolledItem("rare", new[]
        {
            new RolledAffix("on_hit", null, "mystery", 9f, false),
        });
        Check("an action with no registered adjective contributes none, leaving a bare noun",
            names.Compose(unknownAction, new Scripted(new[] { 0 })) == "Module");
        Check("an item with no affixes gets a bare noun",
            names.Compose(new RolledItem("rare", System.Array.Empty<RolledAffix>()),
                new Scripted(new[] { 0 })) == "Module");
        Check("a tier with no nouns of its own falls back",
            names.Compose(new RolledItem("legendary", System.Array.Empty<RolledAffix>()),
                new Scripted(new[] { 0 })) == "Fragment");

        // --------------------------------------------------------------- ItemFusion
        var left = new RolledItem("common", new[]
        {
            new RolledAffix("on_hit", null, "ignite", 10f, false),
            new RolledAffix("on_kill", null, "add_damage", 4f, false),
        });
        var right = new RolledItem("common", new[]
        {
            new RolledAffix("on_attach", null, "add_damage", 8f, true),
        });

        var fusedTier = new QualityTier("fused", 1f, 1f, 3, 3);
        var fused = ItemFusion.Fuse(left, right, fusedTier, new Scripted());
        Check("fusion draws from both parents", fused.Affixes.Count == 3);
        Check("...alternating, so neither parent is merely absorbed",
            fused.Affixes[0].ActionId == "ignite" && fused.Affixes[1].TriggerId == "on_attach");
        Check("...and reports the result tier", fused.TierId == "fused");

        var capped = ItemFusion.Fuse(left, right, new QualityTier("small", 1f, 1f, 1, 1), new Scripted());
        Check("the result tier's ceiling caps the fusion",
            capped.Affixes.Count == 1 && Mathf.IsEqualApprox(capped.Affixes[0].Magnitude, 10f));

        var dupA = new RolledItem("common", new[] { new RolledAffix("on_hit", null, "ignite", 10f, false) });
        var dupB = new RolledItem("common", new[] { new RolledAffix("on_hit", null, "ignite", 6f, false) });
        var stacked = ItemFusion.Fuse(dupA, dupB, fusedTier, new Scripted(), stackBonus: 0.5f);
        Check("matching effects merge rather than occupying two slots",
            stacked.Affixes.Count == 1);
        Check("...folding half the weaker magnitude into the stronger",
            Mathf.IsEqualApprox(stacked.Affixes[0].Magnitude, 13f));
        Check("a zero stack bonus discards the duplicate entirely",
            Mathf.IsEqualApprox(
                ItemFusion.Fuse(dupA, dupB, fusedTier, new Scripted(), 0f).Affixes[0].Magnitude, 10f));

        var condA = new RolledItem("common", new[] { new RolledAffix("on_hit", "while_low_health", "ignite", 10f, false) });
        Check("the condition is not part of effect identity — same effect, different uptime",
            ItemFusion.Fuse(condA, dupB, fusedTier, new Scripted()).Affixes.Count == 1);

        var empty = new RolledItem("common", System.Array.Empty<RolledAffix>());
        Check("fusing with an empty item keeps the other's affixes",
            ItemFusion.Fuse(left, empty, fusedTier, new Scripted()).Affixes.Count == 2);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
