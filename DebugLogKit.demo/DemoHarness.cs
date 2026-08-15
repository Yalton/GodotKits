using Godot;
using System;
using System.Linq;
using DebugLogKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;
    private bool _sawSignal;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        var d = DebugLogger.Instance;

        Check("autoload singleton resolves", d != null);
        if (d != null)
        {
            d.DisableFileWriting = true;

            d.DebugEnabledChanged += _ => _sawSignal = true;
            d.DebugEnabled = !d.DebugEnabled;
            Check("DebugEnabled emits DebugEnabledChanged instead of touching DebugDraw3D",
                _sawSignal);

            d.RegisterModule("SmokeTest", defaultEnabled: true);
            Check("registered module reports enabled", d.IsModuleEnabled("SmokeTest"));

            d.SetModuleEnabled("SmokeTest", false);
            Check("module can be disabled", !d.IsModuleEnabled("SmokeTest"));

            d.SetModuleEnabled("SmokeTest", true);
            bool logThrew = false;
            try
            {
                d.Debug("SmokeTest", "debug line");
                d.Warning("SmokeTest", "warning line");
                d.Error("SmokeTest", "error line");
            }
            catch (Exception e)
            {
                logThrew = true;
                GD.Print($"  threw: {e.Message}");
            }
            Check("logging through a registered module does not throw", !logThrew);

            d.UnregisterModule("SmokeTest");
            Check("unregistered module reports disabled", !d.IsModuleEnabled("SmokeTest"));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
