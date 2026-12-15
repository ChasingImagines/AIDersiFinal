using UnityEngine;
using UnityEngine.AI;

// Bekçi: algı (Hearing), hareket (NavMeshAgent) ve karar (StateMachine) burada bağlanır.
// Kararı durumlar verir (GuardStates.cs); bu sınıf yalnızca veri ve yardımcı metot tutar (Hafta 7).
[RequireComponent(typeof(NavMeshAgent), typeof(Hearing))]
public class Guard : MonoBehaviour
{
    public int roomIndex = 1;                   // bu bekçinin odası (yakalanınca bu oda sıfırlanır)
    public PatrolRoute route;
    public StateLabel label;

    [Header("Hız (m/sn)")]
    public float patrolSpeed = 2f;
    public float investigateSpeed = 3.5f;
    [Header("Süre (sn) ve mesafe (m)")]
    public float waypointWait = 1f;             // devriye noktasında bekleme
    public float lookAroundTime = 3f;           // duyduğu yerde bakınma
    public float arriveDistance = 0.8f;

    [HideInInspector] public Vector3 suspectPosition;   // en son duyulan sesin yeri

    public readonly GuardPatrol patrol = new GuardPatrol();
    public readonly GuardSuspicious suspicious = new GuardSuspicious();
    public StateMachine<Guard> FSM { get; private set; }
    public NavMeshAgent Agent { get; private set; }
    public Hearing Hearing { get; private set; }
    Vector3 startPosition;

    void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        Hearing = GetComponent<Hearing>();
        FSM = new StateMachine<Guard>(this);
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

    // NavMeshAgent hedefe vardı mı?
    public bool Arrived() => !Agent.pathPending && Agent.remainingDistance <= arriveDistance;

    // Kafanın üstündeki yazıyı değiştirir (hata ayıklama için)
    public void Say(string text, Color color) => label.Show(text, color);

    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        Agent.Warp(startPosition);                  // oyuncu yakalandı: oda başlangıç durumuna döner
        route.Reset();
        FSM.ChangeState(patrol);
    }
}
