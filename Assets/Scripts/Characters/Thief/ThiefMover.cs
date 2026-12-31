using UnityEngine;
using UnityEngine.AI;

// Hırsızın hareket katmanı (NavMeshAgent). Kararı Thief verir: "şu noktaya git", "dur", "şu hızla".
// Hedefler oda sınırının içine kırpılır ve NavMesh'e oturtulur. Menfezde (NavMeshLink) sürünür: görsel alçalır.
[RequireComponent(typeof(NavMeshAgent))]
public class ThiefMover : MonoBehaviour
{
    public Collider roomBounds;                 // Oda 5 alanı (RoomTrigger)
    public float sampleRadius = 2f;             // nokta NavMesh dışındaysa bu yarıçapta en yakını aranır (m)
    public float minPlayerDistance = 1.1f;      // oyuncuyla iç içe geçmesin (m)
    public float stuckTime = 1.5f;              // yol yarımken bu kadar durursa takılmış sayılır (sn)

    [Header("Görsel")]
    public Transform visual;
    public float crawlScale = 0.35f;            // menfezde sürünürken boy oranı
    public float stunTilt = 70f;                // sersemleyince yana yatma açısı (derece)
    public float stunHeight = 0.55f;            // yatarken gövde ortasının yükseklik oranı (havada kalmasın)

    public bool InVent => agent.isOnOffMeshLink;
    public bool Stuck => stuckTimer >= stuckTime;

    NavMeshAgent agent;
    NavMeshPath path;
    float normalSpeed, stuckTimer;
    bool lying;
    Vector3 startPosition, visualPosition, visualScale;
    Quaternion startRotation;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        path = new NavMeshPath();
        normalSpeed = agent.speed;
        startPosition = transform.position;
        startRotation = transform.rotation;
        visualPosition = visual.localPosition;
        visualScale = visual.localScale;
    }

    public void ReturnToStart()
    {
        agent.Warp(startPosition);
        transform.rotation = startRotation;
        Stop();
        Tilt(false);
    }

    public void SetSpeed(float multiplier) => agent.speed = normalSpeed * multiplier;

    public void Stop()
    {
        agent.ResetPath();
        stuckTimer = 0f;
    }

    // Yol hesaplanırken yeniden hedef verilmez; yoksa hesap her karede baştan başlar ve ajan yerinde sayar
    public void MoveTo(Vector3 point)
    {
        bool stalled = !agent.pathPending && agent.velocity.sqrMagnitude < 0.01f
                       && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete);
        stuckTimer = stalled ? stuckTimer + Time.deltaTime : 0f;
        if (agent.pathPending || !Snap(point, out Vector3 goal)) return;
        if (!agent.hasPath || (agent.destination - goal).sqrMagnitude > 0.01f) agent.SetDestination(goal);
    }

    // Noktaya tam bir yol var mı? Varsa NavMesh üzerindeki karşılığını verir.
    public bool TryReach(Vector3 point, out Vector3 reachable) =>
        Snap(point, out reachable) && agent.CalculatePath(reachable, path) && path.status == NavMeshPathStatus.PathComplete;

    bool Snap(Vector3 point, out Vector3 snapped)
    {
        Bounds b = roomBounds.bounds;
        point = new Vector3(Mathf.Clamp(point.x, b.min.x, b.max.x), 0f, Mathf.Clamp(point.z, b.min.z, b.max.z));
        bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas);
        snapped = hit.position;
        return found;
    }

    // Yalnızca konumu düzeltir, plan değişmez
    public void KeepDistance(Vector3 other)
    {
        Vector3 away = SteeringBehaviors.Flat(transform.position - other);
        if (InVent || away.magnitude >= minPlayerDistance) return;
        agent.Move(away.normalized * (minPlayerDistance - away.magnitude));
    }

    public void Tilt(bool stunned)
    {
        lying = stunned;
        visual.localRotation = Quaternion.Euler(0f, 0f, stunned ? stunTilt : 0f);
    }

    void LateUpdate()
    {
        float s = InVent ? crawlScale : 1f;
        visual.localScale = new Vector3(visualScale.x, visualScale.y * s, visualScale.z);
        visual.localPosition = new Vector3(visualPosition.x, visualPosition.y * (lying ? stunHeight : s), visualPosition.z);
    }
}
