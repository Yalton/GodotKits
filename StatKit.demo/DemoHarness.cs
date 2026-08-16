#nullable enable
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using StatKit;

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
        // ---------------------------------------------------------- flat modifiers
        var sheet = new StatSheet();
        sheet.Add("boots", StatModifier.Flat("speed", 2f, "boots"));
        Check("a flat modifier adds to the base", Mathf.IsEqualApprox(sheet.Compute("speed", 5f), 7f));
        Check("an unrelated stat is untouched", Mathf.IsEqualApprox(sheet.Compute("armour", 3f), 3f));

        sheet.Add("greaves", StatModifier.Flat("speed", 1f, "greaves"));
        Check("flat modifiers sum", Mathf.IsEqualApprox(sheet.Compute("speed", 5f), 8f));

        // ---------------------------------------------------- percentage modifiers
        var pct = new StatSheet();
        pct.Add("rage", StatModifier.Percent("damage", 0.2f, "rage"));
        Check("a percentage scales the base", Mathf.IsEqualApprox(pct.Compute("damage", 100f), 120f));

        pct.Add("focus", StatModifier.Percent("damage", 0.3f, "focus"));
        Check("percentages stack additively (+20% and +30% is x1.5, not x1.56)",
            Mathf.IsEqualApprox(pct.Compute("damage", 100f), 150f));

        pct.Add("negative", StatModifier.Percent("damage", -0.5f, "curse"));
        Check("a negative percentage reduces", Mathf.IsEqualApprox(pct.Compute("damage", 100f), 100f));

        var mixed = new StatSheet();
        mixed.Add("f", StatModifier.Flat("damage", 10f, "s"));
        mixed.Add("p", StatModifier.Percent("damage", 0.5f, "s"));
        Check("flat is applied to the base before percentages scale the result",
            Mathf.IsEqualApprox(mixed.Compute("damage", 100f), 165f));

        // --------------------------------------------------------- the zero base rule
        var zero = new StatSheet();
        zero.Add("leech", StatModifier.Percent("lifesteal", 0.05f, "item"));
        Check("a percentage on a zero-base stat establishes a value instead of scaling nothing",
            Mathf.IsEqualApprox(zero.Compute("lifesteal", 0f), 0.05f));

        zero.Add("leech2", StatModifier.Percent("lifesteal", 1f, "item2"));
        Check("...and a later one compounds onto what the first established",
            Mathf.IsEqualApprox(zero.Compute("lifesteal", 0f), 0.1f));

        var cancelled = new StatSheet();
        cancelled.Add("up", StatModifier.Flat("crit", 5f, "a"));
        cancelled.Add("down", StatModifier.Flat("crit", -5f, "b"));
        cancelled.Add("scale", StatModifier.Percent("crit", 0.5f, "c"));
        Check("a base plus flats that cancel to zero also takes the establishing rule",
            Mathf.IsEqualApprox(cancelled.Compute("crit", 0f), 0.5f));

        Check("a stat with no modifiers is its base value",
            Mathf.IsEqualApprox(new StatSheet().Compute("anything", 42f), 42f));

        // -------------------------------------------------------- add / refresh rules
        var dedupe = new StatSheet();
        Check("adding a modifier reports that it was added",
            dedupe.Add("buff", StatModifier.Percent("damage", 0.5f, "src"), 5f));
        Check("adding the same id again is refused rather than stacking",
            !dedupe.Add("buff", StatModifier.Percent("damage", 0.5f, "src"), 5f));
        Check("...so the effect applies once", Mathf.IsEqualApprox(dedupe.Compute("damage", 100f), 150f));
        Check("one modifier is tracked", dedupe.Count == 1 && dedupe.TemporaryCount == 1);
        Check("Has reports membership", dedupe.Has("buff") && !dedupe.Has("nope"));

        dedupe.Tick(3.0);
        dedupe.Add("buff", StatModifier.Percent("damage", 0.5f, "src"), 5f);   // refresh
        var stillThere = dedupe.Tick(3.0);
        Check("re-adding a temporary modifier refreshes its duration rather than stacking it",
            stillThere.Count == 0 && dedupe.Has("buff"));

        // ------------------------------------------------------------ expiry
        var timed = new StatSheet();
        timed.Add("haste", StatModifier.Percent("speed", 1f, "potion"), durationSeconds: 2f);
        timed.Add("forever", StatModifier.Flat("speed", 1f, "boots"));

        Check("nothing expires before its duration", timed.Tick(1.0).Count == 0);
        Check("...and the modifier is still applied",
            Mathf.IsEqualApprox(timed.Compute("speed", 4f), 10f));

        var expired = timed.Tick(1.5);
        Check("a temporary modifier expires when its duration runs out", expired.Count == 1);
        Check("...reporting both its id and the stat it affected, so only that stat needs refreshing",
            expired[0].ModifierId == "haste" && expired[0].StatName == "speed");
        Check("...and it stops applying", Mathf.IsEqualApprox(timed.Compute("speed", 4f), 5f));
        Check("a permanent modifier survives", timed.Has("forever") && timed.Count == 1);
        Check("nothing temporary is left", timed.TemporaryCount == 0);

        Check("ticking with nothing temporary allocates nothing and reports nothing",
            timed.Tick(10.0).Count == 0);

        var many = new StatSheet();
        many.Add("a", StatModifier.Flat("s", 1f, "x"), 1f);
        many.Add("b", StatModifier.Flat("s", 1f, "x"), 1f);
        Check("several modifiers can expire on the same tick", many.Tick(2.0).Count == 2);

        // -------------------------------------------------------------- by source
        var equipped = new StatSheet();
        equipped.Add("sword_dmg", StatModifier.Percent("damage", 0.1f, "sword"));
        equipped.Add("sword_spd", StatModifier.Percent("speed", -0.05f, "sword"));
        equipped.Add("ring_dmg", StatModifier.Percent("damage", 0.2f, "ring"));

        Check("removing by source drops every modifier that source granted",
            equipped.RemoveAllFromSource("sword") == 2);
        Check("...and leaves the others alone",
            equipped.Count == 1 && Mathf.IsEqualApprox(equipped.Compute("damage", 100f), 120f));
        Check("removing an unknown source removes nothing",
            equipped.RemoveAllFromSource("nothing") == 0);

        Check("removing by id reports whether it was there",
            equipped.Remove("ring_dmg") && !equipped.Remove("ring_dmg"));

        var cleared = new StatSheet();
        cleared.Add("a", StatModifier.Flat("s", 1f, "x"), 5f);
        cleared.Add("b", StatModifier.Flat("s", 1f, "y"));
        cleared.Clear();
        Check("Clear drops everything, temporary and permanent",
            cleared.Count == 0 && cleared.TemporaryCount == 0);

        // -------------------------------------------------------------- ComputeAll
        var sheetAll = new StatSheet();
        sheetAll.Add("m1", StatModifier.Flat("hp", 20f, "s"));
        sheetAll.Add("m2", StatModifier.Percent("speed", 0.5f, "s"));
        var computed = sheetAll.ComputeAll(new Dictionary<string, float>
        {
            ["hp"] = 100f, ["speed"] = 4f, ["armour"] = 3f,
        });
        Check("ComputeAll folds every supplied stat",
            Mathf.IsEqualApprox(computed["hp"], 120f)
            && Mathf.IsEqualApprox(computed["speed"], 6f)
            && Mathf.IsEqualApprox(computed["armour"], 3f));
        Check("...and returns exactly the stats it was given", computed.Count == 3);

        // ------------------------------------------------------------------ guards
        Check("an empty modifier id is rejected rather than silently colliding",
            Throws<ArgumentException>(() => new StatSheet().Add("", StatModifier.Flat("s", 1f))));
        Check("ComputeAll rejects a null stat set",
            Throws<ArgumentNullException>(() => new StatSheet().ComputeAll(null!)));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }
}
