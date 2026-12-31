using System.Collections.Generic;

// GOAP planlayıcısı: başlangıç durumundan, önkoşulu sağlanan eylemleri deneyerek bir ağaç kurar.
// Hedefi sağlayan dallardan toplam maliyeti en düşük olanı plan olarak döner.
// Bir eylem bir planda en fazla bir kez kullanılır; maliyeti en iyi plandan pahalı dallar budanır.
public static class GoapPlanner
{
    class Node
    {
        public Node parent;
        public WorldState state;
        public GoapAction action;               // bu düğüme gelirken yapılan eylem (kökte null)
        public float cost;                      // kökten buraya toplam maliyet
    }

    // Plan bulunamazsa null döner
    public static List<GoapAction> Plan(WorldState start, WorldState goal, IList<GoapAction> actions)
    {
        Node best = null;
        Build(new Node { state = new WorldState(start) }, goal, new List<GoapAction>(actions), ref best);
        if (best == null) return null;

        var plan = new List<GoapAction>();
        for (Node n = best; n.action != null; n = n.parent) plan.Insert(0, n.action);
        return plan;
    }

    static void Build(Node parent, WorldState goal, List<GoapAction> usable, ref Node best)
    {
        foreach (GoapAction action in usable)
        {
            if (!action.enabled || !parent.state.Satisfies(action.Preconditions)) continue;

            var state = new WorldState(parent.state);
            state.Apply(action.Effects);
            var node = new Node { parent = parent, state = state, action = action, cost = parent.cost + action.TotalCost };
            if (best != null && node.cost >= best.cost) continue;      // daha ucuz plan zaten var

            if (state.Satisfies(goal)) best = node;
            else
            {
                var rest = new List<GoapAction>(usable);
                rest.Remove(action);
                Build(node, goal, rest, ref best);
            }
        }
    }
}
