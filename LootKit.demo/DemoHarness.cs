using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using LootKit;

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

    /// <summary>A roll source that returns a scripted sequence, so every weighted decision in
    /// this harness is exact rather than statistical.</summary>
    private sealed class ScriptedRolls
    {
        private readonly Queue<int> _rolls;
        public ScriptedRolls(params int[] rolls) => _rolls = new Queue<int>(rolls);
        public int Next(int min, int max) => _rolls.Count > 0 ? _rolls.Dequeue() : min;
    }

    private static Func<int, int, int> Fixed(int value) => (_, _) => value;

    public override void _Ready()
    {
        // ------------------------------------------------------------- WeightedPick
        var weights = new[] { 10, 20, 30 };  // cumulative bounds: 1-10, 11-30, 31-60
        Check("the first weight band selects index 0", WeightedPick.Index(weights, Fixed(1)) == 0);
        Check("the boundary roll stays inside its band", WeightedPick.Index(weights, Fixed(10)) == 0);
        Check("the next roll crosses into the following band", WeightedPick.Index(weights, Fixed(11)) == 1);
        Check("the top of the range selects the last entry", WeightedPick.Index(weights, Fixed(60)) == 2);

        var withZero = new[] { 0, 5, 0 };
        Check("a zero weight is excluded entirely, not merely made unlikely",
            WeightedPick.Index(withZero, Fixed(1)) == 1 && WeightedPick.Index(withZero, Fixed(5)) == 1);
        Check("a negative weight is excluded too",
            WeightedPick.Index(new[] { -7, 3 }, Fixed(1)) == 1);
        Check("all-zero weights select nothing rather than defaulting to the first entry",
            WeightedPick.Index(new[] { 0, 0, 0 }, Fixed(1)) == -1);
        Check("an empty weight list selects nothing",
            WeightedPick.Index(Array.Empty<int>(), Fixed(1)) == -1);

        // The randRange delegate is asked for exactly the total, once.
        var observedMin = 0;
        var observedMax = 0;
        WeightedPick.Index(weights, (min, max) => { observedMin = min; observedMax = max; return min; });
        Check("the roll is requested over 1..total, so a seeded generator is used once per pick",
            observedMin == 1 && observedMax == 60);

        // ------------------------------------------------------- inverse-cost weighting
        var costs = new[] { 1, 5, 10 };  // weights become 10, 6, 1 -> bands 1-10, 11-16, 17
        Check("the cheapest entry has the widest band",
            WeightedPick.IndexByInverseCost(costs, Fixed(1)) == 0
            && WeightedPick.IndexByInverseCost(costs, Fixed(10)) == 0);
        Check("a mid-cost entry occupies the middle band",
            WeightedPick.IndexByInverseCost(costs, Fixed(11)) == 1);
        Check("the most expensive entry is still reachable rather than impossible",
            WeightedPick.IndexByInverseCost(costs, Fixed(17)) == 2);
        Check("items of equal cost are equally likely",
            WeightedPick.IndexByInverseCost(new[] { 4, 4 }, Fixed(1)) == 0
            && WeightedPick.IndexByInverseCost(new[] { 4, 4 }, Fixed(2)) == 1);
        Check("an empty cost list selects nothing",
            WeightedPick.IndexByInverseCost(Array.Empty<int>(), Fixed(1)) == -1);

        // ------------------------------------------------------------------ Chance
        Check("a zero chance never fires", !WeightedPick.Chance(0, Fixed(1)));
        Check("a full chance always fires, without consuming a roll",
            WeightedPick.Chance(100, (_, _) => throw new InvalidOperationException()));
        Check("a roll at the threshold fires", WeightedPick.Chance(30, Fixed(30)));
        Check("a roll past the threshold does not", !WeightedPick.Chance(30, Fixed(31)));

        // --------------------------------------------------------------- DropTable
        var table = new DropTable<string>()
            .Add("common", 10)
            .Add("rare", 1);
        Check("a table rolls the entry whose band contains the roll",
            table.Roll(Fixed(1)) == "common" && table.Roll(Fixed(11)) == "rare");
        Check("the table reports its entry count", table.Count == 2);

        var disabled = new DropTable<string>().Add("off", 0);
        Check("a table whose entries are all disabled rolls nothing",
            !disabled.TryRoll(Fixed(1), out _));
        Check("...and Roll returns default rather than throwing", disabled.Roll(Fixed(1)) is null);

        Check("an empty table rolls nothing", !new DropTable<int>().TryRoll(Fixed(1), out _));

        // costs 1 and 9 become weights 9 and 1, so the bands are 1-9 and 10.
        var byCost = new DropTable<string>()
            .AddByInverseCost(new[] { "cheap", "pricey" }, item => item == "cheap" ? 1 : 9);
        Check("AddByInverseCost gives the cheap entry nine times the band",
            byCost.Roll(Fixed(1)) == "cheap" && byCost.Roll(Fixed(9)) == "cheap"
            && byCost.Roll(Fixed(10)) == "pricey");

        table.Clear();
        Check("Clear empties the table", table.Count == 0);

        // ---------------------------------------------------------------- DropSpec
        var gold = DropSpec.Quantity(kind: 0, amount: 25);
        Check("a quantity drop carries its amount and no id",
            gold.Amount == 25 && !gold.IsItem);
        var gear = DropSpec.Item(kind: 1, id: "frame_alpha");
        Check("an item drop carries its id and no amount",
            gear.IsItem && gear.Id == "frame_alpha" && gear.Amount == 0);
        var flag = DropSpec.Flag(kind: 2);
        Check("a flag drop is only its kind", !flag.IsItem && flag.Amount == 0 && flag.Kind == 2);

        // --------------------------------------------------------- InventoryCapRule
        Check("below the cap, a pickup displaces nothing",
            InventoryCapRule.ItemToDisplaceOnPickup(1, 2, "active") is null);
        Check("at the cap, a pickup displaces the active item",
            InventoryCapRule.ItemToDisplaceOnPickup(2, 2, "active") == "active");
        Check("over the cap it still displaces rather than refusing",
            InventoryCapRule.ItemToDisplaceOnPickup(5, 2, "active") == "active");
        Check("at the cap with nothing active, it refuses rather than swapping blind",
            InventoryCapRule.ItemToDisplaceOnPickup(2, 2, null) is null
            && InventoryCapRule.ItemToDisplaceOnPickup(2, 2, "") is null);
        Check("that silent-no-op case is reportable, so the prompt does not just re-trigger",
            InventoryCapRule.WouldBeNoOp(2, 2, null)
            && !InventoryCapRule.WouldBeNoOp(1, 2, null)
            && !InventoryCapRule.WouldBeNoOp(2, 2, "active"));

        // ------------------------------------------------ a worked end-to-end roll
        var rolls = new ScriptedRolls(40, 2);   // 40 -> fails a 30% gold chance; 2 -> second gear entry
        Func<int, int, int> scripted = rolls.Next;
        var pool = new DropTable<string>().Add("module_a", 1).Add("module_b", 1);
        var drops = new List<DropSpec>();
        if (WeightedPick.Chance(30, scripted)) drops.Add(DropSpec.Quantity(0, 10));
        else if (pool.TryRoll(scripted, out var picked)) drops.Add(DropSpec.Item(1, picked!));
        Check("a scripted roll walks chance then table and yields one deterministic drop",
            drops.Count == 1 && drops[0].Id == "module_b");

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
