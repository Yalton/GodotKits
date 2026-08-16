#nullable enable
using Godot;
using System.Linq;
using BotSkillKit;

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

    private static BotSkillTuning Novice =>
        new(aim: 0f, parry: 0f, dodge: 0f, grenade: 0f, positioning: 0f, awareness: 0f);

    public override void _Ready()
    {
        var elite = BotSkillTuning.Elite;
        var novice = Novice;

        // ------------------------------------------------------- the axis contract
        Check("Elite maxes every axis",
            Mathf.IsEqualApprox(elite.Aim, 1f) && Mathf.IsEqualApprox(elite.Parry, 1f)
            && Mathf.IsEqualApprox(elite.Dodge, 1f) && Mathf.IsEqualApprox(elite.Grenade, 1f)
            && Mathf.IsEqualApprox(elite.Positioning, 1f) && Mathf.IsEqualApprox(elite.Awareness, 1f));

        Check("axes are clamped to 0..1 rather than trusted",
            Mathf.IsEqualApprox(new BotSkillTuning(5f, -3f, 0.5f, 0f, 1f, 2f).Aim, 1f)
            && Mathf.IsZeroApprox(new BotSkillTuning(5f, -3f, 0.5f, 0f, 1f, 2f).Parry));

        // THE contract: at 1.0 every handicap knob is off, so Elite behaves exactly as an
        // untuned bot and difficulty scales downward from full competence.
        Check("at full Aim there is no aim drift", Mathf.IsZeroApprox(elite.AimDriftDeg));
        Check("at full Aim there is no trigger delay", Mathf.IsZeroApprox(elite.TriggerDelaySec));
        Check("at full Aim the burst gate is off (continuous fire)",
            Mathf.IsZeroApprox(elite.BurstOffSec));
        Check("at full Aim fire range is unscaled", Mathf.IsEqualApprox(elite.FireRangeScale, 1f));
        Check("at full Parry there is no whiff chance", Mathf.IsZeroApprox(elite.ParryWhiffChance));
        Check("at full Dodge nothing is ignored", Mathf.IsZeroApprox(elite.DodgeIgnoreChance));
        Check("at full Dodge there is no reaction delay", Mathf.IsZeroApprox(elite.DodgeReactionSec));
        Check("at full Awareness acquisition is instant",
            Mathf.IsZeroApprox(elite.TargetAcquireDelaySec));
        Check("at full Awareness nothing is overlooked",
            Mathf.IsZeroApprox(elite.TargetOverlookChance));

        // The two documented exceptions: capabilities the original bot never had at all.
        Check("target leading is a capability Elite gains, not a handicap it loses",
            Mathf.IsEqualApprox(elite.TargetLeadFraction, 1f)
            && Mathf.IsZeroApprox(novice.TargetLeadFraction));
        Check("projectile dodging is the other — even Elite is not perfect at it",
            elite.ProjectileDodgeIgnoreChance > 0f && novice.ProjectileDodgeIgnoreChance > elite.ProjectileDodgeIgnoreChance);

        // --------------------------------------------------- a novice is handicapped
        Check("a novice's aim wanders", novice.AimDriftDeg > 0f);
        Check("...hesitates on the trigger", novice.TriggerDelaySec > 0f);
        Check("...fires in bursts rather than continuously", novice.BurstOffSec > 0f);
        Check("...engages at shorter range", novice.FireRangeScale < elite.FireRangeScale);
        Check("...whiffs parries", novice.ParryWhiffChance > 0f);
        Check("...often fails to react at all", novice.DodgeIgnoreChance > 0f);
        Check("...is slow to notice a target", novice.TargetAcquireDelaySec > 0f);

        // ------------------------------------------------------- axes are independent
        var sniper = new BotSkillTuning(aim: 1f, parry: 0f, dodge: 0f, grenade: 0f,
                                        positioning: 0f, awareness: 1f);
        Check("one axis can be maxed while others are floored — lethal aim, no movement skill",
            Mathf.IsZeroApprox(sniper.AimDriftDeg) && sniper.StrafeLegMinSec > elite.StrafeLegMinSec);
        Check("...which is the point: no single difficulty dial can express that combination",
            Mathf.IsZeroApprox(sniper.TargetOverlookChance) && sniper.DodgeIgnoreChance > 0f);

        var tweaked = elite.WithAim(0.2f);
        Check("a per-axis setter changes only its own axis",
            Mathf.IsEqualApprox(tweaked.Aim, 0.2f) && Mathf.IsEqualApprox(tweaked.Parry, 1f)
            && Mathf.IsEqualApprox(tweaked.Dodge, 1f) && Mathf.IsEqualApprox(tweaked.Awareness, 1f));

        // Every handicap knob should move monotonically with its axis.
        Check("aim drift falls monotonically as the Aim axis rises",
            Enumerable.Range(0, 10)
                .Select(i => new BotSkillTuning(i / 9f, 1f, 1f, 1f, 1f, 1f).AimDriftDeg)
                .Zip(Enumerable.Range(1, 9).Select(i => new BotSkillTuning(i / 9f, 1f, 1f, 1f, 1f, 1f).AimDriftDeg))
                .All(pair => pair.Second <= pair.First));

        // --------------------------------------------------------- AimDriftModel
        var drift = new AimDriftModel();
        Check("a drift model starts dead-on", Mathf.IsZeroApprox(drift.CurrentDeg));

        for (var i = 0; i < 30; i++) drift.Tick(0.05, driftDeg: 9f, retargetSec: 0.5f, roll01: 1f);
        Check("drifting moves the aim off centre", Mathf.Abs(drift.CurrentDeg) > 0.5f);
        Check("...but never past the configured half-width", Mathf.Abs(drift.CurrentDeg) <= 9.001f);

        var offCentre = drift.CurrentDeg;
        drift.Tick(0.05, driftDeg: 0f, retargetSec: 0.5f, roll01: 0.5f);
        Check("dropping the drift to zero snaps back to dead-on immediately, not gradually",
            Mathf.IsZeroApprox(drift.CurrentDeg) && !Mathf.IsZeroApprox(offCentre));

        // The bug the source fixed: a zero-drift tick used to return early and leave the
        // retarget timer frozen, so raising the axis again eased toward a stale destination.
        var restored = drift.Tick(0.05, driftDeg: 9f, retargetSec: 0.5f, roll01: 0f);
        Check("...and re-enabling drift retargets fresh rather than easing to a stale destination",
            restored <= 0f);

        var divideGuard = new AimDriftModel();
        divideGuard.Tick(0.05, driftDeg: 9f, retargetSec: 0f, roll01: 1f);
        Check("a zero retarget interval does not produce NaN and freeze the aim",
            !float.IsNaN(divideGuard.CurrentDeg));

        // -------------------------------------------------------------- BurstGate
        var gate = new BurstGate();
        Check("a fresh gate is firing", gate.IsFiring);
        Check("a zero off-time is continuous fire, whatever the timer says",
            gate.Tick(1.0, onSec: 0.5f, offSec: 0f));

        var burst = new BurstGate();
        burst.PrimeFiring(0.5f);
        Check("a primed gate opens the engagement firing", burst.Tick(0.1, 0.5f, 0.5f));
        Check("...and keeps firing through the on phase", burst.Tick(0.3, 0.5f, 0.5f));
        Check("...then flips off when the on phase expires", !burst.Tick(0.2, 0.5f, 0.5f));
        Check("...and back on after the off phase", burst.Tick(0.6, 0.5f, 0.5f));

        // Priming exists because a default gate flips straight to OFF on its first tick, which
        // read in playtest as the bot not having noticed you.
        var unprimed = new BurstGate();
        var firstTick = unprimed.Tick(0.016, 0.5f, 0.5f);
        var primed = new BurstGate();
        primed.PrimeFiring(0.5f);
        Check("priming is what stops a fresh engagement opening silently",
            primed.Tick(0.016, 0.5f, 0.5f) && !firstTick);

        // ------------------------------------------------------ StepProgressMonitor
        var monitor = new StepProgressMonitor { NudgeAfterSec = 0.6f, AbandonAfterSec = 1.6f };
        Check("closing on a waypoint is not a stall",
            monitor.Tick(0, 1, 1, 100f, true, 0.1f) == StallVerdict.None
            && monitor.Tick(0, 1, 1, 80f, true, 0.1f) == StallVerdict.None);

        var stuck = new StepProgressMonitor { NudgeAfterSec = 0.5f, AbandonAfterSec = 1.0f };
        var verdicts = Enumerable.Range(0, 15)
            .Select(_ => stuck.Tick(3, 4, 4, 100f, wantsToMove: true, dt: 0.1f)).ToList();
        Check("no progress for a while escalates to a nudge",
            verdicts.Contains(StallVerdict.Nudge));
        Check("...and then to abandoning the path", verdicts.Contains(StallVerdict.Abandon));
        Check("...in that order", verdicts.IndexOf(StallVerdict.Nudge) < verdicts.IndexOf(StallVerdict.Abandon));

        var notMoving = new StepProgressMonitor { NudgeAfterSec = 0.2f, AbandonAfterSec = 0.4f };
        var idle = Enumerable.Range(0, 20)
            .Select(_ => notMoving.Tick(0, 1, 1, 100f, wantsToMove: false, dt: 0.1f)).ToList();
        Check("a bot that is not trying to move is not stalled",
            idle.All(v => v == StallVerdict.None));

        // The identity rule: a replan handing back the same step at the same index IS the
        // livelock, so the clock deliberately does not reset there.
        var livelock = new StepProgressMonitor { NudgeAfterSec = 0.3f, AbandonAfterSec = 0.6f };
        var repeated = Enumerable.Range(0, 12)
            .Select(_ => livelock.Tick(2, 5, 5, 100f, true, 0.1f)).ToList();
        Check("a repeated identical step does not reset the stall clock — that case is the livelock",
            repeated.Contains(StallVerdict.Abandon));

        var moved = new StepProgressMonitor { NudgeAfterSec = 0.3f, AbandonAfterSec = 0.6f };
        var progressing = Enumerable.Range(0, 12)
            .Select(i => moved.Tick(i, 5 + i, 5, 100f, true, 0.1f)).ToList();
        Check("advancing to a new step does reset it",
            progressing.All(v => v == StallVerdict.None));

        moved.Reset();
        Check("Reset clears the stall state",
            moved.Tick(2, 5, 5, 100f, true, 0.1f) == StallVerdict.None);

        // -------------------------------------------------------- BotCombatPolicy
        var policy = new BotCombatPolicy();
        Check("a grenade is refused without one to throw",
            !policy.TryThrowGrenade(500f, true, hasGrenade: false, budgetRemaining: 5, now: 0));
        Check("...and refused with no line of sight",
            !policy.TryThrowGrenade(500f, hasLos: false, hasGrenade: true, budgetRemaining: 5, now: 0));
        Check("...and refused with no budget left",
            !policy.TryThrowGrenade(500f, true, true, budgetRemaining: 0, now: 0));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
