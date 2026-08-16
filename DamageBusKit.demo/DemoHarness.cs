using Godot;
using System.Linq;
using DamageBusKit;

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

    private static DamageBus BuildBus() => new(
        new IFramePolicy().Bypass("shotgun", "autocannon", "instakill").BypassPrefix("dot_"),
        new DamageSourceTags().AttributeToPlayer("player", "weapon"));

    public override void _Ready()
    {
        // ---------------------------------------------------------------- ArmorModel
        Check("an unarmoured target takes full damage",
            Mathf.IsEqualApprox(ArmorModel.Reduction(0f, 0f), 1f));
        Check("under-penetrating armor deals nothing at all",
            Mathf.IsZeroApprox(ArmorModel.Reduction(10f, 9.9f)));
        Check("matching armor exactly deals half",
            Mathf.IsEqualApprox(ArmorModel.Reduction(10f, 10f), 0.5f));
        Check("over-penetrating deals full damage",
            Mathf.IsEqualApprox(ArmorModel.Reduction(10f, 10.5f), 1f));
        Check("the exact-match step tolerates float drift rather than flipping on a bit",
            Mathf.IsEqualApprox(ArmorModel.Reduction(0.3f, 0.1f + 0.2f), 0.5f));

        // ------------------------------------------------------------ armor durability
        var (afterPierce, brokeOnPierce) = ArmorModel.ChipDurability(100f, 40f, pierced: true);
        Check("a piercing hit drains full damage from durability",
            Mathf.IsEqualApprox(afterPierce, 60f) && !brokeOnPierce);

        var (afterBlock, brokeOnBlock) = ArmorModel.ChipDurability(100f, 40f, pierced: false);
        Check("a fully blocked hit still drains half, so armor is never an absolute wall",
            Mathf.IsEqualApprox(afterBlock, 80f) && !brokeOnBlock);

        var (broken, broke) = ArmorModel.ChipDurability(30f, 40f, pierced: true);
        Check("draining past zero breaks the armor and clamps at zero",
            Mathf.IsZeroApprox(broken) && broke);

        Check("armor breaks exactly once — a further hit on broken armor does not re-break",
            !ArmorModel.ChipDurability(0f, 40f, true).Broke);
        Check("negative durability means unbreakable and is returned untouched",
            ArmorModel.ChipDurability(-1f, 999f, true) == (-1f, false));
        Check("zero damage chips nothing",
            ArmorModel.ChipDurability(50f, 0f, true) == (50f, false));

        // --------------------------------------------------------------- IFramePolicy
        var iframes = new IFramePolicy().Bypass("shotgun").BypassPrefix("dot_");
        Check("a registered id bypasses invincibility frames", iframes.Bypasses("shotgun"));
        Check("a prefixed family bypasses, so a new effect inherits the rule",
            iframes.Bypasses("dot_burn") && iframes.Bypasses("dot_poison"));
        Check("an unregistered id respects invincibility frames", !iframes.Bypasses("rifle"));
        Check("an empty or null id respects them too",
            !iframes.Bypasses("") && !iframes.Bypasses(null!));
        Check("prefix matching is not substring matching", !iframes.Bypasses("burn_dot_"));

        // ------------------------------------------------------------ DamageSourceTags
        var tags = new DamageSourceTags().AttributeToPlayer("player", "weapon");
        Check("a composed source tag is attributed to the player",
            tags.IsPlayerDamage("player_weapon_shotgun") && tags.IsPlayerDamage("weapon_rifle"));
        Check("an unrelated source is not", !tags.IsPlayerDamage("environment_lava"));
        Check("an empty source is not", !tags.IsPlayerDamage(""));

        // ------------------------------------------------------------------ DamageBus
        var bus = BuildBus();
        var unarmoured = new TargetArmor(HasIFrames: false, ArmorValue: 0f, ArmorDurability: -1f);

        var plain = bus.Resolve(new DamageRequest(50f, 0f, "player_rifle", "rifle"), unarmoured);
        Check("an ordinary hit on an unarmoured target lands in full",
            plain.Result == DamageResult.Hit && Mathf.IsEqualApprox(plain.FinalDamage, 50f));
        Check("...and is attributed to the player", plain.CountsAsPlayerDamage);

        var enemySource = bus.Resolve(new DamageRequest(50f, 0f, "enemy_claw", "claw"), unarmoured);
        Check("enemy damage is not attributed to the player",
            !enemySource.CountsAsPlayerDamage && enemySource.Result == DamageResult.Hit);

        var invincible = new TargetArmor(true, 0f, -1f);
        var refused = bus.Resolve(new DamageRequest(50f, 0f, "player_rifle", "rifle"), invincible);
        Check("invincibility frames refuse an ordinary hit and deal nothing",
            refused.Result == DamageResult.IFrames && Mathf.IsZeroApprox(refused.FinalDamage));

        var pellet = bus.Resolve(new DamageRequest(10f, 0f, "player_weapon", "shotgun"), invincible);
        Check("a bypassing id lands through invincibility frames",
            pellet.Result == DamageResult.Hit && Mathf.IsEqualApprox(pellet.FinalDamage, 10f));
        var tick = bus.Resolve(new DamageRequest(5f, 0f, "environment", "dot_burn"), invincible);
        Check("a damage-over-time tick keeps landing through them too",
            tick.Result == DamageResult.Hit);

        var armoured = new TargetArmor(false, ArmorValue: 10f, ArmorDurability: 100f);
        var blocked = bus.Resolve(new DamageRequest(40f, 5f, "player_rifle", "rifle"), armoured);
        Check("under-penetrating armor reports ArmorBlocked, not Miss — the shot did connect",
            blocked.Result == DamageResult.ArmorBlocked && Mathf.IsZeroApprox(blocked.FinalDamage));
        Check("...and still chips durability by half the damage",
            Mathf.IsEqualApprox(blocked.NewArmorDurability, 80f));

        var pierce = bus.Resolve(new DamageRequest(40f, 20f, "player_rifle", "rifle"), armoured);
        Check("over-penetrating armor lands full damage and chips full durability",
            pierce.Result == DamageResult.Hit && Mathf.IsEqualApprox(pierce.FinalDamage, 40f)
            && Mathf.IsEqualApprox(pierce.NewArmorDurability, 60f));

        var headshot = new TargetArmor(false, 0f, -1f, DamageMultiplier: 2.5f);
        Check("a part multiplier scales the final damage",
            Mathf.IsEqualApprox(
                bus.Resolve(new DamageRequest(20f, 0f, "player_rifle", "rifle"), headshot).FinalDamage, 50f));

        var brittle = new TargetArmor(false, 10f, ArmorDurability: 20f);
        var breaking = bus.Resolve(new DamageRequest(40f, 20f, "player_rifle", "rifle"), brittle);
        Check("the hit that breaks armor reports it, so the caller can stagger and play an effect",
            breaking.ArmorBroke && Mathf.IsZeroApprox(breaking.NewArmorDurability));
        Check("...and hands back a zeroed armor value to write over the old one",
            Mathf.IsZeroApprox(breaking.NewArmorValue));

        var instakill = bus.Resolve(new DamageRequest(9999f, 0f, "player_weapon", "instakill"),
            new TargetArmor(false, 100f, 500f), ignoreArmorEntirely: true);
        Check("an instant kill ignores reduction entirely and reaches the target",
            instakill.Result == DamageResult.Hit && Mathf.IsEqualApprox(instakill.FinalDamage, 9999f));
        Check("...while still shattering the armor on the way through", instakill.ArmorBroke);

        var unarmouredChip = bus.Resolve(new DamageRequest(40f, 0f, "player_rifle", "rifle"),
            new TargetArmor(false, 0f, 100f));
        Check("a target with no armor value has its durability left alone",
            Mathf.IsEqualApprox(unarmouredChip.NewArmorDurability, 100f));

        // ------------------------------------------------------------- TargetCooldowns
        var cooldowns = new TargetCooldowns<string>(cooldownSeconds: 0.2, pruneIntervalSeconds: 5.0);
        Check("the first attempt on a target fires", cooldowns.TryFire("enemy_a", 0.0));
        Check("a second attempt inside the cooldown is suppressed", !cooldowns.TryFire("enemy_a", 0.1));
        Check("a different target is not suppressed — a shotgun spray still sounds on each enemy",
            cooldowns.TryFire("enemy_b", 0.1));
        Check("the cooldown expires on its original schedule, not pushed back by suppressed tries",
            cooldowns.TryFire("enemy_a", 0.2));
        Check("targets are tracked individually", cooldowns.TrackedTargets == 2);

        cooldowns.Forget("enemy_b");
        Check("Forget drops one target", cooldowns.TrackedTargets == 1);

        var alive = new System.Collections.Generic.HashSet<string> { "enemy_a" };
        var pruning = new TargetCooldowns<string>(0.2, pruneIntervalSeconds: 1.0);
        pruning.TryFire("enemy_a", 0.0, alive.Contains);
        pruning.TryFire("dead_one", 0.0, alive.Contains);
        Check("both targets are tracked before a prune", pruning.TrackedTargets == 2);
        pruning.TryFire("enemy_a", 2.0, alive.Contains);   // past the prune interval
        Check("dead targets are evicted on the prune interval, so the table cannot grow forever",
            pruning.TrackedTargets == 1);

        pruning.Reset();
        Check("Reset clears the table", pruning.TrackedTargets == 0);

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
