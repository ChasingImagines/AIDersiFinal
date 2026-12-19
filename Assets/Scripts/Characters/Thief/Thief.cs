using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Hırsız (Oda 5, Hafta 13). Kararı GOAP verir: dünya durumu + hedef + eylemler (aynı nesnedeki GoapAction'lar).
// Algı:    kasa açık mı (ana kapı ya da menfez), oyuncu bir eylemin yerini tutuyor mu.
// Karar:   GoapPlanner en ucuz eylem dizisini bulur. Sıradaki eylem engellenir ya da önkoşulu bozulursa
//          yeniden plan yapar: ana plan (kart → ana kapı) tıkanınca yan plan (menfez) seçilir.
// Hareket: NavMeshAgent ile eylemin yerine gider (bekçiler gibi), varınca eylemin süresi kadar uğraşır.
//          Menfez bir NavMeshLink'tir; geçerken hırsız sürünür (görsel alçalır).
// Oyuncu Oda 5'e girince başlar; oda sıfırlanınca başlangıç konumuna ve başlangıç durumuna döner.
// Çekirdekle çıkışa varırsa (konsol kilitli değilken) kısa bir gecikmeyle CheckpointManager.FailRoom çağrılır.
[RequireComponent(typeof(NavMeshAgent))]
public class Thief : MonoBehaviour
{
    public int roomIndex = 4;                   // Oda 5 (sayım 0'dan başlar)
    public string goalFact = "kacti";           // hedef: bu bilgi doğru olsun
    public float destinationSampleRadius = 2f;  // eylem yeri NavMesh dışındaysa bu yarıçapta en yakın nokta aranır (m)
    public float replanInterval = 1f;           // plan bulunamazsa bu aralıkla yeniden denenir (sn)
    public float escapeFailDelay = 2f;          // çekirdekle kaçınca oda bu kadar sonra başa döner (oyuncu log'u görsün diye, sn)

    [Header("Algı")]
    public Door mainDoor;                       // ana kapı açık mı → kasaAcik
    public NavMeshLink ventLink;                // menfez açık mı → kasaAcik
    public Transform player;                    // eylemin yerine blockRadius kadar yakınsa o eylem engellenir

    [Header("Görsel")]
    public Transform visual;
    public float crawlScale = 0.35f;            // menfezde sürünürken boy oranı

    public List<GoapAction> Plan { get; private set; }
    public int Step { get; private set; }
    public GoapAction CurrentAction => Plan != null && Step < Plan.Count ? Plan[Step] : null;
    public bool Performing { get; private set; }    // eylemin yerine vardı, uğraşıyor
    public bool GoalReached { get; private set; }
    public WorldState World { get; private set; }
    public bool VaultTampered { get; private set; } // kasaya müdahale başladı (konsol bunu bekler)
    public bool HasCore => World != null && World.Get("cekirdekVar");

    NavMeshAgent agent;
    GoapAction[] actions;
    WorldState goal;
    Vector3 startPosition;
    Quaternion startRotation;
    Vector3 visualPosition, visualScale;
    bool active;                                // oyuncu odaya girdi mi
    float actionTimer, replanTimer;
    string lastPlanText;
    CoreConsole console;                        // kilitliyse kaçış odayı başa döndürmez (TakeCore'un konsolu)
    bool escapePending;                         // kaçış görüldü, FailRoom bekleniyor (bir kaçışta tek tetik)
    float escapeTimer;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        actions = GetComponents<GoapAction>();
        goal = new WorldState();
        goal.Set(goalFact, true);
        startPosition = transform.position;
        startRotation = transform.rotation;
        if (visual != null) { visualPosition = visual.localPosition; visualScale = visual.localScale; }
        TakeCore takeCore = GetComponent<TakeCore>();
        if (takeCore != null) console = takeCore.console;
    }

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        ResetThief();
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void OnRoomRestarted(int room)
    {
        if (room == roomIndex) ResetThief();
    }

    // Başlangıç: sahne nesneleri yerine, dünya durumu boş, hırsız başlangıç noktasında ve beklemede
    void ResetThief()
    {
        foreach (GoapAction action in actions) action.ResetAction();
        World = new WorldState();
        Plan = null;
        Step = 0;
        Performing = false;
        GoalReached = false;
        VaultTampered = false;
        escapePending = false;
        active = false;
        lastPlanText = null;
        agent.Warp(startPosition);
        transform.rotation = startRotation;
        agent.ResetPath();
    }

    // Algı: kasaya giriş açık mı (ana kapı ya da menfez). Oyuncu ana kapıyı kapatırsa bilgi düşer.
    void Sense()
    {
        bool open = (mainDoor != null && mainDoor.IsOpen) || (ventLink != null && ventLink.enabled);
        World.Set("kasaAcik", open);
        if (open) VaultTampered = true;
    }

    // Eylem sahnede yapılabilir mi ve oyuncu eylemin yerini tutmuyor mu
    bool Usable(GoapAction action)
    {
        if (!action.IsAvailable) return false;
        if (player == null || action.blockRadius <= 0f) return true;
        Vector3 d = player.position - action.target.position;
        d.y = 0f;
        return d.magnitude > action.blockRadius;
    }

    void MakePlan(string reason)
    {
        Plan = GoapPlanner.Plan(World, goal, actions.Where(Usable).ToList());
        Step = 0;
        Performing = false;
        replanTimer = 0f;
        agent.ResetPath();
        string text = Plan != null ? string.Join(" → ", Plan.Select(a => a.ActionName)) : "bulunamadı, bekliyor";
        if (text != lastPlanText) Debug.Log($"[Hırsız] {reason} Plan: {text}  (durum: {World})");
        lastPlanText = text;
    }

    void Update()
    {
        UpdateVisual();
        if (!active)
        {
            if (CheckpointManager.Instance.CurrentRoom != roomIndex) return;
            active = true;                      // oyuncu odaya girdi
            Sense();
            MakePlan("Oyuncu odaya girdi.");
        }
        if (GoalReached) { UpdateEscapeFail(); return; }
        Sense();

        GoapAction action = CurrentAction;
        if (action == null)
        {
            // Plan yok (ya da bitti ama hedef sağlanmadı): arada bir yeniden dene
            replanTimer += Time.deltaTime;
            if (replanTimer >= replanInterval) MakePlan("Yeniden deneme.");
            return;
        }
        if (!Usable(action)) { MakePlan($"{action.ActionName} engellendi."); return; }

        if (!Performing)
        {
            // Sıradaki eylem artık yapılamıyorsa yeniden plan
            if (!World.Satisfies(action.Preconditions)) { MakePlan($"{action.ActionName} önkoşulu bozuldu."); return; }

            Vector3 toTarget = action.target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > action.reachDistance)
            {
                MoveTo(action.target.position);
                return;
            }
            agent.ResetPath();                  // vardı
            Performing = true;
            actionTimer = 0f;
            if (action.Effects.Get("kasaAcik")) VaultTampered = true;   // kapıyı/menfezi açmaya başladı
        }

        actionTimer += Time.deltaTime;
        if (actionTimer < action.duration) return;

        action.Perform(gameObject);
        World.Apply(action.Effects);
        Performing = false;
        Step++;
        if (World.Satisfies(goal))
        {
            GoalReached = true;
            Debug.Log("[Hırsız] Hedefe ulaştı: çekirdekle çıkışa vardı.");
            // Kaybetme: çekirdek hırsızda ve konsol kilitli değilse, kısa bir gecikmeyle oda başa döner
            if (HasCore && (console == null || !console.Locked))
            {
                escapePending = true;
                escapeTimer = 0f;
                Debug.Log($"[Oda 5] Hırsız çekirdekle kaçtı! Görev başarısız, oda {escapeFailDelay:0.#} sn sonra baştan başlıyor.");
            }
        }
    }

    // Kaçıştan sonra bekleyip FailRoom çağırır. Bir kaçışta yalnızca bir kez (escapePending hemen düşer);
    // bu arada oda başka bir nedenle sıfırlanırsa ResetThief bekleyişi iptal eder.
    void UpdateEscapeFail()
    {
        if (!escapePending) return;
        escapeTimer += Time.deltaTime;
        if (escapeTimer < escapeFailDelay) return;
        escapePending = false;
        if (CheckpointManager.Instance.CurrentRoom == roomIndex) CheckpointManager.Instance.FailRoom();
    }

    void MoveTo(Vector3 point)
    {
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, destinationSampleRadius, NavMesh.AllAreas)) point = hit.position;
        if (!agent.hasPath || (agent.destination - point).sqrMagnitude > 0.01f) agent.SetDestination(point);
    }

    // Menfez geçişinde (NavMeshLink) sürünür: görsel alçalır
    void UpdateVisual()
    {
        if (visual == null) return;
        float s = agent.isOnOffMeshLink ? crawlScale : 1f;
        visual.localScale = new Vector3(visualScale.x, visualScale.y * s, visualScale.z);
        visual.localPosition = new Vector3(visualPosition.x, visualPosition.y * s, visualPosition.z);
    }
}
