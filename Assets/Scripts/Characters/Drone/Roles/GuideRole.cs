using UnityEngine;
using UnityEngine.AI;

// Oda 1 (Yol): çıkışa giden en ucuz yolu NavMesh ile bulur ve önden gider; oyuncu geride kalırsa bekler.
// Sızıntı zemini pahalı olduğundan (MudZone.areaCost) kısa ama tehlikeli yol yerine uzun ve kuru yolu seçer.
// Müdahale: oyuncu sızıntıya yaklaşır ya da uzun süre ilerlemezse yanına döner, yolu onun yerinden yeniden başlatır.
public class GuideRole : DroneRole
{
    public Transform goal;                      // varılacak yer (Oda 2'nin girişi)
    public Collider leak;                       // sızıntı zemini: bu odanın tehdidi
    public Door exitDoor;
    public float leakDistanceScale = 3f;        // sızıntı kovalamaz: 3 m'si bekçinin 9 m'si kadar tehlikeli sayılır

    [Header("Rehberlik")]
    public float guideSpeed = 6f;               // yürüyüşten (5) biraz hızlı: öne geçip bekler (m/sn)
    public float waitDistance = 6f;             // oyuncu bundan uzaksa bekler (m)
    public float resumeDistance = 4f;           // beklerken oyuncu bu kadar yaklaşınca devam eder (m)
    public float doorHintDistance = 4f;         // oyuncu kapalı kapıya bu kadar yakınsa "E" ipucu (m)

    [Header("Müdahale")]
    public float leadDistance = 2.5f;           // oyuncunun yolunda bu kadar önünde uçar (m)
    public float restartRadius = 1.5f;          // o noktaya bu kadar yaklaşınca yol yeniden başlamış sayılır (m)

    PlayerPath playerPath;                      // oyuncudan çıkışa yol
    float pathTimer;
    bool waiting;

    protected override void Awake()
    {
        base.Awake();
        playerPath = new PlayerPath();
    }

    public override void ResetRole()
    {
        waiting = false;
        UpdatePlayerPath();
    }

    void FixedUpdate()
    {
        if (drone.Role != this) return;
        pathTimer += Time.fixedDeltaTime;
        if (pathTimer >= drone.Motor.repathInterval) UpdatePlayerPath();
    }

    void UpdatePlayerPath()
    {
        pathTimer = 0f;
        playerPath.Recalculate(player.position, goal.position, drone.Motor.sampleRadius);
    }

    public override float ThreatDistance =>
        FlatDistance(leak.ClosestPoint(player.position), player.position) * leakDistanceScale;

    public override float Progress => -playerPath.Length;

    public override NodeState Work()
    {
        float distance = FlatDistance(player.position, transform.position);
        waiting = distance > (waiting ? resumeDistance : waitDistance);
        if (waiting) drone.Motor.Hold();
        else drone.Motor.MoveTo(goal.position, guideSpeed, drone.flyHeight, true);

        if (PlayerAtClosedDoor) drone.View.Inform("Buradan çıkacağız, kapıyı aç");
        return NodeState.Running;
    }

    bool PlayerAtClosedDoor =>
        !exitDoor.IsOpen && FlatDistance(player.position, exitDoor.blocker.bounds.center) < doorHintDistance;

    public override NodeState Intervene()
    {
        Vector3 ahead = playerPath.PointAhead(leadDistance);
        drone.Motor.MoveTo(ahead, drone.followSpeed, drone.flyHeight);
        drone.View.PointAt(ahead, "Bu taraftan gel!");
        if (FlatDistance(ahead, transform.position) < restartRadius) drone.Need.Timer.Reset();
        return NodeState.Running;
    }

    public override string WarnText => ThreatDistance < drone.Need.NearLimit
        ? "Dikkat: sızıntı can götürür!" : "Beni izle, yol bu tarafta";

    public override string Status => waiting ? "Bekliyor"
        : drone.Motor.Path.status == NavMeshPathStatus.PathPartial ? "Rehber (yol kapalı)" : "Rehber";
}
