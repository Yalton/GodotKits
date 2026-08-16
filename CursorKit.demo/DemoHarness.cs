using Godot;
using System.Linq;
using CursorKit;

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
        var m = InputModeManager.Instance;

        Check("autoload singleton resolves", m != null);
        if (m != null)
        {
            InputMode baseline = m.CurrentMode;

            int changes = 0;
            m.ModeChanged += _ => changes++;

            m.Push(InputMode.Captured);
            Check("push makes the pushed mode current",
                m.CurrentMode == InputMode.Captured);
            Check("push emits ModeChanged", changes == 1);

            m.Push(InputMode.Visible);
            Check("a second push wins over the first",
                m.CurrentMode == InputMode.Visible);

            m.Pop();
            Check("pop restores the mode beneath, not the baseline",
                m.CurrentMode == InputMode.Captured);

            m.Pop();
            Check("popping the last entry returns to the baseline",
                m.CurrentMode == baseline);

            // The autoload's _Ready boots with Push(InputMode.Visible), so the
            // "baseline" observed above is stack depth 1, not an empty stack —
            // one more (untracked) Pop is needed to actually empty it before
            // the guarded no-op path can be exercised.
            m.Pop();

            int beforeStray = changes;
            m.Pop();
            Check("popping an empty stack is safe and changes nothing",
                m.CurrentMode == baseline && changes == beforeStray);

            // RegisterOverlay/UnregisterOverlay only maintain a private
            // overlay-pair counter compared against stack depth by a
            // [Conditional("DEBUG")] invariant check that logs a
            // GD.PushWarning on drift. There is no public getter for the
            // counter and the pair does not itself touch CurrentMode or
            // Input.MouseMode, so there is genuinely nothing else to assert
            // on here beyond the round-trip not throwing.
            bool overlayThrew = false;
            try { m.RegisterOverlay(); m.UnregisterOverlay(); }
            catch (System.Exception e) { overlayThrew = true; GD.Print($"  threw: {e.Message}"); }
            Check("overlay register/unregister round-trips without throwing", !overlayThrew);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
