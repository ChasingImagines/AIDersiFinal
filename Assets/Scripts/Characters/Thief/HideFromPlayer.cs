using UnityEngine;

// Saklan: önkoşul yok → gizli. Hırsızın "gözden kaybol" hedefinin eylemidir (Thief.hideGoal).
// Yeri sabit değildir: Choose, siperlerin oyuncuya göre arkasındaki en yakın noktayı bulup target'ı oraya taşır.
// Uygun siper yoksa oyuncudan uzağa kaçış noktası seçer.
[RequireComponent(typeof(ThiefMover))]
public class HideFromPlayer : GoapAction
{
    public Transform player;
    public Collider[] covers;                   // odadaki siperler
    public float behindDistance = 0.9f;         // siperin kenarından bu kadar arkada (m)
    public float fleeDistance = 7f;             // siper yoksa bu kadar uzağa kaçar (m)
    public float minFleeDistance = 2f;          // bundan yakın kaçış noktası işe yaramaz (m)
    public float eyeHeight = 1f;

    static readonly float[] FleeAngles = { 0f, 45f, -45f, 90f, -90f };     // oyuncunun tersine göre (derece)

    ThiefMover mover;

    protected override void Awake()
    {
        base.Awake();
        mover = GetComponent<ThiefMover>();
        target = new GameObject("SaklanmaNoktasi").transform;
        target.SetParent(transform.parent);
    }

    protected override void Define() => Effects.Set("gizli", true);

    public override void Perform(GameObject agent) { }

    // Saklanma noktasını seçer; gidecek yer yoksa false
    public bool Choose() => ChooseCover() || ChooseFlee();

    // Oyuncu seçilen noktayı görüyor mu? Görüyorsa saklanmak işe yaramaz, yeni nokta gerekir.
    public bool Exposed => Sees(target.position);

    bool ChooseCover()
    {
        float best = float.MaxValue;
        foreach (Collider cover in covers)
        {
            Vector3 spot = SteeringBehaviors.HidingSpot(cover, player.position, behindDistance);
            float mine = Distance(spot, transform.position);
            if (mine >= best || Distance(spot, player.position) < mine) continue;       // oyuncu oraya benden önce varır
            if (!mover.TryReach(spot, out Vector3 reachable) || Sees(reachable)) continue;
            best = mine;
            target.position = reachable;
        }
        return best < float.MaxValue;
    }

    // Oyuncunun tersi ve yanları: ulaşılabilir noktalardan oyuncuya en uzak olanı
    bool ChooseFlee()
    {
        Vector3 away = SteeringBehaviors.Flat(transform.position - player.position).normalized;
        float best = 0f;
        foreach (float angle in FleeAngles)
        {
            Vector3 point = transform.position + Quaternion.Euler(0f, angle, 0f) * away * fleeDistance;
            if (!mover.TryReach(point, out Vector3 reachable)) continue;
            float fromPlayer = Distance(reachable, player.position);
            if (fromPlayer <= best || Distance(reachable, transform.position) < minFleeDistance) continue;
            best = fromPlayer;
            target.position = reachable;
        }
        return best > 0f;
    }

    // Oyuncunun gözünden noktaya ışın bir sipere ya da duvara çarpmıyorsa nokta görünür (karakterler engel sayılmaz)
    bool Sees(Vector3 point)
    {
        Vector3 eye = SteeringBehaviors.Flat(player.position) + Vector3.up * eyeHeight;
        Vector3 ray = SteeringBehaviors.Flat(point) + Vector3.up * eyeHeight - eye;
        foreach (RaycastHit hit in Physics.RaycastAll(eye, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(player) && !hit.transform.IsChildOf(transform)) return false;
        return true;
    }

    static float Distance(Vector3 a, Vector3 b) => SteeringBehaviors.Flat(a - b).magnitude;
}
