using UnityEngine;

// Destek dronu: oyuncunun yardımcısı. Ne zaman ve nasıl yardım edeceğine kendisi karar verir (şartname 3).
// Algı:    HelpNeed (bulanık mantık) oyuncunun yardım ihtiyacını hesaplar: Az / Orta / Çok.
// Karar:   davranış ağacı. Kök bir Selector'dür, dört dalı öncelik sırasıyla dener:
//          1. Müdahale (ihtiyaç Çok)   2. Uyarı (ihtiyaç Orta)   3. Görev rolü   4. İzle
//          Dalların odaya özgü içeriği DroneRole bileşenlerindedir (GuideRole, StealthRole, ...).
// Can:     DroneHealer. Her odada, hangi dal çalışırsa çalışsın, ihtiyaca göre can basar.
// Hareket: DroneMotor (Vehicle + steering + NavMesh yolu).
// Görsel:  DroneView (söylediği ipucu, işaret halkası, F1 yazısı).
// Çarpıştırıcısı yalnızca tetikleyicidir (E ile konuşmak için): oyuncuyu itmez, bekçilerin görüşünü kesmez.
[RequireComponent(typeof(DroneMotor), typeof(HelpNeed), typeof(DroneView))]
public class SupportDrone : MonoBehaviour, IInteractable
{
    public Transform player;

    [Header("İzle")]
    public float followDistance = 2f;           // oyuncudan bu kadar uzakta durur (m)
    public float followSpeed = 7f;              // oyuncu koşarken de yetişsin (m/sn)
    public float flyHeight = 2.4f;              // oyuncunun başının üstü (m)

    [Header("Can basma")]
    public DroneHealer healer = new DroneHealer();

    public DroneMotor Motor { get; private set; }
    public HelpNeed Need { get; private set; }
    public DroneView View { get; private set; }
    public DroneRole Role { get; private set; }         // oyuncunun odasındaki rol
    public Vector3 LineTarget => View.Pointed ?? Motor.Goal;    // F1 çizgisi: gösterilen nokta, yoksa gidilen nokta
    public string TreePath => root.ActivePath;

    DroneRole[] roles;
    PlayerHealth health;
    Node root;

    void Awake()
    {
        Motor = GetComponent<DroneMotor>();
        Need = GetComponent<HelpNeed>();
        View = GetComponent<DroneView>();
        roles = GetComponents<DroneRole>();
        health = player.GetComponent<PlayerHealth>();
        root = BuildTree();
    }

    // Ağaç her fizik adımında kökten başlar: öncelikli dal, alttakini kendiliğinden keser
    Node BuildTree()
    {
        Node role = new Sequence("Görev rolü",
            new ConditionNode("Rol var mı?", () => Role != null),
            new ActionNode("Göreve özgü iş", () => Role.Work()));
        Node follow = new ActionNode("İzle", Follow);

        return new Selector("Kök",
            new Sequence("Müdahale",
                new ConditionNode("İhtiyaç Çok mu?", () => Role != null && Need.Level == FuzzyLevel.Cok),
                new ActionNode("Göreve özgü yardım", () => Role.Intervene())),
            new Sequence("Uyarı",
                new ConditionNode("İhtiyaç en az Orta mı?", () => Role != null && Need.Level != FuzzyLevel.Az),
                new ActionNode("İpucu söyle", Warn),
                new Selector("Uyarırken hareket", role, follow)),   // uyarırken işini bırakmaz
            role,
            follow);
    }

    void Start()
    {
        CheckpointManager.Instance.RoomChanged += OnRoomChanged;
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        OnRoomRestarted(CheckpointManager.Instance.CurrentRoom);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance == null) return;
        CheckpointManager.Instance.RoomChanged -= OnRoomChanged;
        CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void OnRoomChanged(int room)
    {
        Role = System.Array.Find(roles, r => r.roomIndex == room);
        if (Role != null) Role.ResetRole();
        Need.ResetNeed();
        healer.Recharge();
    }

    // Oyuncu odanın başına ışınlandı: dron da yanına gelir
    void OnRoomRestarted(int room)
    {
        Vector3 pos = player.position + player.right * followDistance;
        pos.y = flyHeight;
        Motor.TeleportTo(pos, player.forward);
        OnRoomChanged(room);
    }

    void FixedUpdate()
    {
        View.Clear();
        if (Role != null) UpdateNeed();
        root.Tick();
        healer.Tick(health, Need, Time.fixedDeltaTime);
        if (healer.Active) View.Add("Can basıyorum");
        View.Show($"{TreePath}\nihtiyaç {Need.Value:0}, ilk yardım {healer.Charge:0}");
    }

    void UpdateNeed()
    {
        if (Role.TimerPaused) Need.Timer.Reset();
        else Need.Timer.Track(Role.Progress, Need.progressMargin, Time.fixedDeltaTime);
        Need.Evaluate(health.Normalized, Role.ThreatDistance, Time.fixedDeltaTime);
    }

    // ---- Ağacın yaprakları ----

    NodeState Warn()
    {
        View.Warn(Role.WarnText);
        return NodeState.Success;
    }

    // Oyuncunun çevresinde, dronun bulunduğu taraftaki nokta: önünü kesmeden yanında kalır, oyuncu durunca durur
    NodeState Follow()
    {
        Vector3 side = SteeringBehaviors.Flat(transform.position - player.position).normalized;
        if (side == Vector3.zero) side = -player.forward;
        Motor.MoveTo(player.position + side * followDistance, followSpeed, flyHeight);
        return NodeState.Running;
    }

    // ---- Etkileşim: oyuncu E ile dronla konuşur ----

    public bool CanInteract => Role != null && Role.CanCommand;
    public string Prompt => "Dronu öbür yeri korumaya gönder";
    public void Interact(GameObject who) => Role.Command();
}
