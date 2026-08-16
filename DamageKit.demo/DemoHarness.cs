using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using DamageKit;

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

    private static readonly BodySpec Spec = HumanoidBodies.Grunt();

    private static List<DamageOutcome> Hit(
        BodyState state, PartId part, float amount, DamageType type = DamageType.Ballistic)
    {
        var outcomes = new List<DamageOutcome>();
        DamageResolver.Resolve(Spec, state,
            new DamageEventData(1, type, amount, part, Vector3.Zero, Vector3.Zero), outcomes);
        return outcomes;
    }

    private static bool Threw<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }

    public override void _Ready()
    {
        // ---------------------------------------------------------------- BodySpec
        Check("the shipped Grunt spec validates",
            !Threw<ArgumentException>(() => Spec.Validate()));

        Check("a spec whose parts carry no Kill effect is rejected as immortal",
            Threw<ArgumentException>(() => new BodySpec
            {
                Poise = 10f, MassKg = 10f,
                Parts = new List<BodyPartSpec>
                {
                    new(PartId.Torso, null, 10f, 1f, 0f, false, Array.Empty<PartEffect>()),
                },
            }.Validate()));

        Check("a duplicate part id is rejected",
            Threw<ArgumentException>(() => new BodySpec
            {
                Poise = 10f, MassKg = 10f,
                Parts = new List<BodyPartSpec>
                {
                    new(PartId.Torso, null, 10f, 1f, 0f, false, new[] { PartEffect.Kill() }),
                    new(PartId.Torso, null, 10f, 1f, 0f, false, new[] { PartEffect.Kill() }),
                },
            }.Validate()));

        Check("a cycle in the parent chain is rejected",
            Threw<ArgumentException>(() => new BodySpec
            {
                Poise = 10f, MassKg = 10f,
                Parts = new List<BodyPartSpec>
                {
                    new(PartId.Torso, PartId.Head, 10f, 1f, 0.5f, false, new[] { PartEffect.Kill() }),
                    new(PartId.Head, PartId.Torso, 10f, 1f, 0.5f, false, new[] { PartEffect.Kill() }),
                },
            }.Validate()));

        Check("IndexOf returns -1 for a part this body does not have",
            Spec.IndexOf(PartId.Torso) >= 0 && new BodySpec
            {
                Poise = 10f, MassKg = 10f,
                Parts = new List<BodyPartSpec>
                {
                    new(PartId.Torso, null, 10f, 1f, 0f, false, new[] { PartEffect.Kill() }),
                },
            }.IndexOf(PartId.Head) == -1);

        // --------------------------------------------------------------- BodyState
        var fresh = new BodyState(Spec);
        var allFull = true;
        for (var i = 0; i < Spec.Parts.Count; i++)
            allFull &= Mathf.IsEqualApprox(fresh.Hp(i), Spec.Parts[i].MaxHp)
                       && !fresh.IsDestroyed(i) && !fresh.IsSevered(i);
        Check("a new body starts at full HP on every part, nothing destroyed or severed",
            allFull && !fresh.IsDead);

        var roundTrip = new BodyState(Spec);
        var headIndex = Spec.IndexOf(PartId.Head);
        var armIndex = Spec.IndexOf(PartId.ArmL);
        roundTrip.SetHp(headIndex, 17.3f);
        roundTrip.SetHp(armIndex, 0f);
        roundTrip.MarkDestroyed(armIndex);
        roundTrip.MarkSevered(armIndex);
        roundTrip.MarkDead(DeathManner.PartGib);
        var restored = BodyState.Deserialize(Spec, roundTrip.Serialize(Spec));

        Check("serialization round-trips part HP within one quantization step",
            Math.Abs(restored.Hp(headIndex) - 17.3f) <= Spec.Parts[headIndex].MaxHp / 255f + 0.001f);
        Check("serialization round-trips destroyed, severed, dead and death manner",
            Mathf.IsZeroApprox(restored.Hp(armIndex)) && restored.IsDestroyed(armIndex)
            && restored.IsSevered(armIndex) && !restored.IsDestroyed(headIndex)
            && restored.IsDead && restored.Manner == DeathManner.PartGib);
        Check("a serialized body is a 5-byte header plus one byte per part",
            new BodyState(Spec).Serialize(Spec).Length == 5 + Spec.Parts.Count);
        Check("deserializing the wrong length throws rather than reading garbage",
            Threw<ArgumentException>(() => BodyState.Deserialize(Spec, new byte[3])));

        // ----------------------------------------------------------- DamageResolver
        var headshot = new BodyState(Spec);
        var headOutcomes = Hit(headshot, PartId.Head, 10f);
        Check("a headshot applies the part's damage multiplier (10 raw becomes 20)",
            headOutcomes.Any(o => o.Kind == OutcomeKind.PartDamaged && o.Part == PartId.Head
                                  && Mathf.IsEqualApprox(o.Value, 20f))
            && Mathf.IsEqualApprox(headshot.Hp(headIndex), 20f));
        Check("...and 10 damage to a 40 HP head does not kill", !headshot.IsDead);

        var transfer = new BodyState(Spec);
        Hit(transfer, PartId.ArmL, 20f);
        Check("limb damage stays on the limb (50 - 20)",
            Mathf.IsEqualApprox(transfer.Hp(armIndex), 30f));
        Check("...and transfers 35% of it into the torso (100 - 7)",
            Mathf.IsEqualApprox(transfer.Hp(Spec.IndexOf(PartId.Torso)), 93f));

        var cleanKill = new BodyState(Spec);
        // 21 raw -> 42 effective against 40 HP: overkill 2, below the 40 gib threshold.
        var cleanOutcomes = Hit(cleanKill, PartId.Head, 21f);
        var died = cleanOutcomes.Where(o => o.Kind == OutcomeKind.Died).ToList();
        Check("destroying the head kills, cleanly when overkill is small",
            died.Count == 1 && died[0].Part == PartId.Head
            && died[0].Manner == DeathManner.CleanRagdoll && cleanKill.IsDead);

        // 45 raw -> 90 effective against 40 max: overkill 50 >= 1.0 x 40 -> PartGib.
        var gibbed = Hit(new BodyState(Spec), PartId.Head, 45f);
        Check("heavy overkill gibs the killing part instead of a clean ragdoll",
            gibbed.Single(o => o.Kind == OutcomeKind.Died).Manner == DeathManner.PartGib);

        var exploded = Hit(new BodyState(Spec), PartId.Torso, 101f, DamageType.Explosive);
        Check("an explosive kill always full-gibs regardless of overkill",
            exploded.Single(o => o.Kind == OutcomeKind.Died).Manner == DeathManner.FullGib);

        var armLoss = new BodyState(Spec);
        var armOutcomes = Hit(armLoss, PartId.ArmL, 55f, DamageType.Sharp);
        Check("destroying an arm reports both destroyed and severed",
            armOutcomes.Any(o => o.Kind == OutcomeKind.PartDestroyed && o.Part == PartId.ArmL)
            && armOutcomes.Any(o => o.Kind == OutcomeKind.PartSevered && o.Part == PartId.ArmL)
            && armLoss.IsSevered(armIndex));
        Check("...and runs its data-driven effects: attack 0 disabled, stagger",
            armOutcomes.Any(o => o.Kind == OutcomeKind.AttackDisabled && Mathf.IsZeroApprox(o.Value))
            && armOutcomes.Any(o => o.Kind == OutcomeKind.Staggered));
        Check("...and losing an arm is not fatal", !armLoss.IsDead);

        var explosiveArm = Hit(new BodyState(Spec), PartId.ArmL, 55f, DamageType.Explosive);
        Check("an explosive sever gibs the part rather than severing it cleanly",
            explosiveArm.Any(o => o.Kind == OutcomeKind.PartGibbed && o.Part == PartId.ArmL)
            && !explosiveArm.Any(o => o.Kind == OutcomeKind.PartSevered));

        var legLoss = Hit(new BodyState(Spec), PartId.LegR, 65f);
        Check("destroying a leg reports the movement slow with its multiplier",
            legLoss.Any(o => o.Kind == OutcomeKind.MovementSlowed && Mathf.IsEqualApprox(o.Value, 0.5f)));

        var destroyedPart = new BodyState(Spec);
        Hit(destroyedPart, PartId.ArmL, 55f);
        var torsoAfterSever = destroyedPart.Hp(Spec.IndexOf(PartId.Torso));
        var afterOutcomes = Hit(destroyedPart, PartId.ArmL, 20f);
        Check("shooting an already-destroyed part deals it no further damage",
            !afterOutcomes.Any(o => o.Kind == OutcomeKind.PartDamaged && o.Part == PartId.ArmL));
        Check("...but still conducts into the parent, so limb fire is never wasted",
            Mathf.IsEqualApprox(destroyedPart.Hp(Spec.IndexOf(PartId.Torso)), torsoAfterSever - 7f));

        var attrition = new BodyState(Spec);
        for (var i = 0; i < 60 && !attrition.IsDead; i++) Hit(attrition, PartId.ArmL, 20f);
        Check("sustained limb fire eventually kills through transfer alone", attrition.IsDead);

        var corpse = new BodyState(Spec);
        Hit(corpse, PartId.Head, 100f);
        Check("a dead body ignores further damage and reports no outcomes",
            Hit(corpse, PartId.Torso, 50f).Count == 0);

        // -------------------------------------------------- ImpactDamageCalculator
        var still = new ImpactDamageCalculator(() => 0);
        Check("impact damage scales with kinetic energy (k x m x v^2)",
            Mathf.IsEqualApprox(still.Compute(1, 1, 10f, 10f), 0.04f * 10f * 100f));
        Check("a contact below the speed floor is free no matter how heavy",
            Mathf.IsZeroApprox(new ImpactDamageCalculator(() => 0).Compute(1, 1, 500f, 2.9f)));
        Check("a single impact is capped",
            Mathf.IsEqualApprox(new ImpactDamageCalculator(() => 0).Compute(1, 1, 100f, 30f), 80f));

        long clock = 0;
        var cooling = new ImpactDamageCalculator(() => clock);
        var firstHit = cooling.Compute(1, 7, 10f, 10f) > 0f;
        var repeatBlocked = Mathf.IsZeroApprox(cooling.Compute(1, 7, 10f, 10f));
        Check("the cooldown blocks a repeat hit on the same (object, target) pair",
            firstHit && repeatBlocked);
        Check("a different target is a fresh pair", cooling.Compute(1, 8, 10f, 10f) > 0f);
        Check("a different object is a fresh pair", cooling.Compute(2, 7, 10f, 10f) > 0f);
        clock = 500;
        Check("the cooldown expires", cooling.Compute(1, 7, 10f, 10f) > 0f);

        var subThreshold = new ImpactDamageCalculator(() => 0);
        var freeContact = Mathf.IsZeroApprox(subThreshold.Compute(1, 7, 10f, 1f));
        Check("a sub-threshold contact does not start the cooldown and suppress the real hit",
            freeContact && subThreshold.Compute(1, 7, 10f, 10f) > 0f);

        Check("the cooldown table tracks one entry per pair", cooling.TrackedPairs == 3);
        cooling.Forget(7);
        Check("Forget evicts every pair naming that id, on either side",
            cooling.TrackedPairs == 1);
        cooling.Reset();
        Check("Reset clears the whole table", cooling.TrackedPairs == 0);

        // ------------------------------------------------------------ PoiseTracker
        long poiseClock = 0;
        var poise = new PoiseTracker(100f, 1000, () => poiseClock);
        Check("an impulse below poise does not knock down", !poise.AddImpulse(40f));
        Check("...and a second one that reaches poise does", poise.AddImpulse(60f));
        Check("triggering clears the window, so the next small hit starts over",
            !poise.AddImpulse(40f));

        long slowClock = 0;
        var slowPoise = new PoiseTracker(100f, 1000, () => slowClock);
        slowPoise.AddImpulse(60f);
        slowClock = 1000;
        Check("an impulse that ages out of the window stops counting",
            !slowPoise.AddImpulse(60f));

        var resetPoise = new PoiseTracker(100f, 1000, () => 0);
        resetPoise.AddImpulse(90f);
        resetPoise.Reset();
        Check("Reset drops accumulated impulse", !resetPoise.AddImpulse(90f));

        // ---------------------------------------------------- DamageQuerySettings
        var settings = new DamageQuerySettings();
        Check("query settings default to a usable hurtbox mask and meta key",
            settings.HurtboxMask == 1u << 4 && settings.PartMetaKey == "damage_part");

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
