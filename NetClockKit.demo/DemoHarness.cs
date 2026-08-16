using Godot;
using System.Linq;
using NetClockKit;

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
        // A symmetric round trip: sent at 0, server saw it at 1000, reply seen at 2000.
        // Server clock is level with ours, so the offset is 0.
        Check("a symmetric round trip yields zero offset",
            NetworkTimeMath.OffsetUsec(0, 2000, 1000) == 0);

        // Server timestamps 1000us ahead of the midpoint => offset is +1000.
        Check("a server running ahead yields a positive offset",
            NetworkTimeMath.OffsetUsec(0, 2000, 2000) == 1000);

        Check("a server running behind yields a negative offset",
            NetworkTimeMath.OffsetUsec(0, 2000, 0) == -1000);

        // Folded in from the host's NetworkTimeMathTests.ComputesNtpStyleOffset:
        // a nonzero clientSend baseline, distinct from the three cases above
        // which all start the round trip at time 0.
        Check("a nonzero send time still yields the correct NTP-style offset",
            NetworkTimeMath.OffsetUsec(1000, 1200, 5100) == 4000);

        // Folded in from the host's NetworkTimeMathTests.NegativeRoundTripIsClamped:
        // clientReceive before clientSend is a physically-impossible round trip;
        // the implementation clamps the raw RTT to zero rather than going negative.
        Check("a round trip that appears to arrive before it was sent clamps RTT to zero",
            NetworkTimeMath.OffsetUsec(1200, 1000, 5100) == 4100);

        Check("tick 0 is at time 0",
            NetworkTimeMath.TickAt(0) == 0UL);

        Check("one second of server time is TickRate ticks",
            NetworkTimeMath.TickAt(1_000_000) == (ulong)NetworkClock.TickRate);

        Check("TickAt honours a custom tick rate",
            NetworkTimeMath.TickAt(1_000_000, 30) == 30UL);

        // Folded in from the host's NetworkTimeMathTests.ConvertsServerTimeToTick:
        // a fractional-second input at the default tick rate. Ticks must come from
        // (usec * tickRate) / 1_000_000 rather than (usec / 1_000_000) * tickRate,
        // or this truncates to 60 instead of 90.
        Check("a non-whole-second time converts to ticks without truncation",
            NetworkTimeMath.TickAt(1_500_000) == 90UL);

        Check("a deadline one second out reports ~1s remaining",
            Mathf.IsEqualApprox((float)NetworkTimeMath.RemainingSeconds(1_000_000, 0), 1.0f));

        Check("an elapsed deadline reports zero or less remaining",
            NetworkTimeMath.RemainingSeconds(0, 1_000_000) <= 0.0);

        Check("progress is 0 at the start of a window",
            Mathf.IsEqualApprox(NetworkTimeMath.Progress(1_000_000, 0, 1.0), 0f));

        Check("progress is 1 at the end of a window",
            Mathf.IsEqualApprox(NetworkTimeMath.Progress(1_000_000, 1_000_000, 1.0), 1f));

        // Folded in from the host's NetworkTimeMathTests.CalculatesClampedProgress:
        // a genuine midpoint, not just the 0/1 boundaries above.
        Check("progress at the midpoint of a window is 0.5",
            Mathf.IsEqualApprox(NetworkTimeMath.Progress(2_000_000, 1_000_000, 2.0), 0.5f));

        // Folded in from the host's NetworkTimeMathTests.CalculatesClampedProgress:
        // a zero-length window is a distinct code path (short-circuit to 1),
        // not merely a boundary value of the general formula.
        Check("progress on a zero-duration window is always 1",
            Mathf.IsEqualApprox(NetworkTimeMath.Progress(2_000_000, 1_000_000, 0.0), 1f));

        Check("the autoload singleton resolves", NetworkClock.Instance != null);
        Check("an offline clock is not synchronized", !NetworkClock.Instance.IsSynchronized);

        var deadline = new NetworkDeadline(NetworkClock.Instance.ServerTimeUsec - 1);
        Check("a deadline in the past reports Expired", deadline.Expired);

        // --- Outward communication is by signal, so GDScript and the editor's
        // connect panel can reach it. The two that carried a record struct are
        // flattened; their typed C# events survive under an `On` prefix.
        var clock = NetworkClock.Instance;
        Check("SampleReceived is a Godot signal", clock.HasSignal(NetworkClock.SignalName.SampleReceived));
        Check("ProbeSent is a Godot signal", clock.HasSignal(NetworkClock.SignalName.ProbeSent));
        Check("TimerStarted is a Godot signal", clock.HasSignal(NetworkClock.SignalName.TimerStarted));
        Check("TimerExpired is a Godot signal", clock.HasSignal(NetworkClock.SignalName.TimerExpired));

        // --- Single-player: no peer has ever existed, so the scheduler runs on
        // the local clock. Before this, both of the following waited forever.
        var ran = false;
        clock.ScheduleAfter(0, () => ran = true);

        var expired = "";
        void OnExpired(string name) => expired = name;
        clock.TimerExpired += OnExpired;
        var started = "";
        var startedDeadline = new NetworkDeadline(0);
        clock.OnTimerStarted += (name, d) => { started = name; startedDeadline = d; };
        var beforeStart = clock.ServerTimeUsec;
        clock.StartTimer("demo", 0.001);

        // Two frames: one to cross the deadline, one for the drain to be visible.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        clock.TimerExpired -= OnExpired;

        Check("a scheduled callback runs offline when no peer has ever existed", ran);
        Check("the typed OnTimerStarted event still delivers a NetworkDeadline",
            started == "demo" && startedDeadline.ServerDeadlineUsec > beforeStart);
        Check("TimerExpired fires offline rather than waiting forever", expired == "demo");

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
