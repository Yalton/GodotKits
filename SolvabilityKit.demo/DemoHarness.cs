#nullable enable
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using SolvabilityKit;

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

    /// <summary>A toy "level": a set of room ids, so the demo has something to veto.</summary>
    private sealed record Level(IReadOnlyList<string> Rooms)
    {
        public bool Has(string room) => Rooms.Contains(room);
    }

    private static ISolvabilityPredicate<Level> NeedsExit =>
        new LambdaPredicate<Level>("needs-exit", lvl => !lvl.Has("exit"));

    private static ISolvabilityPredicate<Level> NeedsKey =>
        new LambdaPredicate<Level>("needs-key", lvl => !lvl.Has("key"));

    private static ISolvabilityPredicate<Level> TooSmall =>
        new LambdaPredicate<Level>("too-small", lvl => lvl.Rooms.Count < 2);

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }

    public override void _Ready()
    {
        var solvable = new Level(new[] { "start", "key", "exit" });
        var noExit = new Level(new[] { "start", "key" });

        // -------------------------------------------------------------- the gate
        var gate = new SolvabilityGate<Level>(NeedsExit, NeedsKey, TooSmall);
        Check("the gate reports how many rules it holds", gate.PredicateCount == 3);
        Check("a candidate no rule vetoes is accepted", gate.Accepts(solvable));
        Check("...and reports no rejection", gate.FirstRejection(solvable) is null);

        Check("a candidate a rule vetoes is refused", !gate.Accepts(noExit));
        Check("...and names the rule that refused it",
            gate.FirstRejection(noExit) == "needs-exit");

        var empty = new Level(Array.Empty<string>());
        Check("every rule that vetoes can be listed for one bad candidate",
            gate.AllRejections(empty).OrderBy(n => n).SequenceEqual(
                new[] { "needs-exit", "needs-key", "too-small" }));
        Check("...while an accepted candidate lists none",
            gate.AllRejections(solvable).Count == 0);

        Check("an empty gate accepts everything — rules only ever say no",
            new SolvabilityGate<Level>().Accepts(empty));

        // Order affects which rejection is reported, never the verdict.
        var reordered = new SolvabilityGate<Level>(TooSmall, NeedsExit, NeedsKey);
        Check("rule order does not change the verdict",
            reordered.Accepts(solvable) == gate.Accepts(solvable)
            && reordered.Accepts(empty) == gate.Accepts(empty));
        Check("...only which rejection is reported first",
            reordered.FirstRejection(empty) == "too-small"
            && gate.FirstRejection(empty) == "needs-exit");

        Check("an unnamed lambda predicate still gets a usable name",
            new LambdaPredicate<Level>("", _ => true).Name == "unnamed");
        Check("a null predicate body is rejected at construction",
            Throws<ArgumentNullException>(() => new LambdaPredicate<Level>("x", null!)));
        Check("a null predicate collection is rejected",
            Throws<ArgumentNullException>(() => new SolvabilityGate<Level>((IEnumerable<ISolvabilityPredicate<Level>>)null!)));

        // ----------------------------------------------------------- generation
        var attemptsSeen = new List<int>();
        var produced = RetryGenerator.TryGenerate<Level>(
            attempt => { attemptsSeen.Add(attempt); return solvable; },
            gate, out var accepted, out _);
        Check("a generator whose first candidate passes stops immediately",
            produced && attemptsSeen.Count == 1 && attemptsSeen[0] == 0);
        Check("...and hands back the candidate", accepted!.Has("exit"));

        // Fails for a while, then succeeds — the ordinary case.
        var eventual = RetryGenerator.TryGenerate<Level>(
            attempt => attempt < 5 ? noExit : solvable,
            gate, out var late, out _);
        Check("a generator that fails then succeeds returns the good candidate",
            eventual && late is not null && late.Has("exit"));

        // The attempt number is passed in, so a generator can widen its own search.
        var widening = RetryGenerator.TryGenerate<Level>(
            attempt => new Level(Enumerable.Range(0, attempt)
                .Select(i => i == 1 ? "key" : i == 2 ? "exit" : $"room{i}").ToList()),
            gate, out var widened, out _);
        Check("the attempt number is passed to the producer, so it can widen its search",
            widening && widened is not null && widened.Has("exit") && widened.Has("key"));

        // ----------------------------------------------------- bounded failure
        var gaveUp = RetryGenerator.TryGenerate<Level>(_ => noExit, gate,
            out var nothing, out var failure, maxAttempts: 25);
        Check("an impossible generator gives up rather than looping forever", !gaveUp);
        Check("...returning nothing", nothing is null);
        Check("...and reporting how many attempts it made", failure.Attempts == 25);
        Check("...and which rule was responsible, so the failure is actionable",
            failure.WorstOffender == "needs-exit"
            && failure.RejectionsByPredicate["needs-exit"] == 25);
        Check("...in a message a human can read",
            failure.ToString().Contains("needs-exit") && failure.ToString().Contains("25"));

        // A tally across several rules points at the real culprit.
        var mixed = RetryGenerator.TryGenerate<Level>(
            attempt => attempt % 5 == 0 ? noExit : empty,
            new SolvabilityGate<Level>(TooSmall, NeedsExit), out _, out var mixedFailure, 20);
        Check("the rejection tally counts each rule separately", !mixed
            && mixedFailure.RejectionsByPredicate.Count == 2);
        Check("...and the worst offender is the one that fired most",
            mixedFailure.WorstOffender == "too-small");

        Check("an attempt cap below one is treated as one",
            !RetryGenerator.TryGenerate<Level>(_ => noExit, gate, out _, out var single, 0)
            && single.Attempts == 1);

        // --------------------------------------------------------- throwing form
        Check("the throwing form returns the candidate on success",
            RetryGenerator.Generate<Level>(_ => solvable, gate).Has("exit"));
        Check("...and throws on failure",
            Throws<GenerationException>(() => RetryGenerator.Generate<Level>(_ => noExit, gate, 5)));

        GenerationFailure caught = default;
        try { RetryGenerator.Generate<Level>(_ => noExit, gate, 7); }
        catch (GenerationException ex) { caught = ex.Failure; }
        Check("...carrying the same failure report on the exception",
            caught.Attempts == 7 && caught.WorstOffender == "needs-exit");

        Check("a null producer is rejected",
            Throws<ArgumentNullException>(() =>
                RetryGenerator.TryGenerate<Level>(null!, gate, out _, out _)));
        Check("a null gate is rejected",
            Throws<ArgumentNullException>(() =>
                RetryGenerator.TryGenerate<Level>(_ => solvable, null!, out _, out _)));

        // ------------------------------------------------ PickWithoutReplacement
        var pool = new[] { "a", "b", "c", "d", "e" };
        var always0 = new Func<int, int>(_ => 0);
        var firstThree = RetryGenerator.PickWithoutReplacement(pool, 3, always0);
        Check("picking without replacement takes the requested count",
            firstThree.Count == 3);
        Check("...and never repeats an item",
            firstThree.Distinct().Count() == firstThree.Count);
        Check("...leaving the source pool untouched", pool.Length == 5);

        Check("asking for more than the pool holds is clamped",
            RetryGenerator.PickWithoutReplacement(pool, 99, always0).Count == 5);
        Check("asking for none returns none",
            RetryGenerator.PickWithoutReplacement(pool, 0, always0).Count == 0);
        Check("a negative count is clamped to none",
            RetryGenerator.PickWithoutReplacement(pool, -4, always0).Count == 0);

        Check("an out-of-range index from the roll source is clamped, not thrown",
            RetryGenerator.PickWithoutReplacement(pool, 2, _ => 999).Count == 2);

        // Seeded reproducibility is the reason the roll is injected.
        var seededA = new Random(1234);
        var seededB = new Random(1234);
        Check("the same seed picks the same items, so generation is reproducible",
            RetryGenerator.PickWithoutReplacement(pool, 4, seededA.Next)
                .SequenceEqual(RetryGenerator.PickWithoutReplacement(pool, 4, seededB.Next)));
        Check("a different seed generally picks differently",
            !RetryGenerator.PickWithoutReplacement(pool, 4, new Random(1).Next)
                .SequenceEqual(RetryGenerator.PickWithoutReplacement(pool, 4, new Random(99).Next)));

        // -------------------------------------------- an end-to-end worked case
        var rng = new Random(42);
        var rooms = new[] { "start", "key", "exit", "vault", "hall", "cell" };
        var built = RetryGenerator.Generate<Level>(
            _ => new Level(RetryGenerator.PickWithoutReplacement(rooms, 3, rng.Next)),
            gate, maxAttempts: 500);
        Check("generate-validate-retry produces a level that provably satisfies every rule",
            gate.Accepts(built) && built.Has("key") && built.Has("exit") && built.Rooms.Count == 3);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
