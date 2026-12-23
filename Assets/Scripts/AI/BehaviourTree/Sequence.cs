// Sequence (VE): çocuklarını sırayla çalıştırır, Success dönmeyen ilk çocukta durur ve onun sonucunu döndürür.
// Koşullar öne konur: koşul tutmazsa arkasındaki eylem çalışmaz.
public class Sequence : Composite
{
    public Sequence(string name, params Node[] children) : base(name, children) { }

    public override NodeState Tick()
    {
        foreach (Node child in children)
        {
            active = child;
            NodeState result = child.Tick();
            if (result != NodeState.Success) return result;
        }
        return NodeState.Success;
    }
}
