using Godot;
using System.Linq;
using InteractKit;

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

    private sealed class Door : IInteractable
    {
        public string Prompt { get; set; } = "Open";
        public bool Disabled { get; set; }
        public bool RequiresHold { get; set; }
        public float HoldDuration { get; set; } = 0.75f;
        public bool AllowOnHost { get; set; } = true;
        public long LastValidatedSender { get; private set; } = -1;

        public bool ValidateOnHost(long senderId)
        {
            LastValidatedSender = senderId;
            return AllowOnHost;
        }
    }

    private static InteractionRequest Valid(long peer = 7, float distance = 1f) =>
        new(SenderId: peer, ClaimedPeerId: peer, DistanceToTarget: distance);

    public override void _Ready()
    {
        var gate = new InteractionGate(reach: 4.5f);

        // -------------------------------------------------------------- happy path
        Check("a well-formed request in reach is accepted",
            gate.Evaluate(Valid()) == InteractionRejection.Accepted);

        // ------------------------------------------------------------- identity
        Check("a sender claiming to act as another peer is refused as a mismatch",
            gate.Evaluate(new InteractionRequest(SenderId: 7, ClaimedPeerId: 9, DistanceToTarget: 1f))
                == InteractionRejection.SenderMismatch);
        Check("identity is checked before reach, so a spoof is not masked by a distance failure",
            gate.Evaluate(new InteractionRequest(7, 9, DistanceToTarget: 9999f))
                == InteractionRejection.SenderMismatch);

        Check("a locally-invoked request coerces sender 0 to the host's own id",
            InteractionGate.ResolveSenderId(0, 1) == 1);
        Check("...and a genuine remote sender id is left alone",
            InteractionGate.ResolveSenderId(42, 1) == 42);
        Check("the host can therefore use its own interactables",
            gate.Evaluate(new InteractionRequest(
                SenderId: InteractionGate.ResolveSenderId(0, 1), ClaimedPeerId: 1,
                DistanceToTarget: 1f)) == InteractionRejection.Accepted);

        // ---------------------------------------------------------------- reach
        Check("a target inside reach passes",
            gate.Evaluate(Valid(distance: 4.4f)) == InteractionRejection.Accepted);
        Check("a target beyond reach is refused",
            gate.Evaluate(Valid(distance: 4.6f)) == InteractionRejection.OutOfReach);
        Check("an unresolvable interactor fails closed rather than skipping the check",
            gate.Evaluate(Valid(distance: float.MaxValue)) == InteractionRejection.OutOfReach);

        // ------------------------------------------------------- the other gates
        Check("no line of sight is refused — no reaching through walls",
            gate.Evaluate(Valid() with { HasLineOfSight = false })
                == InteractionRejection.NoLineOfSight);
        Check("a disabled target is refused",
            gate.Evaluate(Valid() with { TargetDisabled = true }) == InteractionRejection.Disabled);
        Check("a cooling-down target is refused",
            gate.Evaluate(Valid() with { CooldownRemainingSeconds = 0.5f })
                == InteractionRejection.OnCooldown);
        Check("a rate-limited sender is refused",
            gate.Evaluate(Valid() with { WithinRateLimit = false })
                == InteractionRejection.RateLimited);
        Check("a session that disallows interaction refuses everything",
            gate.Evaluate(Valid() with { SessionAllowsInteraction = false })
                == InteractionRejection.WrongSessionState);

        // ------------------------------------------------------ per-target rules
        var door = new Door();
        Check("a target with no objection is accepted",
            gate.Evaluate(Valid(), door) == InteractionRejection.Accepted);
        Check("...and it was told who asked",
            door.LastValidatedSender == 7);

        door.AllowOnHost = false;
        Check("a target's own rule can refuse, distinctly from the generic gates",
            gate.Evaluate(Valid(), door) == InteractionRejection.RefusedByTarget);

        door.AllowOnHost = true;
        door.Disabled = true;
        Check("a disabled target is refused without consulting its rule",
            gate.Evaluate(Valid(), door) == InteractionRejection.Disabled);
        door.Disabled = false;

        Check("a null target is refused rather than throwing",
            gate.Evaluate(Valid(), null) == InteractionRejection.Disabled);
        Check("the generic gates still run before the target's rule",
            gate.Evaluate(Valid(distance: 99f), door) == InteractionRejection.OutOfReach);

        // ------------------------------------------------------- InteractionHold
        var tap = new Door { RequiresHold = false };
        var hold = new InteractionHold();
        Check("a tap-style target completes on the first frame the button is down",
            hold.Advance(tap, holding: true, delta: 0.016));
        Check("...and does not complete again while still held",
            !hold.Advance(tap, true, 0.016));
        Check("...and reports full progress", Mathf.IsEqualApprox(hold.Progress, 1f));

        hold.Advance(tap, holding: false, delta: 0.016);
        Check("releasing clears the latch", !hold.IsComplete && Mathf.IsZeroApprox(hold.Progress));
        Check("...so the next press completes again", hold.Advance(tap, true, 0.016));

        var heavy = new Door { RequiresHold = true, HoldDuration = 1f };
        var slow = new InteractionHold();
        Check("a hold-style target does not complete immediately",
            !slow.Advance(heavy, true, 0.25));
        Check("...and reports partial progress", Mathf.IsEqualApprox(slow.Progress, 0.25f));
        slow.Advance(heavy, true, 0.5);
        Check("...accumulating across frames", Mathf.IsEqualApprox(slow.Progress, 0.75f));
        Check("...and completes when the duration is reached", slow.Advance(heavy, true, 0.25));
        Check("...exactly once", !slow.Advance(heavy, true, 0.25));

        var abandoned = new InteractionHold();
        abandoned.Advance(heavy, true, 0.9);
        abandoned.Advance(heavy, false, 0.016);
        Check("letting go part-way through discards the progress",
            Mathf.IsZeroApprox(abandoned.Progress));

        var switched = new InteractionHold();
        switched.Advance(heavy, true, 0.9);
        var other = new Door { RequiresHold = true, HoldDuration = 1f };
        switched.Advance(other, true, 0.016);
        Check("looking away to another target resets progress rather than carrying it over",
            switched.Progress < 0.1f);
        Check("...and the new target is tracked", ReferenceEquals(switched.Target, other));

        var nothing = new InteractionHold();
        Check("aiming at nothing never completes", !nothing.Advance(null, true, 5.0));

        var zeroLength = new Door { RequiresHold = true, HoldDuration = 0f };
        Check("a hold target with a zero duration completes rather than dividing by zero",
            new InteractionHold().Advance(zeroLength, true, 0.016));

        // ------------------------------------------------------- PromptFormatter
        Check("an enabled target shows its prompt",
            PromptFormatter.For(new Door { Prompt = "Open Door" }) == "Open Door");
        Check("a disabled target shows nothing at all, not a greyed prompt",
            PromptFormatter.For(new Door { Disabled = true }) is null);
        Check("no target shows nothing", PromptFormatter.For(null) is null);
        Check("a hold target appends the hold hint when one is given",
            PromptFormatter.For(new Door { Prompt = "Pry", RequiresHold = true }, "[hold]") == "Pry [hold]");
        Check("a tap target ignores the hold hint",
            PromptFormatter.For(new Door { Prompt = "Flip" }, "[hold]") == "Flip");

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
