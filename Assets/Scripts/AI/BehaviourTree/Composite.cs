// Çocukları olan düğümlerin (Selector, Sequence) ortak parçası: çocuk listesi ve son çalışan çocuk.
public abstract class Composite : Node
{
    protected readonly Node[] children;
    protected Node active;                      // son tick'te sonucu belirleyen çocuk

    protected Composite(string name, Node[] children) : base(name) => this.children = children;

    public override string ActivePath => active == null ? Name : $"{Name} > {active.ActivePath}";
}
