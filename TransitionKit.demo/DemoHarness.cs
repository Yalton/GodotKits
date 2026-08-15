using Godot;
using System;
using System.Linq;
using TransitionKit;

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

    public override async void _Ready()
    {
        var t = TransitionManager.Instance;

        Check("autoload singleton resolves", t != null);
        if (t != null)
        {
            var black = t.GetNodeOrNull<ColorRect>("BlackColorRect");
            var kaleido = t.GetNodeOrNull<ColorRect>("MapTransition");

            Check("overlay scene wires up its two rects",
                black != null && kaleido != null);

            await t.FadeToBlack();
            Check("fade to black drives the overlay fully opaque",
                black != null && Mathf.IsEqualApprox(black.Color.A, 1.0f));

            bool messageThrew = false;
            try { await t.ShowTransitionMessage("[center]Smoke Test[/center]"); }
            catch (Exception e) { messageThrew = true; GD.Print($"  threw: {e.Message}"); }
            Check("transition message completes without throwing", !messageThrew);

            await t.FadeFromBlack();
            Check("fade from black returns the overlay to transparent",
                black != null && Mathf.IsEqualApprox(black.Color.A, 0f));

            await t.FadeToKaleidoscope();
            Check("kaleidoscope becomes visible",
                kaleido != null && kaleido.Visible);

            await t.FadeFromKaleidoscope();
            Check("kaleidoscope is hidden again",
                kaleido != null && !kaleido.Visible);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
