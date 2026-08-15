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
