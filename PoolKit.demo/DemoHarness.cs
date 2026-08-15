using Godot;
using System.Linq;
using PoolKit;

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
        var pool = new TestPool(this, budget: 4);
        pool.PreWarm();

        var first = pool.Acquire();
        Check("Acquire returns a node", first != null);

        // Hard-won behaviour #1: Acquire detaches from the pool owner, so the
        // caller can AddChild without Godot rejecting "node already has a parent".
        Check("an acquired node has no parent, so the caller can reparent it",
            first.GetParent() == null);

        bool addChildThrew = false;
        try { AddChild(first); }
        catch { addChildThrew = true; }
        Check("the caller can AddChild an acquired node without error", !addChildThrew);

        RemoveChild(first);
        pool.Release(first);

        // Hard-won behaviour #2: Release hides the node, or released sprites
        // freeze on-screen at their last position.
        Check("a released node is hidden",
            first is CanvasItem ci && !ci.Visible);

        Check("Release calls Reset via the IPoolable interface",
            first is PooledThing pt && pt.ResetCount == 1);

        // Double-release guard: releasing an already-idle node again must not push
        // it onto the idle stack twice, or two callers could Acquire() the same node.
        pool.Release(first);
        var dup1 = pool.Acquire();
        var dup2 = pool.Acquire();
        Check("double-releasing a node doesn't hand it to two callers", dup1 != dup2);
        pool.Release(dup2);
        pool.Release(dup1);

        var reused = pool.Acquire();
        Check("a released node is handed back out again", reused == first);
        pool.Release(reused);

        var taken = Enumerable.Range(0, 4).Select(_ => pool.Acquire()).ToList();
        Check("the pool serves its whole budget", taken.All(n => n != null));
        Check("the pool still serves past its budget rather than returning null",
            pool.Acquire() != null);
        foreach (var n in taken) pool.Release(n);

        Check("the autoload singleton resolves", ObjectPools.Instance != null);
        Check("ParticleScene is an export, not a hardcoded path",
            ObjectPools.Instance.ParticleScene == null);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
