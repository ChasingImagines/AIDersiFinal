using System.Collections.Generic;
using System.Linq;

// GOAP dünya durumu: "kartVar = true" gibi ad → doğru/yanlış bilgileri.
// Eylemlerin önkoşulları, etkileri ve hedef de aynı yapıyla yazılır.
public class WorldState
{
    readonly Dictionary<string, bool> facts = new Dictionary<string, bool>();

    public WorldState() { }

    public WorldState(WorldState other)
    {
        foreach (var fact in other.facts) facts[fact.Key] = fact.Value;
    }

    public void Set(string key, bool value) => facts[key] = value;

    // Hiç yazılmamış bilgi "yanlış" sayılır
    public bool Get(string key) => facts.TryGetValue(key, out bool value) && value;

    // Bu durum, conditions içindeki bilgilerin hepsini sağlıyor mu?
    public bool Satisfies(WorldState conditions)
    {
        foreach (var fact in conditions.facts)
            if (Get(fact.Key) != fact.Value) return false;
        return true;
    }

    // Etkileri bu durumun üzerine yazar
    public void Apply(WorldState effects)
    {
        foreach (var fact in effects.facts) facts[fact.Key] = fact.Value;
    }

    public override string ToString() => string.Join(", ", facts.Select(f => $"{f.Key}={f.Value}"));
}
