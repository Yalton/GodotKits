using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using StatusKit;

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

    /// <summary>Minimal IStatusStack for the harness — a consumer would implement this on
    /// whatever effect object it already has.</summary>
    private sealed record Stack(string DefId, int Element, int Stacks) : IStatusStack;

    private static readonly StatusRules Rules = ElementalPreset.BuildRules();

    public override void _Ready()
    {
        // ------------------------------------------------------------- StatusRules
        Check("an unregistered pair coexists by default",
            Rules.RuleFor(ElementalPreset.Shock, ElementalPreset.Fire) == InteractionRule.None);
        Check("Fire cancels Ice",
            Rules.RuleFor(ElementalPreset.Fire, ElementalPreset.Ice) == InteractionRule.CancelStackForStack);
        Check("...and the preset registered the reverse direction too",
            Rules.RuleFor(ElementalPreset.Ice, ElementalPreset.Fire) == InteractionRule.CancelStackForStack);
        Check("Fire and Wet cancel both ways, so Wet counters Fire as well as setting up Shock",
            Rules.RuleFor(ElementalPreset.Fire, ElementalPreset.Wet) == InteractionRule.CancelStackForStack
            && Rules.RuleFor(ElementalPreset.Wet, ElementalPreset.Fire) == InteractionRule.CancelStackForStack);

        Check("a one-way cancellation stays one-way unless registered mutually",
            new StatusRules().SetCancellation(1, 2, InteractionRule.CancelStackForStack)
                .RuleFor(2, 1) == InteractionRule.None);

        Check("annihilating elements may not share one attack",
            !Rules.MayShareSource(ElementalPreset.Fire, ElementalPreset.Ice));
        Check("coexisting elements may share one attack",
            Rules.MayShareSource(ElementalPreset.Fire, ElementalPreset.Shock)
            && Rules.MayShareSource(ElementalPreset.Wet, ElementalPreset.Ice));

        // ---------------------------------------------------------- StatusResolver
        var noEffects = Array.Empty<IStatusStack>();
        var clean = StatusResolver.Resolve(Rules, noEffects, ElementalPreset.Fire, 3);
        Check("applying to a clean target cancels nothing and lands in full",
            clean.Cancellations.Count == 0 && clean.RemainingStacks == 3);

        var burning = new IStatusStack[] { new Stack("burn", ElementalPreset.Fire, 2) };
        var doused = StatusResolver.Resolve(Rules, burning, ElementalPreset.Wet, 3);
        Check("a Soak onto a burning target cancels the burn stack-for-stack",
            doused.Cancellations.Count == 1
            && doused.Cancellations[0].DefId == "burn"
            && doused.Cancellations[0].Stacks == 2);
        Check("...and the surplus survives to be applied",
            doused.RemainingStacks == 1);

        var soaked = new IStatusStack[] { new Stack("wet", ElementalPreset.Wet, 3) };
        var boiled = StatusResolver.Resolve(Rules, soaked, ElementalPreset.Fire, 1);
        Check("one Fire stack onto three Wet is consumed entirely and applies no burn",
            boiled.Cancellations.Single().Stacks == 1 && boiled.RemainingStacks == 0);

        var mixed = new IStatusStack[]
        {
            new Stack("chill", ElementalPreset.Ice, 1),
            new Stack("wet", ElementalPreset.Wet, 1),
        };
        var throughBoth = StatusResolver.Resolve(Rules, mixed, ElementalPreset.Fire, 3);
        Check("an incoming element is cancelled by every element that counters it",
            throughBoth.Cancellations.Count == 2 && throughBoth.RemainingStacks == 1);

        var shocked = StatusResolver.Resolve(Rules, soaked, ElementalPreset.Shock, 2);
        Check("Shock coexists with Wet — nothing cancels, everything lands",
            shocked.Cancellations.Count == 0 && shocked.RemainingStacks == 2);

        var zeroElement = new IStatusStack[] { new Stack("marker", ElementalPreset.None, 5) };
        Check("an elementless status is skipped rather than matched",
            StatusResolver.Resolve(Rules, zeroElement, ElementalPreset.Fire, 1).RemainingStacks == 1);

        var emptied = new IStatusStack[] { new Stack("burn", ElementalPreset.Fire, 0) };
        Check("an entry already at zero stacks cancels nothing",
            StatusResolver.Resolve(Rules, emptied, ElementalPreset.Wet, 1).RemainingStacks == 1);

        Check("Resolve rejects a null rule set rather than silently coexisting",
            Throws<ArgumentNullException>(() => StatusResolver.Resolve(null!, noEffects, 1, 1)));

        // ------------------------------------------------------------- amplifiers
        var plainAmp = StatusResolver.ResolveAmplifier(Rules, noEffects, ElementalPreset.Shock, out var noneSpent);
        Check("a clean target amplifies nothing",
            plainAmp == StatusAmplifier.Identity && noneSpent.Count == 0);

        var shockAmp = StatusResolver.ResolveAmplifier(Rules, soaked, ElementalPreset.Shock, out var shockSpent);
        Check("Shock on a wet target multiplies damage x3 and duration x1.5",
            Mathf.IsEqualApprox(shockAmp.DamageMultiplier, 3f)
            && Mathf.IsEqualApprox(shockAmp.DurationMultiplier, 1.5f));
        Check("...and deliberately does NOT consume the Wet, so a second shock can land it too",
            shockSpent.Count == 0 && !shockAmp.ConsumesExisting);

        var iceAmp = StatusResolver.ResolveAmplifier(Rules, soaked, ElementalPreset.Ice, out var iceSpent);
        Check("Ice on a wet target doubles freeze duration without touching damage",
            Mathf.IsEqualApprox(iceAmp.DurationMultiplier, 2f)
            && Mathf.IsEqualApprox(iceAmp.DamageMultiplier, 1f));
        Check("...and consumes the Wet, because the water is now ice",
            iceSpent.Count == 1 && iceSpent[0] == ElementalPreset.Wet && iceAmp.ConsumesExisting);

        var doubleWet = new IStatusStack[]
        {
            new Stack("wet_a", ElementalPreset.Wet, 1),
            new Stack("wet_b", ElementalPreset.Wet, 1),
        };
        var stackedAmp = StatusResolver.ResolveAmplifier(Rules, doubleWet, ElementalPreset.Shock, out var spentTwice);
        Check("two entries of the same element amplify once, not twice — no squared payoff",
            Mathf.IsEqualApprox(stackedAmp.DamageMultiplier, 3f));
        Check("...and Shock still spends nothing", spentTwice.Count == 0);

        var doubleWetIce = StatusResolver.ResolveAmplifier(Rules, doubleWet, ElementalPreset.Ice, out var spentOnce);
        Check("a consuming amplifier names its element once however many entries carry it",
            spentOnce.Count == 1 && spentOnce[0] == ElementalPreset.Wet
            && Mathf.IsEqualApprox(doubleWetIce.DurationMultiplier, 2f));

        // ---------------------------------------------------------- ElementIcdLanes
        var lanes = new ElementIcdLanes();
        Check("the first application on a fresh lane is allowed",
            lanes.TryApply(attackerId: 1, element: ElementalPreset.Fire, nowSeconds: 0, icdSeconds: 0.5));
        Check("a second application inside the interval is refused",
            !lanes.TryApply(1, ElementalPreset.Fire, 0.4, 0.5));
        Check("...and refusing does not re-stamp the lane, so the cooldown still expires on time",
            lanes.TryApply(1, ElementalPreset.Fire, 0.5, 0.5));
        Check("a different element is a different lane",
            lanes.TryApply(1, ElementalPreset.Ice, 0.5, 0.5));
        Check("a different attacker is a different lane",
            lanes.TryApply(2, ElementalPreset.Fire, 0.5, 0.5));

        Check("lanes are tracked per (attacker, element)", lanes.TrackedLanes == 3);
        lanes.ForgetAttacker(1);
        Check("ForgetAttacker drops only that attacker's lanes", lanes.TrackedLanes == 1);
        lanes.Reset();
        Check("Reset drops every lane", lanes.TrackedLanes == 0);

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
