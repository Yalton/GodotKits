using Godot;
using System.Linq;
using ConnQualityKit;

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
        Check("a host reports Excellent",
            ConnectionQuality.Host.Health == ConnectionHealth.Excellent);

        Check("Host has zero ping",
            Mathf.IsEqualApprox((float)ConnectionQuality.Host.PingMs, 0f));

        var good = ConnectionQualityPolicy.Sanitize(30, 5, 0, (int)ConnectionHealth.Good);
        Check("Sanitize round-trips a sane reading",
            good.Health == ConnectionHealth.Good
            && Mathf.IsEqualApprox((float)good.PingMs, 30f));

        var negative = ConnectionQualityPolicy.Sanitize(-5, -1, -0.5, (int)ConnectionHealth.Good);
        Check("Sanitize clamps negative values to zero",
            negative.PingMs >= 0 && negative.JitterMs >= 0 && negative.PacketLossPercent >= 0);

        var bogusHealth = ConnectionQualityPolicy.Sanitize(30, 5, 0, 999);
        Check("Sanitize coerces an out-of-range health enum to something valid",
            System.Enum.IsDefined(typeof(ConnectionHealth), bogusHealth.Health));

        Check("a timed-out reading renders differently from a healthy one",
            ConnectionQualityPolicy.Sanitize(0, 0, 1, (int)ConnectionHealth.Timeout).ShortText
                != good.ShortText);

        // Ceiling clamp — a distinct code path from the floor-clamp assertion
        // above (Math.Clamp's upper bound, not its lower bound). Folded in
        // from 3DMultiplayerTemplate's SanitizationClampsUntrustedReports.
        var overLimit = ConnectionQualityPolicy.Sanitize(-1, 9000, 140, 999);
        Check("Sanitize clamps above-range values to their ceiling",
            Mathf.IsEqualApprox((float)overLimit.JitterMs, 5000f)
            && Mathf.IsEqualApprox((float)overLimit.PacketLossPercent, 100f));

        // Calculate() is a different method than Sanitize() with its own
        // averaging/jitter/threshold logic — unexercised by the Sanitize
        // assertions above. Folded in from CalculatesMeanPingJitterAndLoss.
        var measured = ConnectionQualityPolicy.Calculate(
            new double[] { 20.0, 30.0, 25.0 }, new[] { true, true, false, true }, 0.1);
        Check("Calculate averages ping, derives jitter and loss, and classifies Degraded",
            Mathf.IsEqualApprox((float)measured.PingMs, 25f)
            && Mathf.IsEqualApprox((float)measured.JitterMs, 7.5f)
            && Mathf.IsEqualApprox((float)measured.PacketLossPercent, 25f)
            && measured.Health == ConnectionHealth.Degraded);

        // The staleSeconds > 5 branch overrides even a perfect ping/jitter/loss
        // reading — a distinct branch from the metric-threshold ladder above.
        // Folded in from ClassifiesThresholds' stale case.
        var stale = ConnectionQualityPolicy.Calculate(new double[] { 10.0 }, new[] { true }, 5.01);
        Check("Calculate times out on staleness alone, regardless of good metrics",
            stale.Health == ConnectionHealth.Timeout);

        // Empty samples must not throw (division by zero, .Average() on an
        // empty sequence) and must report zeroed metrics. Folded in from
        // EmptySamplesAreSafe.
        var empty = ConnectionQualityPolicy.Calculate(
            System.Array.Empty<double>(), System.Array.Empty<bool>(), 0);
        Check("Calculate is safe with no samples and reports zeroed metrics",
            empty.PingMs == 0 && empty.JitterMs == 0 && empty.PacketLossPercent == 0);

        var m = ConnectionQualityMonitor.Instance;
        Check("autoload singleton resolves", m != null);
        if (m != null)
        {
            // Outward communication is by signal so GDScript and the editor's
            // connect panel can reach it; ConnectionQuality is a record struct,
            // which a signal cannot marshal, so the signal carries it flattened
            // and the typed C# event survives as OnQualityChanged.
            Check("QualityChanged is a Godot signal",
                m.HasSignal(ConnectionQualityMonitor.SignalName.QualityChanged));

            Check("with no peers, the peer table is empty", m.PeerQuality.Count == 0);
            Check("an unknown peer returns a defined health",
                System.Enum.IsDefined(typeof(ConnectionHealth), m.ForPeer(12345).Health));

            // General regression coverage, NOT a covering assertion for the
            // HasRealPeer() offline-peer fix: verified (by temporarily
            // reverting _Process to the buggy Multiplayer.HasMultiplayerPeer()
            // check and re-running this smoke suite) that this still passes
            // either way, because Recalculate()'s own Multiplayer.IsServer()
            // early-return already keeps the peer table empty offline,
            // regardless of which check gates _Process. The HasRealPeer() fix
            // is still correct (see README/report), it just has no dedicated
            // covering assertion in this single-instance headless demo.
            m._Process(0.6);
            Check("offline _Process leaves the peer table empty",
                m.PeerQuality.Count == 0);

            m.Reset();
            Check("Reset is public and does not throw", m.PeerQuality.Count == 0);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
