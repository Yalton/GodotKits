using Godot;
using System.Linq;
using BuildIdKit;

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
        GD.Print($"  BuildId = {BuildInfo.BuildId}");
        GD.Print($"  Detail  = {BuildInfo.BuildDetail}");

        Check("Version is non-empty", !string.IsNullOrWhiteSpace(BuildInfo.Version));
        Check("Hash is non-empty", !string.IsNullOrWhiteSpace(BuildInfo.Hash));

        Check("BuildId is Version+Hash",
            BuildInfo.BuildId == $"{BuildInfo.Version}+{BuildInfo.Hash}");

        Check("ShortHash is a prefix of Hash",
            BuildInfo.Hash.StartsWith(BuildInfo.ShortHash));
        Check("ShortHash is at most 8 characters",
            BuildInfo.ShortHash.Length <= 8);

        Check("two identical build ids share a compat key",
            BuildInfo.CompatKey("1.0+abc123") == BuildInfo.CompatKey("1.0+abc123"));
        Check("two different commits do NOT share a compat key",
            BuildInfo.CompatKey("1.0+abc123") != BuildInfo.CompatKey("1.0+def456"));

        Check("Shorten produces something shorter than the full id",
            BuildInfo.Shorten("1.0+abcdef0123456789").Length
                < "1.0+abcdef0123456789".Length);

        Check("BuildDetail is non-empty",
            !string.IsNullOrWhiteSpace(BuildInfo.BuildDetail));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
