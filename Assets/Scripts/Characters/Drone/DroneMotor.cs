using UnityEngine;
using UnityEngine.AI;

// Dronun hareket katmanı. Kararı roller verir: "şu noktaya, şu hızla, şu yükseklikte git".
// Önü açıksa düz uçar: Arrive + engelden kaçınma.
// Önü kapalıysa (ya da rol yolu izlemek istiyorsa) NavMesh.CalculatePath ile yol bulur ve köşeleri izler:
// ara köşelere Seek, son noktaya Arrive. Kapı/bariyer NavMesh'i değiştirince yol repathInterval içinde yenilenir.
[RequireComponent(typeof(Vehicle))]
public class DroneMotor : MonoBehaviour
{
    [Header("Yol takibi")]
    public float repathInterval = 0.25f;        // yol bu aralıkla yeniden hesaplanır (sn)
    public float cornerRadius = 0.8f;           // köşeye bu kadar yaklaşınca sıradakine geçer (m)
    public float sampleRadius = 4f;             // noktaların NavMesh'e oturtulma yarıçapı (m)

    [Header("Steering")]
    public float slowingRadius = 3f;            // Arrive: hedefe bu kadar kala yavaşlar
    public float arriveWeight = 4f;             // istenen hız − hız farkını ne kadar sıkı kapatacağı
    public float avoidanceWeight = 8f;
    public float feelerLength = 2f;
    public float feelerAngle = 35f;
    public LayerMask obstacleMask = ~0;
    public float climbSpeed = 2f;               // yükseklik değişim hızı (m/sn)

    public Vector3 Goal { get; private set; }
    public bool FollowingPath { get; private set; }
    public NavMeshPath Path { get; private set; }

    Vehicle vehicle;
    float repathTimer;
    int corner;
    Vector3 pathGoal;

    void Awake()
    {
        vehicle = GetComponent<Vehicle>();
        Path = new NavMeshPath();
        Goal = transform.position;
    }

    // Her fizik adımında çağrılır. alwaysPath: önü açık olsa da NavMesh yolunu izle (pahalı zeminden kaçınsın diye)
    public void MoveTo(Vector3 goal, float speed, float height, bool alwaysPath = false)
    {
        Goal = goal;
        vehicle.maxSpeed = speed;
        FollowingPath = (alwaysPath || Blocked(goal)) && UpdatePath(goal);
        vehicle.Force = FollowingPath ? FollowPath() : FlyStraight(goal);

        // Vehicle yalnızca yatayda hareket ettirir; yükseklik burada yumuşakça değişir
        Vector3 pos = transform.position;
        pos.y = Mathf.MoveTowards(pos.y, height, climbSpeed * Time.fixedDeltaTime);
        transform.position = pos;
    }

    // Olduğu yerde yavaşlayıp dur
    public void Hold()
    {
        FollowingPath = false;
        vehicle.Force = -vehicle.Velocity * arriveWeight;
    }

    public void TeleportTo(Vector3 position, Vector3 forward)
    {
        vehicle.TeleportTo(position, Quaternion.LookRotation(forward));
        Goal = position;
        repathTimer = 0f;
        Path.ClearCorners();
    }

    Vector3 FlyStraight(Vector3 goal) =>
        SteeringBehaviors.Arrive(vehicle, goal, slowingRadius) * arriveWeight
        + SteeringBehaviors.ObstacleAvoidance(vehicle, feelerLength, feelerAngle, obstacleMask) * avoidanceWeight;

    // Yol zaten engelsizdir; kaçınma kuvveti eklenmez, yoksa dar köşede dronu yoldan iter
    Vector3 FollowPath()
    {
        Vector3[] corners = Path.corners;
        int last = corners.Length - 1;
        while (corner < last && SteeringBehaviors.Flat(corners[corner] - transform.position).magnitude < cornerRadius) corner++;
        return arriveWeight * (corner < last ? SteeringBehaviors.Seek(vehicle, corners[corner])
                                             : SteeringBehaviors.Arrive(vehicle, corners[last], slowingRadius));
    }

    // Yolu aralıklarla (ya da hedef belirgin değiştiyse hemen) yeniler. Kullanılabilir bir yol varsa true döner.
    bool UpdatePath(Vector3 goal)
    {
        repathTimer -= Time.fixedDeltaTime;
        bool goalMoved = SteeringBehaviors.Flat(goal - pathGoal).magnitude > sampleRadius;
        if (repathTimer <= 0f || goalMoved)
        {
            repathTimer = repathInterval;
            pathGoal = goal;
            corner = 1;                         // 0. köşe dronun kendi yeri
            FindPath(transform.position, goal, sampleRadius, Path);
        }
        return Path.corners.Length > 1;
    }

    // Uçuş yüksekliğinde hedefe ışın: duvar ya da siper keserse önü kapalıdır
    bool Blocked(Vector3 goal)
    {
        goal.y = transform.position.y;
        return Physics.Linecast(transform.position, goal, out RaycastHit hit, obstacleMask, QueryTriggerInteraction.Ignore)
               && !(hit.collider is CharacterController);
    }

    // İki noktayı NavMesh'e oturtup aralarındaki en ucuz yolu bulur (A*, alan maliyetleri dahil)
    public static bool FindPath(Vector3 from, Vector3 to, float sampleRadius, NavMeshPath path)
    {
        path.ClearCorners();
        from.y = to.y = 0f;                     // bütün odaların zemini y = 0
        return NavMesh.SamplePosition(from, out NavMeshHit a, sampleRadius, NavMesh.AllAreas)
               && NavMesh.SamplePosition(to, out NavMeshHit b, sampleRadius, NavMesh.AllAreas)
               && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
    }
}
