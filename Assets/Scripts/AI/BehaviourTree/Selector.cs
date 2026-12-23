// Selector (VEYA): çocuklarını sırayla dener, Failure dönmeyen ilk çocuğun sonucunu döndürür.
// Sıra önceliktir: öndeki dal çalışabiliyorsa arkadakiler hiç denenmez.
public class Selector : Composite
{
    public Selector(string name, params Node[] children) : base(name, children) { }

    public override NodeState Tick()
    {
        active = null;
        foreach (Node child in children)
        {
            NodeState result = child.Tick();
            if (result == NodeState.Failure) continue;
            active = child;
            return result;
        }
        return NodeState.Failure;
    }
}
