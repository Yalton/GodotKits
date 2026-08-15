using Godot;
using System.Linq;
using DevConsoleKit;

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
        var c = DevConsoleManager.Instance;

        Check("autoload singleton resolves", c != null);
        if (c != null)
        {
            Check("spawns its CoreCommands child without a .tscn",
                c.GetNodeOrNull("CoreCommands") != null);

            Check("core command 'help' is registered", c.HasCommand("help"));
            Check("core command 'echo' is registered", c.HasCommand("echo"));
            Check("core command 'list' is registered", c.HasCommand("list"));
            Check("unknown command is not registered", !c.HasCommand("definitely_not_a_command"));
        }

        GD.Print($"SMOKE-SUMMARY: {_passed}/{_total}");

        if (OS.GetCmdlineUserArgs().Contains("--smoke"))
            GetTree().Quit(_passed == _total ? 0 : 1);
    }
}
