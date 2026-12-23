using UnityEngine;

// Oda 4 (Sürü): ikinci çoban. Sürü drondan da kaçar (Flock.helper). Oyuncu sürünün ortasını iterken dron en geride
// kalan ajanı şarj alanına sürer. Oyuncu sürüden uzaksa itmez, yalnızca eşlik eder.
// Sürü alana girince açılmamış şalteri gösterir; şalteri oyuncu açar (dron odayı tek başına bitiremez).
// Müdahale: sürüden kopan ajanın arkasına geçip onu gruba geri sürer.
public class FlockRole : DroneRole
{
    public Flock flock;
    public HerdZone zone;                       // şarj alanı
    public SwitchDoor puzzleDoor;               // şalterler ve çıkış

    [Header("Çobanlık")]
    public float joinDistance = 8f;             // oyuncu sürüyü güderken (bu kadar yakınken) yardım eder (m)
    public float pushDistance = 2f;             // en geride kalan ajanın bu kadar arkasında durur (m)
    public float herdSpeed = 5f;
    public float herdHeight = 1.8f;
    public float centerSmoothing = 2f;          // sürü merkezinin yumuşatma hızı

    [Header("Kopan ajan")]
    public float strayDistance = 6f;            // merkezden bundan uzaktaki ajan kopmuş sayılır (m)
    public float strayPush = 2.5f;              // kopan ajanın bu kadar arkasına geçer (m)

    Vector3 center;                             // dışarıda kalan sürünün yumuşatılmış merkezi

    public override void ResetRole() => center = AverageCenter();

    void FixedUpdate()
    {
        if (drone.Role == this) center = Vector3.Lerp(center, AverageCenter(), centerSmoothing * Time.fixedDeltaTime);
    }

    // Şarj alanına henüz girmemiş ajanların ortası: dron işi bitenlerin değil, dışarıda kalanların arkasına geçer
    Vector3 AverageCenter()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;
        foreach (FlockAgent agent in flock.Agents)
        {
            if (zone.Contains(agent.transform.position)) continue;
            sum += SteeringBehaviors.Flat(agent.transform.position);
            count++;
        }
        return count > 0 ? sum / count : SteeringBehaviors.Flat(zone.transform.position);
    }

    public override bool TimerPaused => puzzleDoor.IsOpen;      // oda bitti

    // Alandaki sürü yüzdesi + açılan şalterler (her şalter 100 puan)
    public override float Progress
    {
        get
        {
            float progress = zone.IsComplete ? 100f : zone.Ratio * 100f;
            foreach (PowerSwitch s in puzzleDoor.switches) if (s.IsOn) progress += 100f;
            return progress;
        }
    }

    public override NodeState Work()
    {
        if (puzzleDoor.IsOpen) return NodeState.Failure;
        PowerSwitch next = zone.IsComplete ? NearestOffSwitch() : null;
        if (next != null)
        {
            drone.Motor.MoveTo(next.transform.position, herdSpeed, drone.flyHeight);
            drone.View.PointAt(next.transform.position, "Bu şalteri aç (E)");
            return NodeState.Running;
        }
        if (zone.IsComplete || FlatDistance(player.position, center) > joinDistance) return NodeState.Failure;
        drone.Motor.MoveTo(ShepherdPoint(), herdSpeed, herdHeight);
        return NodeState.Running;
    }

    // Dışarıda kalan ajanların alana en uzağının arkası: o alana doğru kaçar, sürü birleşme kuvvetiyle onu izler
    Vector3 ShepherdPoint()
    {
        Vector3 zoneCenter = SteeringBehaviors.Flat(zone.transform.position);
        Vector3 last = zoneCenter;
        foreach (FlockAgent agent in flock.Agents)
        {
            Vector3 p = SteeringBehaviors.Flat(agent.transform.position);
            if (!zone.Contains(p) && FlatDistance(p, zoneCenter) > FlatDistance(last, zoneCenter)) last = p;
        }
        return last + (last - zoneCenter).normalized * pushDistance;
    }

    public override NodeState Intervene()
    {
        if (zone.IsComplete) return NodeState.Failure;
        FlockAgent stray = FarthestAgent();
        if (stray == null) return NodeState.Failure;
        Vector3 pos = SteeringBehaviors.Flat(stray.transform.position);
        drone.Motor.MoveTo(pos + (pos - center).normalized * strayPush, herdSpeed, herdHeight);
        drone.View.PointAt(pos, "Bu sürüden koptu, geri sürüyorum");
        return NodeState.Running;
    }

    // Merkeze en uzak ajan; strayDistance içindeyse kopan yok demektir (null)
    FlockAgent FarthestAgent()
    {
        FlockAgent farthest = null;
        float best = strayDistance;
        foreach (FlockAgent agent in flock.Agents)
        {
            float d = FlatDistance(agent.transform.position, center);
            if (d > best && !zone.Contains(agent.transform.position)) { best = d; farthest = agent; }
        }
        return farthest;
    }

    // Oyuncuya en yakın, açılmamış şalter (yoksa null)
    PowerSwitch NearestOffSwitch()
    {
        PowerSwitch nearest = null;
        float best = float.PositiveInfinity;
        foreach (PowerSwitch s in puzzleDoor.switches)
        {
            if (s.IsOn) continue;
            float d = FlatDistance(s.transform.position, player.position);
            if (d < best) { best = d; nearest = s; }
        }
        return nearest;
    }

    public override string WarnText => puzzleDoor.IsOpen ? "Çıkış açıldı!"
        : zone.IsComplete ? "Şalterleri aç (E)" : "Sürünün arkasına geç, yeşil alana it";
    public override string Status => $"Sürü alanda %{zone.Ratio * 100f:0}";
}
