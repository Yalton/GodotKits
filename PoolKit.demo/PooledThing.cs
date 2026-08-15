using Godot;
using PoolKit;

public partial class PooledThing : Node2D, IPoolable
{
    public int ResetCount { get; private set; }
    public void Reset() => ResetCount++;
}
