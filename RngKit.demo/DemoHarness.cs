using Godot;
using System;
using System.Linq;
using RngKit;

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
        var a = new SplitMix64Rng(12345UL);
        var b = new SplitMix64Rng(12345UL);

        Check("same seed produces the same first value",
            a.NextUlong() == b.NextUlong());

        Check("same seed stays in lockstep over a run",
            Enumerable.Range(0, 100).All(_ => a.NextUlong() == b.NextUlong()));

        var c = new SplitMix64Rng(999UL);
        var d = new SplitMix64Rng(1000UL);
        Check("different seeds diverge", c.NextUlong() != d.NextUlong());

        // State round-trip, folded in from the host's Shipborn.Sim.Tests
        // State_RoundTrip_ResumesExactSequence: warm up, snapshot, capture a
        // run of values from the original, then verify a FRESH instance
        // (seeded differently, so only the restored State matters) replays
        // that whole run — not just the single next value.
        const int warmupDraws = 50;
        const int resumeDraws = 20;
        var original = new SplitMix64Rng(1234567890UL);
        for (int i = 0; i < warmupDraws; i++) original.NextUlong();
        ulong capturedState = original.State;
        var expected = new ulong[resumeDraws];
        for (int i = 0; i < resumeDraws; i++) expected[i] = original.NextUlong();

        var resumed = new SplitMix64Rng(0UL); // seed is irrelevant once State is assigned
        resumed.State = capturedState;
        Check("State round-trip: restoring on a fresh instance replays the whole resumed sequence",
            Enumerable.Range(0, resumeDraws).All(i => resumed.NextUlong() == expected[i]));

        var e = new SplitMix64Rng(42UL);
        e.NextUlong();
        ulong snapshot = e.State;
        ulong afterSnapshot = e.NextUlong();
        e.State = snapshot;
        Check("State round-trip on the SAME instance: restoring replays the same next value",
            e.NextUlong() == afterSnapshot);

        var f = new SplitMix64Rng(7UL);
        Check("NextInt stays within [0, max)",
            Enumerable.Range(0, 1000).All(_ => { int v = f.NextInt(10); return v >= 0 && v < 10; }));

        var g = new SplitMix64Rng(7UL);
        Check("NextInt covers its whole range over many draws",
            Enumerable.Range(0, 1000).Select(_ => g.NextInt(10)).Distinct().Count() == 10);

        // Folded in from the host's NextInt_StaysInRange: several max values,
        // plus the max<=1 edge case which always returns 0.
        var h = new SplitMix64Rng(99UL);
        Check("NextInt stays in range across several max values (1, 2, 7, 256)",
            new[] { 1, 2, 7, 256 }.All(max =>
                Enumerable.Range(0, 10_000).All(_ => { int v = h.NextInt(max); return v >= 0 && v < max; })));

        var i2 = new SplitMix64Rng(7UL);
        Check("NextInt(1) always returns 0",
            Enumerable.Range(0, 1000).All(_ => i2.NextInt(1) == 0));

        // Folded in from the host's NextInt_UnbiasedDistribution: a bucket
        // sanity check on the Lemire reject-loop, not just range/coverage.
        var j = new SplitMix64Rng(314159UL);
        const int buckets = 4;
        const int draws = 100_000;
        const int expectedCount = draws / buckets;
        const double tolerance = 0.05;
        var counts = new int[buckets];
        for (int k = 0; k < draws; k++) counts[j.NextInt(buckets)]++;
        Check("NextInt(4) distribution stays within 5% of uniform over 100000 draws",
            counts.All(count => Math.Abs(count - expectedCount) / (double)expectedCount <= tolerance));

        var k2 = new SplitMix64Rng(3UL);
        Check("NextDouble stays within [0, 1)",
            Enumerable.Range(0, 1000).All(_ => { double v = k2.NextDouble(); return v >= 0.0 && v < 1.0; }));

        IRng viaInterface = new SplitMix64Rng(55UL);
        var direct = new SplitMix64Rng(55UL);
        Check("the IRng seam behaves identically to the concrete type",
            viaInterface.NextUlong() == direct.NextUlong());

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
