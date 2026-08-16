using Godot;

[GlobalClass]
public partial class DemoItem : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
}
