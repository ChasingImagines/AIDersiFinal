using UnityEngine;

// Oda 2 (Gizlilik): oyuncunun arkasında, bekçiye ters tarafta alçalıp sessizce kalır. Bekçiler dronu görmez
// (Vision yalnızca oyuncuyu arar, dronun tetikleyicisi görüş ışınını kesmez).
// Müdahale: bekçi yaklaşınca oyuncuya en yakın, bekçiden saklı noktayı halkayla işaret eder.
public class StealthRole : DroneRole
{
    public Guard[] guards;
    public Collider[] hidingSpots;              // saklanma engelleri (Cover1-4)
    public Reactor reactor;
    public Door exitDoor;

    [Header("Sessiz eşlik")]
    public float stealthDistance = 1.2f;        // oyuncunun bu kadar arkasında (m)
    public float stealthHeight = 1.6f;
    public float stealthSpeed = 5f;

    [Header("Saklanma noktası")]
    public float hideRange = 12f;               // bekçi bundan uzaksa saklanma önerilmez (m)
    public float hideBoundaryDistance = 1.2f;   // nokta engelin kenarından bu kadar arkada (m)
    public float switchMargin = 2f;             // yeni engel bu kadar daha yakın değilse seçimini değiştirmez (m)
    public float markHeight = 1.2f;
    public float hideSpeed = 6f;
    public float hiddenConfirmTime = 0.5f;      // oyuncu bu kadar süre görünmezse saklı sayılır; siper kenarında karar titremez (sn)

    Guard nearest;                              // oyuncuya en yakın bekçi
    float guardDistance;
    float hiddenTime;                           // oyuncu ne kadar süredir bir engelin arkasında (sn)
    bool hidden;
    Collider chosen;                            // işaret ettiği engel

    public override void ResetRole()
    {
        chosen = null;
        hiddenTime = 0f;
        Sense();
    }

    void FixedUpdate()
    {
        if (drone.Role == this) Sense();
    }

    void Sense()
    {
        guardDistance = float.PositiveInfinity;
        foreach (Guard g in guards)
        {
            float d = FlatDistance(g.transform.position, player.position);
            if (d < guardDistance) { guardDistance = d; nearest = g; }
        }
        hiddenTime = HiddenFrom(nearest) ? hiddenTime + Time.fixedDeltaTime : 0f;
        hidden = hiddenTime >= hiddenConfirmTime;
    }

    // Bekçinin gözünden oyuncuya ışın bir saklanma engeline çarpıyorsa oyuncu saklıdır
    bool HiddenFrom(Guard g)
    {
        Vector3 eye = g.transform.position + Vector3.up * g.Vision.eyeHeight;
        return Physics.Linecast(eye, player.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
               && System.Array.IndexOf(hidingSpots, hit.collider) >= 0;
    }

    public override float ThreatDistance => hidden ? float.PositiveInfinity : guardDistance;

    const float ReactorBonus = 1000f;           // odanın boyundan büyük: reaktör açılınca ilerleme hep öne geçer

    // Önce reaktöre, reaktör açılınca çıkış kapısına yaklaşmak ilerlemedir
    public override float Progress => reactor.IsActive
        ? ReactorBonus - FlatDistance(player.position, exitDoor.blocker.bounds.center)
        : -FlatDistance(player.position, reactor.transform.position);

    public override NodeState Work()
    {
        Vector3 awayFromGuard = SteeringBehaviors.Flat(player.position - nearest.transform.position).normalized;
        drone.Motor.MoveTo(player.position + awayFromGuard * stealthDistance, stealthSpeed, stealthHeight);
        return NodeState.Running;
    }

    public override NodeState Intervene()
    {
        if (ThreatDistance > hideRange || !ChooseHidingSpot(out Vector3 spot)) return NodeState.Failure;
        drone.Motor.MoveTo(spot, hideSpeed, markHeight);
        drone.View.PointAt(spot, "Buraya saklan!");
        return NodeState.Running;
    }

    // Engellerin bekçiye göre arkasındaki noktalardan oyuncuya en yakın olanı (steering'deki Hide gibi).
    // Bekçinin oyuncudan önce varacağı noktalar elenir.
    bool ChooseHidingSpot(out Vector3 spot)
    {
        spot = Vector3.zero;
        Collider best = null;
        float bestScore = float.PositiveInfinity;
        foreach (Collider c in hidingSpots)
        {
            Vector3 s = SteeringBehaviors.HidingSpot(c, nearest.transform.position, hideBoundaryDistance);
            float playerToSpot = FlatDistance(s, player.position);
            if (FlatDistance(s, nearest.transform.position) < playerToSpot) continue;
            float score = c == chosen ? playerToSpot - switchMargin : playerToSpot;
            if (score < bestScore) { bestScore = score; best = c; spot = s; }
        }
        chosen = best;
        return best != null;
    }

    public override string WarnText => ThreatDistance < hideRange ? "Dikkat: bekçi yakında!"
        : reactor.IsActive ? "Çıkış kapısı açıldı, oraya git" : "Kapının güç konsolunu bul ve aç";

    public override string Status => hidden ? "Sessiz (oyuncu saklı)" : $"Sessiz, bekçi {guardDistance:0} m";
}
