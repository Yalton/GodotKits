#nullable enable
using Godot;
using System.Collections.Generic;
using System.Linq;
using AbilityKit;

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

    private static readonly AbilityDef Bolt = new("bolt", ResourceCost: 25f, CooldownSeconds: 5f);
    private static readonly AbilityDef Charged = new("nova", ResourceCost: 40f, CooldownSeconds: 8f,
        ChargeSeconds: 1f, InterruptibleByDamage: true);
    private static readonly AbilityDef Sturdy = new("brace", ResourceCost: 10f, CooldownSeconds: 3f,
        ChargeSeconds: 1f, InterruptibleByDamage: false);
    private static readonly AbilityDef Beam = new("beam", CooldownSeconds: 10f, IsContinuous: true,
        DrainPerSecond: 10f, MinStartResource: 15f);

    public override void _Ready()
    {
        // -------------------------------------------------------------- equipping
        var rt = new AbilityRuntime();
        Check("an empty slot cannot be cast", rt.CanCast(0, 100f) == CastRejection.EmptySlot);

        rt.Equip(0, Bolt);
        Check("an equipped ability is readable", rt.Equipped(0)?.Id == "bolt");
        Check("...and can be cast with resource in hand", rt.CanCast(0, 100f) == CastRejection.Accepted);

        // ---------------------------------------------------------- instant cast
        Check("an instant cast is accepted", rt.TryCast(0, 100f, out var spent) == CastRejection.Accepted);
        Check("...and reports the resource to deduct", Mathf.IsEqualApprox(spent, 25f));
        Check("...and starts its cooldown immediately",
            Mathf.IsEqualApprox(rt.CooldownRemaining(0), 5f));
        Check("...so a second cast is refused", rt.CanCast(0, 100f) == CastRejection.OnCooldown);

        rt.Tick(4.0, 100f, out var finished, out _);
        Check("a cooldown mid-way reports nothing finished", finished.Count == 0);
        Check("...and still blocks", rt.CanCast(0, 100f) == CastRejection.OnCooldown);

        rt.Tick(1.5, 100f, out finished, out _);
        Check("a cooldown reaching zero is reported once",
            finished.Count == 1 && finished[0].Slot == 0);
        Check("...clamped at zero rather than going negative",
            Mathf.IsZeroApprox(rt.CooldownRemaining(0)));
        Check("...and the slot is castable again", rt.CanCast(0, 100f) == CastRejection.Accepted);
        rt.Tick(1.0, 100f, out finished, out _);
        Check("a finished cooldown is not reported twice", finished.Count == 0);

        // --------------------------------------------------------------- resource
        Check("too little resource refuses the cast",
            rt.CanCast(0, 24f) == CastRejection.InsufficientResource);
        Check("exactly enough is enough", rt.CanCast(0, 25f) == CastRejection.Accepted);
        Check("a refused cast spends nothing",
            rt.TryCast(0, 10f, out var nothing) == CastRejection.InsufficientResource
            && Mathf.IsZeroApprox(nothing));

        // ----------------------------------------------------------- charge-up
        var charge = new AbilityRuntime();
        charge.Equip(1, Charged);
        Check("a charge-up cast is accepted", charge.TryCast(1, 100f, out var upfront) == CastRejection.Accepted);
        Check("...and spends nothing up front — a charge pays when it lands",
            Mathf.IsZeroApprox(upfront));
        Check("...and starts no cooldown yet", Mathf.IsZeroApprox(charge.CooldownRemaining(1)));
        Check("...and reports that it is charging", charge.IsCharging(1));

        charge.Tick(0.5, 100f, out _, out var ended);
        Check("a charge in progress ends nothing", ended.Count == 0);
        Check("...and reports its progress", Mathf.IsEqualApprox(charge.ChargeProgress(1), 0.5f));
        Check("recasting into an in-progress charge is refused",
            charge.CanCast(1, 100f) == CastRejection.AlreadyCasting);

        charge.Tick(0.6, 100f, out _, out ended);
        Check("a completed charge is reported once",
            ended.Count == 1 && ended[0].Reason == CastEndReason.Completed && ended[0].Slot == 1);
        Check("...and only then starts the cooldown",
            Mathf.IsEqualApprox(charge.CooldownRemaining(1), 8f));
        Check("...and stops charging", !charge.IsCharging(1));
        Check("charge progress is zero when not charging",
            Mathf.IsZeroApprox(charge.ChargeProgress(1)));

        // -------------------------------------------------------- interruption
        var hit = new AbilityRuntime();
        hit.Equip(1, Charged);
        hit.TryCast(1, 100f, out _);
        hit.Tick(0.5, 100f, out _, out _);
        var interrupted = hit.CancelCharge(1, fromDamage: true);
        Check("damage interrupts an interruptible charge",
            interrupted is { Reason: CastEndReason.Interrupted } && !hit.IsCharging(1));
        Check("an interrupted charge starts NO cooldown — losing the effect is punishment enough",
            Mathf.IsZeroApprox(hit.CooldownRemaining(1)));
        Check("...and it can be recast at once", hit.CanCast(1, 100f) == CastRejection.Accepted);

        var tough = new AbilityRuntime();
        tough.Equip(2, Sturdy);
        tough.TryCast(2, 100f, out _);
        Check("damage does not interrupt an ability that shrugs it off",
            tough.CancelCharge(2, fromDamage: true) is null && tough.IsCharging(2));
        Check("...but the caller can still cancel it deliberately",
            tough.CancelCharge(2, fromDamage: false) is { Reason: CastEndReason.Released });

        var many = new AbilityRuntime();
        many.Equip(0, Charged);
        many.Equip(1, Sturdy);
        many.TryCast(0, 100f, out _);
        many.TryCast(1, 100f, out _);
        var swept = many.InterruptAll();
        Check("InterruptAll cancels only the charges damage can interrupt",
            swept.Count == 1 && swept[0].Slot == 0 && many.IsCharging(1));

        Check("cancelling when nothing is charging returns nothing",
            new AbilityRuntime().CancelCharge(9) is null);

        // ------------------------------------------------------ continuous stream
        var stream = new AbilityRuntime();
        stream.Equip(3, Beam);
        Check("a stream is gated on its own minimum, not on a full cost",
            stream.CanCast(3, 15f) == CastRejection.Accepted
            && stream.CanCast(3, 14f) == CastRejection.InsufficientResource);
        Check("the gate value is readable for a cost bar",
            Mathf.IsEqualApprox(Beam.GateResource, 15f));

        stream.TryCast(3, 100f, out var streamUpfront);
        Check("starting a stream costs nothing up front", Mathf.IsZeroApprox(streamUpfront));
        Check("...and reports that it is streaming", stream.IsStreaming(3));

        var drained = stream.Tick(2.0, 100f, out _, out ended);
        Check("a running stream drains per second", Mathf.IsEqualApprox(drained, 20f));
        Check("...and does not end on its own while resource lasts", ended.Count == 0);
        Check("...tracking how long it has run", Mathf.IsEqualApprox(stream.StreamElapsed(3), 2f));

        var releaseResult = stream.ReleaseStream(3);
        Check("releasing ends the stream and reports how long it ran",
            releaseResult is { Reason: CastEndReason.Released } r && Mathf.IsEqualApprox(r.ElapsedSeconds, 2f));
        Check("a stream's cooldown is its base plus how long it actually ran",
            Mathf.IsEqualApprox(stream.CooldownRemaining(3), 12f));
        Check("...so tapping it is not strictly better than holding it",
            !stream.IsStreaming(3));

        Check("releasing when nothing is streaming returns nothing",
            new AbilityRuntime().ReleaseStream(3) is null);

        var dry = new AbilityRuntime();
        dry.Equip(3, Beam);
        dry.TryCast(3, 25f, out _);
        dry.Tick(3.0, 25f, out _, out ended);
        Check("running the caster dry ends the stream by itself",
            ended.Count == 1 && ended[0].Reason == CastEndReason.ResourceExhausted);
        Check("...and still applies the run-length cooldown",
            dry.CooldownRemaining(3) > 10f);

        // ------------------------------------------------------------- swapping
        var swap = new AbilityRuntime();
        swap.Equip(0, Bolt);
        swap.TryCast(0, 100f, out _);
        Check("a cast leaves the slot cooling", Mathf.IsEqualApprox(swap.CooldownRemaining(0), 5f));
        swap.Equip(0, Charged);
        Check("swapping an ability keeps the cooldown, so swapping is not a free reset",
            Mathf.IsEqualApprox(swap.CooldownRemaining(0), 5f));
        Check("...and the new ability is what is equipped", swap.Equipped(0)?.Id == "nova");

        swap.Equip(0, null);
        Check("clearing a slot empties it", swap.Equipped(0) is null);

        // ------------------------------------------------------------ lifecycle
        var reset = new AbilityRuntime();
        reset.Equip(0, Bolt);
        reset.TryCast(0, 100f, out _);
        reset.ResetCooldowns();
        Check("ResetCooldowns clears cooldowns but keeps equipment",
            Mathf.IsZeroApprox(reset.CooldownRemaining(0)) && reset.Equipped(0)?.Id == "bolt");
        reset.Clear();
        Check("Clear forgets the slots entirely", reset.Equipped(0) is null);

        Check("ticking an empty runtime reports nothing and drains nothing",
            Mathf.IsZeroApprox(new AbilityRuntime().Tick(1.0, 100f, out var f2, out var e2))
            && f2.Count == 0 && e2.Count == 0);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
