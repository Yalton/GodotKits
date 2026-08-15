using Godot;
using PoolKit;

public class TestPool : Pool<Node>
{
    public TestPool(Node owner, int budget) : base(owner, budget) { }
    protected override Node _Create() => new PooledThing { Name = "Pooled" };
}
