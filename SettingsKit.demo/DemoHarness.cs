using Godot;
using System.Linq;
using SettingsKit;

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
        var s = SettingsManager.Instance;

        Check("autoload singleton resolves", s != null);
        if (s != null)
        {
            s.SetMasterVolume(80f);
            Check("master volume round-trips",
                Mathf.IsEqualApprox(s.GetMasterVolume(), 80f));

            Check("creates the Music bus when absent",
                AudioServer.GetBusIndex("Music") >= 0);
            Check("creates the SFX bus when absent",
                AudioServer.GetBusIndex("SFX") >= 0);
            Check("creates the Ambience bus when absent",
                AudioServer.GetBusIndex("Ambience") >= 0);

            s.SetMouseSensitivity(2.5f);
            Check("mouse sensitivity round-trips",
                Mathf.IsEqualApprox(s.GetMouseSensitivity(), 2.5f));

            // SetVsync exercises the DisplayServer call path (must not throw under
            // --headless), but its round trip isn't assertable here: Godot's
            // headless dummy DisplayServer hard-codes window_get_vsync_mode() to
            // always report VSYNC_ENABLED regardless of what was set (confirmed via
            // an isolated GDScript repro: window_set_vsync_mode(VSYNC_DISABLED)
            // followed by window_get_vsync_mode() still returns 1/Enabled). That's
            // an engine limitation of the headless display driver, not a
            // SettingsManager defect, so the round-trip check below uses
            // SetResolution/GetCurrentResolution instead, which round-trips through
            // the config cache rather than live window state.
            s.SetVsync(false);

            Check("offers at least one resolution",
                s.GetAvailableResolutions().Length > 0);

            var testResolution = new Vector2I(1600, 900);
            s.SetResolution(testResolution);
            Check("resolution round-trips",
                s.GetCurrentResolution() == testResolution);

            s.ResetToDefaults();
            // SettingsManager.cs defines DEFAULT_MASTER_VOLUME = 100.0f (see
            // ResetToDefaults()/ApplyDefaults() around line 268-276), so a real
            // reset lands master volume at exactly 100, not merely "away from 80".
            Check("reset restores master volume to the default (100)",
                Mathf.IsEqualApprox(s.GetMasterVolume(), 100f));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
