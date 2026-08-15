using Godot;
using SmokeKit;

public class FailHarness : SmokeHarness
{
    public override void _Initialize()
    {
        Smoke.Check(false, "deliberately failing check");
        Smoke.Finish(this, nameof(FailHarness));
    }
}
