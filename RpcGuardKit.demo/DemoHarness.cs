using Godot;
using System.Linq;
using RpcGuardKit;

public partial class DemoHarness : Node
{
    private int _passed;
    private int _total;
    private long _now;

    private void Check(string label, bool ok)
    {
        _total++;
        if (ok) _passed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")}  {label}");
    }

    public override void _Ready()
    {
        _now = 0;
        var limiter = new RpcRateLimiter(() => _now);

        Check("the first call within a window is allowed",
            limiter.Allow(peerId: 1, action: "shoot", maximum: 3, windowMs: 1000));

        limiter.Allow(1, "shoot", 3, 1000);
        limiter.Allow(1, "shoot", 3, 1000);
        Check("a call over the cap within the window is denied",
            !limiter.Allow(1, "shoot", 3, 1000));

        _now = 1001;
        Check("the window rolls over and allows again",
            limiter.Allow(1, "shoot", 3, 1000));

        _now = 0;
        var perPeer = new RpcRateLimiter(() => _now);
        for (int i = 0; i < 3; i++) perPeer.Allow(1, "shoot", 3, 1000);
        Check("one peer's budget does not consume another's",
            perPeer.Allow(peerId: 2, action: "shoot", maximum: 3, windowMs: 1000));

        var perAction = new RpcRateLimiter(() => _now);
        for (int i = 0; i < 3; i++) perAction.Allow(1, "shoot", 3, 1000);
        Check("one action's budget does not consume another's",
            perAction.Allow(1, "reload", 3, 1000));

        var forgetful = new RpcRateLimiter(() => _now);
        for (int i = 0; i < 3; i++) forgetful.Allow(1, "shoot", 3, 1000);
        for (int i = 0; i < 3; i++) forgetful.Allow(2, "shoot", 3, 1000);
        forgetful.Forget(1);
        Check("Forget clears a peer's history",
            forgetful.Allow(1, "shoot", 3, 1000));
        Check("Forget does not clear another peer's history",
            !forgetful.Allow(2, "shoot", 3, 1000));

        var invalidConfig = new RpcRateLimiter(() => _now);
        Check("a zero maximum is rejected",
            !invalidConfig.Allow(1, "shoot", 0, 1000));
        Check("a zero window is rejected",
            !invalidConfig.Allow(1, "shoot", 1, 0));
        Check("a negative maximum is rejected",
            !invalidConfig.Allow(1, "shoot", -1, 1000));

        _now = 0;
        var cooldowns = new RpcCooldowns(() => _now);
        Check("a fresh cooldown can be consumed",
            cooldowns.TryConsume(1, "dash", 500));
        Check("a cooldown cannot be consumed twice inside its window",
            !cooldowns.TryConsume(1, "dash", 500));
        _now = 501;
        Check("a cooldown can be consumed once it has elapsed",
            cooldowns.TryConsume(1, "dash", 500));

        var cooldownScopes = new RpcCooldowns(() => _now);
        Check("cooldowns are scoped per peer and action",
            cooldownScopes.TryConsume(1, "a", 500) &&
            cooldownScopes.TryConsume(2, "a", 500) &&
            cooldownScopes.TryConsume(1, "b", 500));

        Check("a negative cooldown is rejected",
            !new RpcCooldowns(() => _now).TryConsume(1, "a", -1));

        Check("WithinDistance accepts a point inside the radius",
            RpcSecurity.WithinDistance(Vector3.Zero, new Vector3(1, 0, 0), 2f, "grab", 1));
        Check("WithinDistance rejects a point outside the radius",
            !RpcSecurity.WithinDistance(Vector3.Zero, new Vector3(5, 0, 0), 2f, "grab", 1));

        Check("RequireSender accepts a matching sender",
            RpcSecurity.RequireSender(7, 7, "move"));
        Check("RequireSender rejects a mismatched sender",
            !RpcSecurity.RequireSender(7, 8, "move"));

        // RequireState's signature changed while porting: it now takes the
        // caller's state type as a generic parameter instead of the host
        // project's SessionManager.SessionState enum, so the module carries
        // no knowledge of what a "session" is. Exercise the ported form.
        Check("RequireState accepts a state in the allowed set",
            RpcSecurity.RequireState(1, "connect", 1, 2));
        Check("RequireState rejects a state outside the allowed set",
            !RpcSecurity.RequireState(3, "connect", 1, 2));

        // Godot 4.6 auto-attaches an OfflineMultiplayerPeer to every
        // SceneTree, which reports IsServer() == true even with no real peer
        // connected (see RpcSecurity.RequireServer). Confirm a single-player/
        // no-network run does NOT silently pass this server-authority check.
        Check("RequireServer rejects an offline build with no real multiplayer peer",
            !RpcSecurity.RequireServer(this, "shoot"));

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
