using Godot;
using System;
using System.Linq;
using CrashKit;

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
        string reportDir = "user://crashkit_demo_reports/";
        CrashHandler.ReportDirectory = reportDir;
        CrashHandler.EngineLogPath = "";   // no engine log to attach in this demo

        bool initThrew = false;
        try { CrashHandler.Initialize(); }
        catch (Exception e) { initThrew = true; GD.Print($"  threw: {e.Message}"); }
        Check("Initialize does not throw", !initThrew);

        Check("Initialize creates the report directory",
            DirAccess.DirExistsAbsolute(reportDir));

        Check("Initialize writes a session-active marker",
            FileAccess.FileExists(reportDir + ".session_active"));

        bool crumbThrew = false;
        try
        {
            for (int i = 0; i < 200; i++)
                CrashHandler.Breadcrumb("demo", $"crumb {i}");
        }
        catch (Exception e) { crumbThrew = true; GD.Print($"  threw: {e.Message}"); }
        Check("Breadcrumb survives overflowing its ring buffer", !crumbThrew);

        bool beatThrew = false;
        try { CrashHandler.Heartbeat(); }
        catch (Exception e) { beatThrew = true; GD.Print($"  threw: {e.Message}"); }
        Check("Heartbeat does not throw", !beatThrew);

        CrashHandler.NotifyGracefulShutdown();
        Check("a graceful shutdown clears the session marker",
            !FileAccess.FileExists(reportDir + ".session_active"));

        Check("the module writes only under its configured directory",
            !DirAccess.DirExistsAbsolute("user://crash_reports/"));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
