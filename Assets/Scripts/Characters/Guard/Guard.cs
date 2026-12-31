using UnityEngine;
using UnityEngine.AI;

// Bekçi: algı (Hearing, Vision), hareket (NavMeshAgent) ve karar (StateMachine) burada bağlanır.
// Kararı durumlar verir (GuardStates.cs); bu sınıf yalnızca veri ve yardımcı metot tutar (Hafta 7).
[RequireComponent(typeof(NavMeshAgent), typeof(Hearing), typeof(Vision))]
public class Guard : MonoBehaviour
{
    public int roomIndex = 1;                   // bu bekçinin odası (yakalanınca bu oda sıfırlanır)
    public PatrolRoute route;
    public StateLabel label;

    [Header("Hız (m/sn)")]
    public float patrolSpeed = 2f;
    public float investigateSpeed = 3.5f;
    public float chaseSpeed = 4f;
    [Header("Süre (sn) ve mesafe (m)")]
    public float waypointWait = 1f;             // devriye noktasında bekleme
    public float lookAroundTime = 3f;           // varınca etrafına bakınma
    public float lookTurnSpeed = 90f;           // derece/sn: bakınırken dönüş
    public float loseTime = 1f;                 // bu kadar süre görmezse kovalamayı bırakır
    public float arriveDistance = 0.8f;
    public float catchDistance = 1.2f;          // bu kadar yaklaşırsa oyuncu yakalanır

    public GuardWeapon weapon = new GuardWeapon();

    [HideInInspector] public Vector3 suspectPosition;   // en son duyulan sesin yeri

    public readonly GuardPatrol patrol = new GuardPatrol();
    public readonly GuardSuspicious suspicious = new GuardSuspicious();
    public readonly GuardChase chase = new GuardChase();
    public readonly GuardSearch search = new GuardSearch();
    public StateMachine<Guard> FSM { get; private set; }
    public NavMeshAgent Agent { get; private set; }
    public Hearing Hearing { get; private set; }
    public Vision Vision { get; private set; }
    CharacterController targetBody;             // hedefin hızını buradan okuruz (Pursuit için)
    Vector3 startPosition;

    void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        Hearing = GetComponent<Hearing>();
        Vision = GetComponent<Vision>();
        targetBody = Vision.target.GetComponent<CharacterController>();
        FSM = new StateMachine<Guard>(this);
        FSM.Global = new GuardGlobal();
        startPosition = transform.position;
    }

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        FSM.ChangeState(patrol);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update() => FSM.Update();

    // Bir ses duyuldu: şüphelenme durumuna geç
    public void Suspect(Vector3 where)
    {
        suspectPosition = where;
        FSM.ChangeState(suspicious);
    }

    // Oyuncu bu bekçinin odasında mı? (Değilse bekçi kovalamaz ve sesi dinlemez)
    public bool TargetInRoom() => CheckpointManager.Instance.CurrentRoom == roomIndex;

    // NavMeshAgent hedefe vardı mı?
    public bool Arrived() => !Agent.pathPending && Agent.remainingDistance <= arriveDistance;

    // Oyuncuya ateş et (aralığı ve nişanı GuardWeapon tutar)
    public void Shoot() => weapon.Tick(transform, Vision.target, targetBody.velocity);

    // Hedefe düz değil, birkaç saniye sonra olacağı yere gider (Hafta 9, Pursuit)
    public Vector3 PursuitPoint()
    {
        Transform target = Vision.target;
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        Vector3 targetVelocity = targetBody.velocity;
        float lookAhead = toTarget.magnitude / (Agent.speed + targetVelocity.magnitude);
        return target.position + targetVelocity * lookAhead;
    }

    // Oyuncu yakalama mesafesinde mi?
    public bool CaughtTarget()
    {
        Vector3 d = Vision.target.position - transform.position;
        d.y = 0f;
        return d.magnitude < catchDistance;
    }

    // Kafanın üstündeki yazıyı değiştirir (hata ayıklama için)
    public void Say(string text, Color color) => label.Show(text, color);

    // Durduğu yerde döner (bakınma)
    public void LookAround() => transform.Rotate(0f, lookTurnSpeed * Time.deltaTime, 0f);

    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        Agent.Warp(startPosition);                  // oyuncu yakalandı: oda başlangıç durumuna döner
        Vision.Forget();
        route.Reset();
        FSM.ChangeState(patrol);
    }
}
