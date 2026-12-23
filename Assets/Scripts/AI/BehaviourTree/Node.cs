// Davranış ağacı düğümü (Hafta 9). Ağaç her fizik adımında kökten başlayarak bir kez dolaşılır (tick).
// Success: iş bitti / cevap evet.  Failure: yapılamadı / cevap hayır.  Running: iş sürüyor.
public enum NodeState { Success, Failure, Running }

public abstract class Node
{
    public readonly string Name;

    protected Node(string name) => Name = name;

    public abstract NodeState Tick();

    // Son tick'te kökten bu düğüme inen yol, ör. "Kök > Uyarı > Balon" (F1 görünümü için)
    public virtual string ActivePath => Name;
}
