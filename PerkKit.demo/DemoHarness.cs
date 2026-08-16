using Godot;
using System.Linq;
using PerkKit;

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

    // The source game's taxonomy, as an example: normal hits and explosions may proc,
    // damage-over-time must not.
    private const int Normal = 0;
    private const int Explosion = 1;
    private const int Status = 2;

    private static readonly ProcRules Rules = new ProcRules().Allow(Normal, Explosion);

    public override void _Ready()
    {
        // ---------------------------------------------------------------- ProcRules
        Check("a registered kind procs", Rules.ProcsOnKind(Normal) && Rules.ProcsOnKind(Explosion));
        Check("an unregistered kind never procs — damage-over-time cannot drive a retaliation perk",
            !Rules.ProcsOnKind(Status));
        Check("an unknown kind defaults to not proccing rather than proccing",
            !Rules.ProcsOnKind(999));
        Check("an empty rule set procs on nothing", !new ProcRules().ProcsOnKind(Normal));
        Check("Allow is idempotent", new ProcRules().Allow(Normal).Allow(Normal).AllowedKindCount == 1);

        // --------------------------------------------------------------- ProcPolicy
        Check("a first proc is always allowed, however recent the clock",
            ProcPolicy.ShouldProc(Rules, Normal, ownedCopies: 1,
                nowSeconds: 0.0, lastProcSeconds: -1.0, cooldownSeconds: 5f));
        Check("owning no copies never procs",
            !ProcPolicy.ShouldProc(Rules, Normal, 0, 100.0, -1.0, 5f));
        Check("a non-proccing damage kind never procs, even off cooldown",
            !ProcPolicy.ShouldProc(Rules, Status, 1, 100.0, -1.0, 5f));
        Check("inside the cooldown, a proc is refused",
            !ProcPolicy.ShouldProc(Rules, Normal, 1, 4.9, 0.0, 5f));
        Check("at exactly the cooldown boundary, a proc is allowed",
            ProcPolicy.ShouldProc(Rules, Normal, 1, 5.0, 0.0, 5f));
        Check("a zero cooldown procs on every eligible hit",
            ProcPolicy.ShouldProc(Rules, Normal, 1, 0.0, 0.0, 0f));

        Check("per-copy scaling multiplies", ProcPolicy.ScalePerCopy(7, 3) == 21);
        Check("scaling with no copies yields nothing", ProcPolicy.ScalePerCopy(7, 0) == 0);
        Check("a negative copy count cannot produce negative output",
            ProcPolicy.ScalePerCopy(7, -4) == 0);

        // ------------------------------------------------------------ AccrualPolicy
        var (whole, remainder) = AccrualPolicy.Accrue(amount: 10, ratePerUnit: 0.25f, remainder: 0f);
        Check("a fractional rate pays the whole part", whole == 2);
        Check("...and carries the fraction", Mathf.IsEqualApprox(remainder, 0.5f));

        var (secondWhole, secondRemainder) = AccrualPolicy.Accrue(10, 0.25f, remainder);
        Check("carrying the remainder into the next event pays the accumulated coin",
            secondWhole == 3 && Mathf.IsZeroApprox(secondRemainder));

        // The failure the carry exists to prevent.
        var starved = 0;
        var carried = 0;
        var carry = 0f;
        for (var i = 0; i < 20; i++)
        {
            starved += AccrualPolicy.Accrue(1, 0.25f, 0f).Whole;          // remainder dropped
            var step = AccrualPolicy.Accrue(1, 0.25f, carry);              // remainder kept
            carried += step.Whole;
            carry = step.Remainder;
        }
        Check("dropping the remainder pays nothing at all below rate 1", starved == 0);
        Check("...while carrying it pays the correct total", carried == 5);

        Check("non-positive damage pays nothing but preserves the carry",
            AccrualPolicy.Accrue(0, 0.5f, 0.75f) == (0, 0.75f));
        Check("a non-positive rate pays nothing but preserves the carry",
            AccrualPolicy.Accrue(100, 0f, 0.75f) == (0, 0.75f));
        Check("a corrupted negative remainder is clamped rather than paying negative",
            AccrualPolicy.Accrue(4, 1f, -100f).Whole == 4);

        // -------------------------------------------------------- ParticipantPolicy
        Check("an effect applies between two opposing players",
            ParticipantPolicy.AppliesBetween(ownerId: 1, otherId: 2, areAllies: false));
        Check("self-damage never applies — rocket-jumping must not tax the jumper",
            !ParticipantPolicy.AppliesBetween(1, 1, false));
        Check("ally damage never applies", !ParticipantPolicy.AppliesBetween(1, 2, true));
        Check("a non-player sentinel source never applies",
            !ParticipantPolicy.AppliesBetween(1, -1, false)
            && !ParticipantPolicy.AppliesBetween(1, -10, false)
            && !ParticipantPolicy.AppliesBetween(1, 0, false));
        Check("a non-player owner never applies", !ParticipantPolicy.AppliesBetween(0, 2, false));

        // -------------------------------------------------------- KillRewardPolicy
        Check("a real kill on an enemy player rewards per copy",
            KillRewardPolicy.ResolveReward(killerId: 1, victimId: 2, areAllies: false,
                ownedCopies: 2, rewardPerCopy: 15) == 30);
        Check("a player-versus-environment kill (victim 0) still rewards",
            KillRewardPolicy.ResolveReward(1, 0, false, 1, 15) == 15);
        Check("an enemy or environment killer never rewards",
            KillRewardPolicy.ResolveReward(-1, 2, false, 1, 15) == 0
            && KillRewardPolicy.ResolveReward(0, 2, false, 1, 15) == 0);
        Check("a self-kill never rewards", KillRewardPolicy.ResolveReward(3, 3, false, 1, 15) == 0);
        Check("an ally kill never rewards", KillRewardPolicy.ResolveReward(1, 2, true, 1, 15) == 0);
        Check("owning no copies rewards nothing",
            KillRewardPolicy.ResolveReward(1, 2, false, 0, 15) == 0);
        Check("a zero configured reward yields nothing",
            KillRewardPolicy.ResolveReward(1, 2, false, 3, 0) == 0);

        // -------------------------------------------------------------- ReactiveHit
        var hit = new ReactiveHit(Amount: 40, SourceId: 7, Kind: Explosion);
        Check("a reactive hit carries exactly amount, source and kind",
            hit.Amount == 40 && hit.SourceId == 7 && hit.Kind == Explosion);
        Check("reactive hits compare by value",
            hit == new ReactiveHit(40, 7, Explosion));

        // ------------------------------------------------- one worked reactive flow
        var lastProc = -1.0;
        var procs = 0;
        double[] hitTimes = { 0.0, 0.5, 1.0, 3.0, 3.1, 6.0 };
        foreach (var time in hitTimes)
        {
            if (!ProcPolicy.ShouldProc(Rules, Normal, 1, time, lastProc, 3f)) continue;
            procs++;
            lastProc = time;
        }
        Check("a 3s cooldown over six hits at 0/0.5/1/3/3.1/6 fires exactly three times",
            procs == 3);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
