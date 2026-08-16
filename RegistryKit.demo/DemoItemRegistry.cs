using Godot;
using RegistryKit;

public partial class DemoItemRegistry : IdRegistry<DemoItem>
{
    protected override string IdOf(DemoItem item) => item.Id;
}
