using Godot;
using System.Diagnostics;
using System.Linq;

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

    private static (string stdout, int exitCode) RunBatch(params string[] harnessNames)
    {
        var psi = new ProcessStartInfo
        {
            FileName = OS.GetExecutablePath(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = ProjectSettings.GlobalizePath("res://"),
        };
        psi.ArgumentList.Add("--headless");
        psi.ArgumentList.Add("--path");
        psi.ArgumentList.Add(ProjectSettings.GlobalizePath("res://"));
        psi.ArgumentList.Add("-s");
        psi.ArgumentList.Add("res://addons/SmokeKit/BatchSmokeHost.cs");
        psi.ArgumentList.Add("--");
        foreach (string n in harnessNames) psi.ArgumentList.Add(n);

        using var p = Process.Start(psi)!;
        string outText = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (outText, p.ExitCode);
    }

    public override void _Ready()
    {
        var (passOut, passRc) = RunBatch("PassHarness");
        Check("a passing harness reports rc=0",
            passOut.Contains("[BATCH-RESULT] PassHarness rc=0"));
        Check("a bucket of only passing harnesses exits 0", passRc == 0);
        Check("the batch host prints \"[SmokeKit] live\" exactly once",
            passOut.Split("[SmokeKit] live").Length == 2);

        var (failOut, failRc) = RunBatch("FailHarness");
        Check("a failing harness reports a non-zero rc",
            failOut.Contains("[BATCH-RESULT] FailHarness rc=") &&
            !failOut.Contains("[BATCH-RESULT] FailHarness rc=0"));
        Check("a bucket containing a failure exits non-zero", failRc != 0);

        var (bothOut, bothRc) = RunBatch("PassHarness", "FailHarness");
        Check("both harnesses run in ONE boot and both report",
            bothOut.Contains("[BATCH-RESULT] PassHarness rc=0") &&
            bothOut.Contains("[BATCH-RESULT] FailHarness rc="));
        Check("a mixed bucket exits non-zero", bothRc != 0);

        var (_, usageRc) = RunBatch();
        Check("no harness names is a usage error (rc=2)", usageRc == 2);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
