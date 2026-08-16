using Godot;
using System.Linq;
using RegistryKit;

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

    public override void _Ready()
    {
        // --- the index, exercised directly ---
        var index = new RegistryIndex<DemoItem>("DemoHarness");
        var sword = new DemoItem { Id = "sword", DisplayName = "Sword" };
        var shield = new DemoItem { Id = "shield", DisplayName = "Shield" };

        index.Rebuild(new[] { sword, shield }, i => i.Id);
        Check("Rebuild indexes every item", index.Count == 2);
        Check("Contains finds a registered id", index.Contains("sword"));
        Check("Get returns the registered item", index.Get("sword") == sword);

        Check("Get returns null for an absent id rather than throwing",
            index.Get("no_such_id") == null);

        bool requireThrew = false;
        try { index.Require("no_such_id"); }
        catch { requireThrew = true; }
        Check("Require throws for an absent id — the two-lookup discipline",
            requireThrew);

        Check("Require returns the item for a present id",
            index.Require("shield") == shield);

        var collision = new DemoItem { Id = "sword", DisplayName = "Impostor" };
        Check("TryRegister refuses a colliding id",
            !index.TryRegister(collision, i => i.Id));
        Check("the original survives a refused collision",
            index.Get("sword") == sword);

        // --- TryRegisterExternal's real namespacing behaviour ---
        // Per RegistryIndex.cs, the CALLER is responsible for supplying an
        // already-namespaced "<modId>:<name>" id — TryRegisterExternal does
        // NOT prepend the prefix itself, it only validates it's present and
        // otherwise behaves like a stricter TryRegister. Verified by reading
        // RegistryIndex.cs:56-67 before writing these assertions (the brief's
        // draft called TryRegisterExternal with a bare "axe" id, which this
        // implementation actually rejects).
        var unnamespaced = new DemoItem { Id = "axe", DisplayName = "Axe" };
        bool rejectedBareId = !index.TryRegisterExternal(unnamespaced, i => i.Id, "coolmod", out string prefixError);
        Check("TryRegisterExternal rejects an id missing the 'modId:' prefix",
            rejectedBareId && prefixError.Contains("must be namespaced"));
        Check("a rejected external registration never touches the base ids",
            !index.Contains("axe"));

        var namespacedAxe = new DemoItem { Id = "coolmod:axe", DisplayName = "Axe" };
        Check("TryRegisterExternal accepts a properly namespaced id",
            index.TryRegisterExternal(namespacedAxe, i => i.Id, "coolmod", out _));
        Check("the namespaced external id is retrievable under its full id",
            index.Contains("coolmod:axe"));
        Check("an external id does not collide with the base id",
            index.Contains("sword"));

        var duplicateAxe = new DemoItem { Id = "coolmod:axe", DisplayName = "Impostor Axe" };
        bool rejectedDuplicate = !index.TryRegisterExternal(duplicateAxe, i => i.Id, "coolmod", out string dupError);
        Check("TryRegisterExternal rejects a real collision with a loud reason, never last-writer-wins",
            rejectedDuplicate && dupError.Contains("already registered"));

        // --- the pattern, exercised through the autoload ---
        var registry = GetNodeOrNull<DemoItemRegistry>("/root/DemoItemRegistry");
        Check("the example registry autoload resolves", registry != null);
        if (registry != null)
        {
            Check("the registry indexed its exported array",
                registry.Count > 0);
            Check("the registry resolves an authored id",
                registry.Get("demo_alpha") != null);
            Check("the registry indexed BOTH authored .tres entries",
                registry.Count == 2 && registry.Get("demo_beta") != null);
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
