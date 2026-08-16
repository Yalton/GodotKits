#nullable enable
using Godot;
using System;
using System.Linq;
using PhysPropKit;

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
        // ------------------------------------------------------ SnapshotInterpolator
        var interp = new SnapshotInterpolator();
        Check("an interpolator with no snapshot leaves the transform alone",
            !interp.HasSnapshot
            && interp.Advance(0.016, new Vector3(5, 0, 0), Quaternion.Identity).Position
                   .IsEqualApprox(new Vector3(5, 0, 0)));

        interp.Prime(new Vector3(1, 2, 3), Quaternion.Identity);
        Check("priming from the current transform avoids easing in from the origin",
            interp.HasSnapshot && interp.TargetPosition.IsEqualApprox(new Vector3(1, 2, 3)));

        interp.Receive(new Vector3(10, 0, 0), Quaternion.Identity, new Vector3(3, 0, 0));
        Check("a snapshot is recorded", interp.TargetPosition.IsEqualApprox(new Vector3(10, 0, 0))
            && interp.TargetVelocity.IsEqualApprox(new Vector3(3, 0, 0)));

        var stepped = interp.Advance(0.016, Vector3.Zero, Quaternion.Identity);
        Check("advancing eases toward the snapshot rather than teleporting",
            stepped.Position.X > 0f && stepped.Position.X < 10f);

        var pos = Vector3.Zero;
        for (var i = 0; i < 120; i++) pos = interp.Advance(0.016, pos, Quaternion.Identity).Position;
        Check("...and converges on it given time", pos.IsEqualApprox(new Vector3(10, 0, 0)));

        var bigStep = interp.Advance(10.0, Vector3.Zero, Quaternion.Identity);
        Check("a huge delta clamps to the target rather than overshooting past it",
            bigStep.Position.IsEqualApprox(new Vector3(10, 0, 0)));

        var sharp = new SnapshotInterpolator { Sharpness = 60f };
        var soft = new SnapshotInterpolator { Sharpness = 5f };
        sharp.Receive(new Vector3(10, 0, 0), Quaternion.Identity, Vector3.Zero);
        soft.Receive(new Vector3(10, 0, 0), Quaternion.Identity, Vector3.Zero);
        Check("higher sharpness converges faster",
            sharp.Advance(0.016, Vector3.Zero, Quaternion.Identity).Position.X
            > soft.Advance(0.016, Vector3.Zero, Quaternion.Identity).Position.X);

        var spun = new SnapshotInterpolator();
        var quarter = new Quaternion(Vector3.Up, Mathf.Pi / 2f);
        spun.Receive(Vector3.Zero, quarter, Vector3.Zero);
        var rot = Quaternion.Identity;
        for (var i = 0; i < 200; i++) rot = spun.Advance(0.016, Vector3.Zero, rot).Rotation;
        Check("rotation slerps to the snapshot too", rot.IsEqualApprox(quarter));

        interp.Reset();
        Check("Reset clears the snapshot", !interp.HasSnapshot);

        // ------------------------------------------------------------ SnapshotClock
        var clock = new SnapshotClock(hz: 20.0);
        Check("a clock is not due before its interval", !clock.Due(0.02));
        Check("...and is due once the interval passes", clock.Due(0.04));
        Check("...then not again immediately", !clock.Due(0.01));

        var fired = Enumerable.Range(0, 60).Count(_ => new SnapshotClock(20).Due(1.0));
        Check("a delta longer than the interval fires immediately", fired == 60);
        Check("a zero or negative rate sends every tick",
            new SnapshotClock(0).Due(0.001) && new SnapshotClock(-5).Due(0.001));

        var counting = new SnapshotClock(20.0);
        var sends = Enumerable.Range(0, 60).Count(_ => counting.Due(1.0 / 60.0));
        Check("at 20 Hz over one second of 60 fps frames it sends about twenty times",
            sends is >= 18 and <= 20);

        // -------------------------------------------------------------- HoldSpring
        Check("the hold spring pulls toward the target",
            HoldSpring.Velocity(new Vector3(10, 0, 0), Vector3.Zero, 12f)
                .IsEqualApprox(new Vector3(120, 0, 0)));
        Check("...and is zero once there",
            HoldSpring.Velocity(Vector3.One, Vector3.One).IsEqualApprox(Vector3.Zero));
        Check("angular damping reduces spin",
            HoldSpring.DampAngular(new Vector3(10, 0, 0), 0.8f).IsEqualApprox(new Vector3(8, 0, 0)));
        Check("a retain factor outside 0..1 is clamped rather than amplifying spin",
            HoldSpring.DampAngular(new Vector3(10, 0, 0), 5f).IsEqualApprox(new Vector3(10, 0, 0))
            && HoldSpring.DampAngular(new Vector3(10, 0, 0), -2f).IsEqualApprox(Vector3.Zero));

        // ------------------------------------------------- ImpactVelocitySampler
        // The bug this exists for: by the time a contact is reported, the body has bounced.
        var sampler = new ImpactVelocitySampler();
        sampler.Sample(new Vector3(14, 0, 0));          // pre-impact, sampled last frame
        var postBounce = new Vector3(-6.67f, 0, 0);     // what the handler would otherwise read
        Check("the sampler reports the pre-impact speed, not the post-bounce one",
            Mathf.IsEqualApprox(sampler.ImpactVelocity(postBounce).Length(), 14f));
        Check("...which is the difference between full damage and a quarter of it",
            sampler.ImpactVelocity(postBounce).Length() > postBounce.Length() * 2f);

        sampler.Sample(new Vector3(2, 0, 0));
        Check("a body that accelerated into the contact keeps the larger current velocity",
            Mathf.IsEqualApprox(sampler.ImpactVelocity(new Vector3(20, 0, 0)).Length(), 20f));

        sampler.Sample(new Vector3(10, 0, 0));
        Check("relative impact subtracts the target's own motion",
            sampler.RelativeTo(Vector3.Zero, new Vector3(4, 0, 0))
                .IsEqualApprox(new Vector3(6, 0, 0)));
        Check("the last sample is readable", sampler.BeforeStep.IsEqualApprox(new Vector3(10, 0, 0)));

        sampler.Reset();
        Check("Reset clears the sample", sampler.BeforeStep.IsEqualApprox(Vector3.Zero));

        // --------------------------------------------------------------- AimAssist
        var origin = Vector3.Zero;
        var forward = new Vector3(0, 0, -1);
        Check("a prop straight ahead is in the cone",
            AimAssist.InCone(origin, forward, new Vector3(0, 0, -5)));
        Check("a prop behind is not",
            !AimAssist.InCone(origin, forward, new Vector3(0, 0, 5)));
        Check("a prop just outside the half-angle is not",
            !AimAssist.InCone(origin, forward, new Vector3(5, 0, -5), 0.26f));
        Check("a prop slightly off-axis still is",
            AimAssist.InCone(origin, forward, new Vector3(0.5f, 0, -5), 0.26f));
        Check("a prop beyond max distance is not, however well aimed",
            !AimAssist.InCone(origin, forward, new Vector3(0, 0, -30), 0.26f, 25f));
        Check("a candidate at the origin does not produce NaN",
            AimAssist.InCone(origin, forward, origin));
        Check("a zero aim direction does not produce NaN",
            !float.IsNaN(AimAssist.Score(origin, Vector3.Zero, new Vector3(0, 0, -5))));

        Check("scoring prefers a closer prop when both are on-axis",
            AimAssist.Score(origin, forward, new Vector3(0, 0, -3))
            < AimAssist.Score(origin, forward, new Vector3(0, 0, -10)));
        Check("...and prefers a slightly off-axis close prop over a distant on-axis one",
            AimAssist.Score(origin, forward, new Vector3(0.2f, 0, -2))
            < AimAssist.Score(origin, forward, new Vector3(0, 0, -20)));
        Check("anything out of cone scores as unreachable",
            Mathf.IsEqualApprox(AimAssist.Score(origin, forward, new Vector3(0, 0, 5)), float.MaxValue));

        // ------------------------------------------------------------ HoldRegistry
        var holds = new HoldRegistry<string>();
        Check("nothing is held to start", holds.HeldCount == 0 && holds.HolderOf("crate") == 0);

        Check("a peer can grab a free prop", holds.TryGrab(7, "crate", out var releasedNone));
        Check("...releasing nothing in the process", releasedNone is null);
        Check("...and the registry records the holder",
            holds.HolderOf("crate") == 7 && holds.IsHeld("crate"));
        Check("...and what they hold", holds.TryGetHeld(7, out var held) && held == "crate");

        Check("grabbing a second prop releases the first — one at a time",
            holds.TryGrab(7, "barrel", out var swapped) && swapped == "crate");
        Check("...so the first is free again", holds.HolderOf("crate") == 0);
        Check("...and only one thing is held", holds.HeldCount == 1);

        Check("another peer cannot steal a held prop", !holds.TryGrab(9, "barrel", out _));
        Check("...and the holder is unchanged", holds.HolderOf("barrel") == 7);
        Check("re-grabbing what you already hold is a no-op", !holds.TryGrab(7, "barrel", out _));
        Check("peer 0 cannot hold anything", !holds.TryGrab(0, "crate", out _));

        Check("releasing reports who was holding it", holds.Release("barrel") == 7);
        Check("...and releasing a free prop reports nobody", holds.Release("barrel") == 0);

        holds.TryGrab(3, "crate", out _);
        Check("disconnect cleanup releases whatever a peer held",
            holds.ReleaseAllHeldBy(3, out var dropped) && dropped == "crate");
        Check("...leaving the prop grabbable again — not stuck held by a dead peer",
            holds.HolderOf("crate") == 0 && holds.TryGrab(4, "crate", out _));
        Check("cleaning up a peer holding nothing reports nothing",
            !holds.ReleaseAllHeldBy(99, out _));

        holds.Clear();
        Check("Clear empties the registry", holds.HeldCount == 0);

        // -------------------------------------------------------------- PropBudget
        var budget = new PropBudget<string>(capacity: 3);
        Check("an empty budget allows a spawn", budget.TrySpawn(_ => true, out var none) && none is null);

        budget.Register("a", 100);
        budget.Register("b", 200);
        Check("registering tracks live props", budget.Count == 2 && !budget.IsFull);

        budget.Register("c", 300);
        Check("the budget fills at capacity", budget.IsFull);

        Check("at capacity it recycles the oldest recyclable prop",
            budget.TrySpawn(_ => true, out var recycled) && recycled == "a");
        Check("...preferring an older one over a newer one",
            budget.TrySpawn(p => p != "a", out var second) && second == "b");
        Check("...and refuses only when nothing may be recycled",
            !budget.TrySpawn(_ => false, out var nothingFree) && nothingFree is null);

        var ordered = new PropBudget<string>(1);
        ordered.Register("late", 900);
        ordered.Register("early", 100);
        Check("recycling picks the oldest by timestamp, not by insertion order",
            ordered.TrySpawn(_ => true, out var oldest) && oldest == "early");

        var before = budget.Count;
        budget.Register("c", 400);
        Check("re-registering a prop does not double-count it",
            before == 3 && budget.Count == 3);
        Check("removing frees capacity", budget.Remove("c") && budget.Count == 2 && !budget.IsFull);
        Check("removing an unknown prop reports nothing", !budget.Remove("ghost"));
        Check("live props are enumerable", budget.Live.Count == 2);

        Check("a capacity below one is clamped", new PropBudget<string>(0).Capacity == 1);
        Check("a null recyclability test is rejected",
            Throws<ArgumentNullException>(() => budget.TrySpawn(null!, out _)));

        budget.Clear();
        Check("Clear empties the budget", budget.Count == 0);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }
}
