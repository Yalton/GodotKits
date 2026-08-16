using Godot;
using System.Linq;
using ScreenshotKit;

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
        var s = ScreenshotManager.Instance;

        Check("autoload singleton resolves", s != null);
        if (s != null)
        {
            string dir = "user://screenshotkit_demo/";
            s.OutputDirectory = dir;

            Check("the toast label was wired through node_paths",
                s.ToastLabel != null);

            Check("the toast starts hidden",
                s.ToastLabel != null && !s.ToastLabel.Visible);

            // Wait a frame before capturing, matching realistic usage (call sites triggered
            // from _Input fire after the tree is already running).
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            // godot --headless runs on the "dummy" rendering driver: GetViewport().GetTexture()
            // never produces a real texture, so GetViewport().GetTexture().GetImage() returns
            // null and CaptureNow() always takes its failure path here. That is a genuine
            // limitation of headless, not a module bug — see README "Porting caveats". What
            // remains observable headless: the path is computed under the configured
            // directory, the directory gets created, the hardcoded default is never touched,
            // repeated captures compute distinct paths, and the toast state machine (including
            // the generation-token hide-countdown restart) still runs correctly.
            string path = s.CaptureNow();

            Check("CaptureNow returns a path under the configured directory",
                path != null && path.StartsWith(dir));
            Check("the configured output directory was created",
                DirAccess.DirExistsAbsolute(dir));
            Check("the module wrote nothing to the hardcoded default",
                !DirAccess.DirExistsAbsolute("user://screenshots/"));

            // Generation-token proof: fire a second capture ~0.5s later (well inside the
            // ~2s toast window), then check ~1.7s after that — 2.2s after the FIRST capture,
            // past its own hide timer, but only 1.7s after the SECOND. If the monotonic
            // token didn't restart the countdown, the first capture's timer would incorrectly
            // hide the toast at the 2.2s mark; with the token, the second capture's own timer
            // (due at ~2.5s) hasn't fired yet, so the toast is still visible.
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            string second = s.CaptureNow();

            Check("a second capture computes a distinct path from the first",
                second != null && second != path);

            await ToSignal(GetTree().CreateTimer(1.7), SceneTreeTimer.SignalName.Timeout);
            Check("a second capture restarts the hide countdown instead of the first timer cutting it short",
                s.ToastLabel != null && s.ToastLabel.Visible);

            // Ordering proof: the capture must be attempted before the toast is shown, so the
            // toast never appears in the shot. CaptureNow() runs synchronously start-to-finish,
            // so a black-box check on its return value or final state can't tell "capture then
            // toast" apart from a swapped "toast then capture" — both leave identical external
            // state in this always-fails-headless environment. CaptureAttempted (an internal
            // testability seam, not part of the module's host-facing API) fires the instant the
            // capture is attempted; VisibilityChanged (a stock CanvasItem signal) fires the
            // instant the toast becomes visible. Force the toast hidden first so the upcoming
            // show is a real false->true transition the signal will actually fire for.
            bool captureAttemptedFlag = false;
            bool toastShownAfterCapture = false;
            if (s.ToastLabel != null)
            {
                s.ToastLabel.Visible = false;
                s.CaptureAttempted += () => captureAttemptedFlag = true;
                s.ToastLabel.VisibilityChanged += () =>
                {
                    if (s.ToastLabel.Visible) toastShownAfterCapture = captureAttemptedFlag;
                };
            }
            s.CaptureNow();
            Check("the capture is attempted before the toast is shown",
                toastShownAfterCapture);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
