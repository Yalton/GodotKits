using Godot;
using System.Linq;
using PerfKit;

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
        Check("the autoload singleton resolves", PerfMonitor.Instance != null);

        PerfMonitor.Clear();
        Check("a cleared report contains no samples",
            !PerfMonitor.DumpReport().Contains("1%"));

        PerfMonitor.StartCapture();
        for (int i = 0; i < 30; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        PerfMonitor.StopCapture();

        string report = PerfMonitor.DumpReport();
        GD.Print($"  report: {report.Replace("\n", " | ")}");

        Check("a report after capture is non-empty", report.Trim().Length > 0);
        Check("the report names the 1% low statistic", report.Contains("1%"));

        string csvPath = "user://perfkit_demo.csv";
        PerfMonitor.Instance.CsvPath = csvPath;
        PerfMonitor.Instance.WriteCsv();
        Check("WriteCsv writes to the configured path", FileAccess.FileExists(csvPath));

        using (var f = FileAccess.Open(csvPath, FileAccess.ModeFlags.Read))
        {
            string header = f.GetLine();
            Check("the CSV carries a header row naming frame_ms",
                header.Contains("frame_ms"));
        }

        Check("the module wrote no file outside its configured path",
            !FileAccess.FileExists("user://performance_log.csv"));

        PerfMonitor.Clear();
        Check("Clear empties the accumulator again",
            !PerfMonitor.DumpReport().Contains("1%"));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
