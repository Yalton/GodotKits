#nullable enable
using Godot;
using Godot.Collections;
using System.Collections.Generic;
using System.Linq;
using WfcKit;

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

    /// <summary>
    /// The seam that makes this testable: a grid backed by a dictionary rather than a
    /// GridMap, so the whole algorithm runs headless with no editor and no scene.
    /// </summary>
    private sealed class FakeGrid : IWfcGrid
    {
        private readonly System.Collections.Generic.Dictionary<Vector3I, (int Id, int Rot)> _cells = new();

        public int GetCell(Vector3I cell) => _cells.TryGetValue(cell, out var v) ? v.Id : -1;
        public int GetCellOrientation(Vector3I cell) => _cells.TryGetValue(cell, out var v) ? v.Rot : 0;

        public void SetCell(Vector3I cell, int id, int orientation = 0)
        {
            if (id < 0) _cells.Remove(cell);
            else _cells[cell] = (id, orientation);
        }

        public int Filled => _cells.Count;
        public IEnumerable<int> Ids => _cells.Values.Select(v => v.Id);
    }

    /// <summary>Two tiles that may sit beside themselves and each other, on every face.</summary>
    private static (MeshLibDefiner Definer, MeshLibRuleSet Rules) BuildTileSet(
        float weightA = 1f, float weightB = 1f)
    {
        var definer = new MeshLibDefiner();
        definer.Items.Add(new MeshLibItem { ObjectName = "a", Weight = weightA, StarterTile = true });
        definer.Items.Add(new MeshLibItem { ObjectName = "b", Weight = weightB, StarterTile = true });

        var rules = new MeshLibRuleSet();
        foreach (var id in new[] { 0, 1 })
        {
            var rule = rules.AddGetItem(id, definer.Items[id], 0);
            foreach (WfcFace face in System.Enum.GetValues<WfcFace>())
            {
                rule.AddItem(face, 0, definer.Items[0], 0);
                rule.AddItem(face, 1, definer.Items[1], 0);
            }
        }
        return (definer, rules);
    }

    private static RandomNumberGenerator Seeded(ulong seed = 12345)
    {
        var rng = new RandomNumberGenerator();
        rng.Seed = seed;
        return rng;
    }

    public override void _Ready()
    {
        // ------------------------------------------------------------- resources
        var item = new MeshLibItem { ObjectName = "wall", Weight = 2f, IgnoreRotation = false };
        var rule = new MeshLibRule { Id = 3 };

        rule.AddItem(WfcFace.Front, 7, item, rotation: 0);
        Check("adding a permitted neighbour records it on that face",
            rule.Front.Count == 1 && rule.Front[0].Id == 7);
        Check("...carrying the item's name and weight",
            rule.Front[0].ObjectName == "wall" && Mathf.IsEqualApprox(rule.Front[0].Weight, 2f));
        Check("...and only on that face", rule.Back.Count == 0 && rule.Up.Count == 0);

        rule.AddItem(WfcFace.Front, 7, item, rotation: 0);
        Check("recording the same neighbour twice is deduplicated", rule.Front.Count == 1);

        rule.AddItem(WfcFace.Front, 7, item, rotation: 1);
        Check("a rotation-sensitive tile records each rotation separately", rule.Front.Count == 2);

        var symmetric = new MeshLibItem { ObjectName = "floor", IgnoreRotation = true };
        var symRule = new MeshLibRule { Id = 0 };
        symRule.AddItem(WfcFace.Up, 5, symmetric, 0);
        symRule.AddItem(WfcFace.Up, 5, symmetric, 1);
        symRule.AddItem(WfcFace.Up, 5, symmetric, 2);
        Check("a rotation-agnostic tile collapses every rotation into one rule",
            symRule.Up.Count == 1);

        Check("Face() reaches every face",
            rule.Face(WfcFace.Front) == rule.Front && rule.Face(WfcFace.Up) == rule.Up
            && rule.Face(WfcFace.Down) == rule.Down && rule.Face(WfcFace.Left) == rule.Left);

        // -------------------------------------------------------------- rule set
        var set = new MeshLibRuleSet();
        var made = set.AddGetItem(2, item, rotation: 1);
        Check("AddGetItem creates a rule when there is none",
            set.Items.Count == 1 && made.Id == 2 && made.Rotation == 1);
        Check("...and returns the same one next time",
            set.AddGetItem(2, item, 1) == made && set.Items.Count == 1);

        Check("an unknown tile yields a sentinel that constrains nothing",
            set.GetItem(99, true, 0).Id == -1);

        var symSet = new MeshLibRuleSet();
        var symMade = symSet.AddGetItem(4, symmetric, rotation: 3);
        Check("a rotation-agnostic tile stores one rule at rotation 0", symMade.Rotation == 0);
        Check("...and is found whatever rotation is asked for",
            symSet.GetItem(4, true, 2).Id == 4 && symSet.GetItem(4, true, 0).Id == 4);

        // -------------------------------------------------------------- entropy
        Check("no candidates is zero entropy",
            Mathf.IsZeroApprox(WfcSolver.Entropy(System.Array.Empty<MeshLibRuleItem>())));
        Check("one candidate is zero entropy — nothing is undecided",
            Mathf.IsZeroApprox(WfcSolver.Entropy(new[] { new MeshLibRuleItem { Weight = 1f } })));

        var twoEven = new[] { new MeshLibRuleItem { Weight = 1f }, new MeshLibRuleItem { Weight = 1f } };
        Check("two equal candidates is exactly one bit",
            Mathf.IsEqualApprox(WfcSolver.Entropy(twoEven), 1f));

        var fourEven = Enumerable.Range(0, 4).Select(_ => new MeshLibRuleItem { Weight = 1f }).ToArray();
        Check("four equal candidates is two bits",
            Mathf.IsEqualApprox(WfcSolver.Entropy(fourEven), 2f));

        var lopsided = new[]
        {
            new MeshLibRuleItem { Weight = 99f }, new MeshLibRuleItem { Weight = 1f },
        };
        Check("a lopsided choice is lower entropy than an even one — it is more decided",
            WfcSolver.Entropy(lopsided) < WfcSolver.Entropy(twoEven));
        Check("more options means more entropy",
            WfcSolver.Entropy(fourEven) > WfcSolver.Entropy(twoEven));
        Check("all-zero weights are handled rather than dividing by zero",
            Mathf.IsZeroApprox(WfcSolver.Entropy(new[] { new MeshLibRuleItem { Weight = 0f } })));

        // ------------------------------------------------------------- collapse
        var (definer, rules) = BuildTileSet();
        var grid = new FakeGrid();
        var settings = new WfcSettings
        {
            MapStart = Vector3I.Zero,
            MapEnd = new Vector3I(6, 1, 6),
            AllowUp = false,
        };
        var solver = new WfcSolver(grid, definer, rules, settings, Seeded());

        Check("a solver is not running before Begin", !solver.Running);
        solver.Begin();
        Check("Begin queues the start cell and starts running",
            solver.Running && solver.RemainingCells == 1);

        Check("running to completion finishes rather than hitting the step cap",
            solver.Run(10_000));
        Check("...and stops running", !solver.Running);
        Check("a 6x1x6 area collapses to a full floor", grid.Filled == 36);
        Check("...using only tiles from the set", grid.Ids.All(id => id is 0 or 1));
        Check("...with no conflicts, since every tile allows every other",
            solver.ConflictCount == 0 && solver.LastConflict is null);

        // ------------------------------------------------------- determinism
        var gridA = new FakeGrid();
        var gridB = new FakeGrid();
        var (defA, rulesA) = BuildTileSet();
        var (defB, rulesB) = BuildTileSet();
        new WfcSolver(gridA, defA, rulesA, new WfcSettings { MapEnd = new Vector3I(5, 1, 5), AllowUp = false }, Seeded(777)).Run();
        new WfcSolver(gridB, defB, rulesB, new WfcSettings { MapEnd = new Vector3I(5, 1, 5), AllowUp = false }, Seeded(777)).Run();
        Check("the same seed collapses to the same map",
            Enumerable.Range(0, 5).SelectMany(x => Enumerable.Range(0, 5)
                .Select(z => gridA.GetCell(new Vector3I(x, 0, z)) == gridB.GetCell(new Vector3I(x, 0, z))))
                .All(same => same));

        // --------------------------------------------------- weights are honoured
        // The source truncated weights to int when building its pick pool, so a tile at
        // weight 0.2 could never be chosen at all. Here it is merely rare.
        var (rareDef, rareRules) = BuildTileSet(weightA: 1f, weightB: 0.2f);
        var rareGrid = new FakeGrid();
        new WfcSolver(rareGrid, rareDef, rareRules,
            new WfcSettings { MapEnd = new Vector3I(12, 1, 12), AllowUp = false }, Seeded(4242)).Run();
        var bCount = rareGrid.Ids.Count(id => id == 1);
        Check("a sub-1.0 weight is rare but still reachable — not silently impossible",
            bCount > 0);
        Check("...and rarer than the heavier tile", bCount < rareGrid.Ids.Count(id => id == 0));

        // ------------------------------------------------------------ conflicts
        // Two tiles that refuse each other entirely, with no self-adjacency either.
        var strictDef = new MeshLibDefiner();
        strictDef.Items.Add(new MeshLibItem { ObjectName = "x", StarterTile = true });
        strictDef.Items.Add(new MeshLibItem { ObjectName = "y", StarterTile = false });
        var strictRules = new MeshLibRuleSet();
        strictRules.AddGetItem(0, strictDef.Items[0], 0);   // no permitted neighbours at all
        strictRules.AddGetItem(1, strictDef.Items[1], 0);

        var strictGrid = new FakeGrid();
        var strictSolver = new WfcSolver(strictGrid, strictDef, strictRules,
            new WfcSettings { MapEnd = new Vector3I(4, 1, 4), AllowUp = false }, Seeded());
        strictSolver.Begin();
        strictSolver.Run();
        Check("a tile set that permits nothing places only the seed and then stops",
            strictGrid.Filled == 1 && !strictSolver.Running);

        // ---------------------------------------------------------- clear area
        var dirty = new FakeGrid();
        for (var x = 0; x < 3; x++)
        for (var z = 0; z < 3; z++)
            dirty.SetCell(new Vector3I(x, 0, z), 0);
        dirty.SetCell(new Vector3I(50, 0, 50), 1);          // outside the generation area

        new WfcSolver(dirty, definer, rules,
            new WfcSettings { MapEnd = new Vector3I(3, 1, 3) }, Seeded()).ClearArea();
        Check("clearing empties the generation area", dirty.GetCell(Vector3I.Zero) == -1);
        Check("...and leaves cells outside it alone",
            dirty.GetCell(new Vector3I(50, 0, 50)) == 1 && dirty.Filled == 1);

        // ------------------------------------------------------ sorting modes
        foreach (var mode in new[] { WfcSortingMode.Entropy, WfcSortingMode.Xzy, WfcSortingMode.None })
        {
            var modeGrid = new FakeGrid();
            var (d, r) = BuildTileSet();
            var ok = new WfcSolver(modeGrid, d, r, new WfcSettings
            {
                MapEnd = new Vector3I(4, 1, 4), AllowUp = false, Sorting = mode,
            }, Seeded()).Run();
            Check($"sorting mode {mode} fills the area", ok && modeGrid.Filled == 16);
        }

        // ------------------------------------------------------- vertical growth
        var tallGrid = new FakeGrid();
        var (tallDef, tallRules) = BuildTileSet();
        new WfcSolver(tallGrid, tallDef, tallRules, new WfcSettings
        {
            MapEnd = new Vector3I(3, 3, 3), AllowUp = true,
        }, Seeded()).Run();
        Check("allowing upward growth fills the volume, not just one layer",
            tallGrid.Filled > 9);

        var flatGrid = new FakeGrid();
        var (flatDef, flatRules) = BuildTileSet();
        new WfcSolver(flatGrid, flatDef, flatRules, new WfcSettings
        {
            MapEnd = new Vector3I(3, 3, 3), AllowUp = false, AllowDown = false,
        }, Seeded()).Run();
        Check("refusing vertical growth keeps it to the starting layer", flatGrid.Filled == 9);

        // ---------------------------------------------------------- the node
        var node = new WfcMapGenerator();
        Check("the generator node locks generation by default", node.GenerationLock);
        Check("...and locks clearing separately", node.CleanLock);
        Check("...and reports it is not running", !node.IsRunning && node.RemainingCells == 0);

        node.GenerateMap = true;
        Check("an inspector action does nothing while locked", !node.IsRunning);
        Check("...and the action property always reads false, being a button",
            !node.GenerateMap && !node.ClearMap && !node.GenerateRules);
        node.QueueFree();

        // --------------------------------------------------- definer fallbacks
        var lookups = new MeshLibDefiner();
        lookups.Items.Add(new MeshLibItem { ObjectName = "only", Weight = 3f, IgnoreRotation = false });
        Check("definer lookups read the item", Mathf.IsEqualApprox(lookups.GetItemWeight(0), 3f)
            && lookups.GetItemName(0) == "only" && !lookups.GetItemIgnoreRotation(0));
        Check("an out-of-range id falls back rather than throwing",
            Mathf.IsEqualApprox(lookups.GetItemWeight(99), 1f)
            && lookups.GetItemName(-1) == string.Empty
            && lookups.GetItemIgnoreRotation(99));

        lookups.Items.Add(new MeshLibItem { StarterTile = false });
        Check("starter tiles are only those flagged as such",
            lookups.StarterTiles().SequenceEqual(new[] { 0 }));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
