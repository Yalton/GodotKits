using Godot;
using SmokeKit;

public class PassHarness : SmokeHarness
{
    public override void _Initialize()
    {
        Smoke.Check(1 + 1 == 2, "arithmetic works");
        Smoke.Finish(this, nameof(PassHarness));
    }
}
