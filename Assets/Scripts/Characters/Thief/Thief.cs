using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Hırsız (Oda 5, Hafta 13). Kararı GOAP verir: dünya durumu + hedef + eylemler (aynı nesnedeki GoapAction'lar).
// Algı:    kasa açık mı (ana kapı ya da menfez), oyuncu bir eylemin yerini tutuyor mu, oyuncu görünüyor mu (Vision).
// Karar:   GoapPlanner en ucuz eylem dizisini bulur. Sıradaki eylem engellenir ya da önkoşulu bozulursa
//          yeniden plan yapar: ana plan (kart → ana kapı) tıkanınca yan plan (menfez) seçilir.
//          Oyuncuyu görünce planı keser, kısa süre saklanır (yoksa kaçar); süre dolunca ya da oyuncu
//          görüşten çıkınca yeniden plan yapar. Saklanmanın bekleme süresi (cooldown) vardır.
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

    public ThiefRole helper;                    // dron bir eylemin yerini koruyorsa o eylem de engellenir (boş bırakılabilir)

    [Header("Kaç / Saklan")]
    public Vision vision;                       // bekçilerle aynı görüş bileşeni; hedefi oyuncu
    public Transform[] hideSpots;               // saklanma noktaları (kasanın çevresi)
    public float hideDuration = 3.5f;           // oyuncuyu görünce en çok bu kadar saklanır (sn)
    public float hideCooldown = 6f;             // saklanma bittikten sonra bu süre yeniden saklanmaz (sn)
    public float hiddenConfirmTime = 0.5f;      // noktaya varıp oyuncuyu bu kadar görmezse saklanma erken biter (sn)
    public float fleeDistance = 6f;             // uygun saklanma noktası yoksa oyuncudan bu kadar uzağa kaçar (m)
    public float panicDistance = 3f;            // saklandığı yerde oyuncu bu kadar yaklaşırsa yeni yer seçer (m)

    [Header("Oda sınırı ve oyuncu mesafesi")]
    public Collider roomBounds;                 // Oda 5 alanı (RoomTrigger): hırsızın bütün hedefleri bunun içinde kalır
    public float minPlayerDistance = 1.1f;      // oyuncuyla iç içe geçmesin: daha yakınsa geri çekilir (m); plan değişmez
    public float stuckTime = 1.5f;              // hedefe yol yarımken bu kadar duraksa o eylem kısa süre atlanır (sn)
    public float skipDuration = 3f;             // ulaşılamayan eylem bu kadar süre plana alınmaz (sn)

    [Header("Görsel")]
    public Transform visual;
    public float crawlScale = 0.35f;            // menfezde sürünürken boy oranı

    public List<GoapAction> Plan { get; private set; }
    public int Step { get; private set; }
    public GoapAction CurrentAction => Plan != null && Step < Plan.Count ? Plan[Step] : null;
    public bool Performing { get; private set; }    // eylemin yerine vardı, uğraşıyor
    public bool GoalReached { get; private set; }
    public bool Caught { get; private set; }        // oyuncu çekirdekle kaçarken yakaladı
    public WorldState World { get; private set; }
    public bool VaultTampered { get; private set; } // kasaya müdahale başladı (konsol bunu bekler)
    public bool HasCore => World != null && World.Get("cekirdekVar");
    public bool Hiding { get; private set; }        // planı kesip saklanıyor / kaçıyor

    // Hata ayıklama görünümü (F1) için: etkin plan (sıradaki adım köşeli parantezde) ve adım bilgisi
    public string PlanText => Plan == null ? "yok"
        : string.Join(" → ", Plan.Select((a, i) => i == Step ? $"[{a.ActionName}]" : a.ActionName));
    public string StepText
    {
        get
        {
            if (!active) return "bekliyor (oyuncu odada değil)";
            if (GoalReached) return "çekirdekle kaçtı";
            if (Hiding) return $"{(hidingAtSpot ? "saklanıyor" : "kaçıyor")} {hideTimer:0.0}/{hideDuration:0.#} sn";
            if (CurrentAction == null) return "plan yok, yeniden denenecek";
            return $"Adım {Step + 1}/{Plan.Count}: {CurrentAction.ActionName} ({(Performing ? "yapıyor" : "gidiyor")})";
        }
    }
    public string DebugText => $"Plan: {PlanText}\n{StepText}";

    NavMeshAgent agent;
    float normalSpeed;                          // ajanın Inspector'daki hızı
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
    float hideTimer, hiddenTimer, nextHideTime, retargetTimer;
    bool hidingAtSpot;                          // saklanma noktasına mı gidiyor (değilse kaçıyor)
    float stuckTimer, skipUntil;
    GoapAction skipAction;                      // hedefine ulaşılamayan eylem (skipUntil'e kadar plana alınmaz)

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        normalSpeed = agent.speed;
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
        gameObject.SetActive(true);             // yakalandıysa sahneye geri döner
        Caught = false;
        foreach (GoapAction action in actions) action.ResetAction();
        World = new WorldState();
        Plan = null;
        Step = 0;
        Performing = false;
        GoalReached = false;
        VaultTampered = false;
        escapePending = false;
        Hiding = false;
        nextHideTime = 0f;
        stuckTimer = 0f;
        skipAction = null;
        if (vision != null) vision.Forget();
        active = false;
        lastPlanText = null;
        agent.Warp(startPosition);
        transform.rotation = startRotation;
        agent.ResetPath();
        agent.isStopped = false;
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
        if (action == skipAction && Time.time < skipUntil) return false;
        if (helper != null && helper.IsGuarding(action.target)) return false;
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
        KeepDistanceFromPlayer();
        agent.speed = helper != null ? normalSpeed * helper.ThiefSpeedMultiplier : normalSpeed;   // dron yolunu kesince yavaşlar
        if (GoalReached) { UpdateEscapeFail(); return; }
        Sense();

        // Oyuncuyu gördü: planı kes, kısa süre saklan (menfezde sürünürken kesilmez; cooldown dolmadan yeniden saklanmaz)
        if (Hiding) { UpdateHide(); return; }
        if (vision != null && vision.CanSeeTarget && Time.time >= nextHideTime && !agent.isOnOffMeshLink)
        {
            StartHide();
            return;
        }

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
                // Yol yarım (hedef duvarın/kapalı kapının ötesinde) ve hırsız durdu: bu eylemi kısa süre atla, yeniden plan
                bool stalled = !agent.pathPending && agent.velocity.sqrMagnitude < 0.01f
                               && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete);
                stuckTimer = stalled ? stuckTimer + Time.deltaTime : 0f;
                if (stuckTimer >= stuckTime)
                {
                    stuckTimer = 0f;
                    skipAction = action;
                    skipUntil = Time.time + skipDuration;
                    MakePlan($"{action.ActionName} yerine ulaşılamıyor.");
                }
                return;
            }
            stuckTimer = 0f;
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

    // Oyuncu yakaladı (ThiefCatch): çekirdek yerine döner, hırsız sahneden kalkar, oda kazanılır
    public void GetCaught()
    {
        Caught = true;
        World.Set("cekirdekVar", false);
        GetComponent<TakeCore>().ResetAction();
        gameObject.SetActive(false);
        Debug.Log("[Hırsız] Yakalandı: çekirdek kurtarıldı. Oda 5 kazanıldı.");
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

    void StartHide()
    {
        // Gidecek geçerli bir yer yoksa saklanma başlamaz: plan sürer (yerinde donup beklemesin)
        if (!PickHideDestination())
        {
            nextHideTime = Time.time + hideCooldown;
            return;
        }
        Hiding = true;
        Performing = false;                     // yarım kalan eylem iptal; saklanma bitince yeniden plan
        hideTimer = 0f;
        hiddenTimer = 0f;
        retargetTimer = 0f;
        stuckTimer = 0f;
        lastPlanText = null;                    // saklanmadan sonraki plan her zaman log'a yazılsın
        Debug.Log($"[Hırsız] Oyuncuyu gördü: plan kesildi, {(hidingAtSpot ? "saklanıyor" : "kaçıyor")} (en çok {hideDuration:0.#} sn).");
    }

    // Saklanma/kaçış yeri seçip oraya yönelir; yer yoksa ya da çok yakınsa false
    bool PickHideDestination()
    {
        hidingAtSpot = FindHideSpot(out Vector3 point);
        if (Vector3.Distance(Flat(point), Flat(transform.position)) < 1f) return false;
        return SetDestinationSafe(point);
    }

    // Saklanma: noktaya git, varınca oyuncuya dön (görüş konisi oyuncuyu kontrol etsin).
    // Oyuncu saklandığı yere panicDistance kadar yaklaşırsa yeni yer seçer (yerinde beklemez).
    // Süre dolunca ya da noktada oyuncuyu hiddenConfirmTime boyunca görmezse biter ve yeniden plan yapılır.
    void UpdateHide()
    {
        hideTimer += Time.deltaTime;
        retargetTimer += Time.deltaTime;
        bool arrived = !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.3f);
        if (arrived)
        {
            Vector3 toPlayer = Flat(vision.target.position - transform.position);
            if (toPlayer.magnitude < panicDistance && retargetTimer >= 0.5f)
            {
                retargetTimer = 0f;
                hiddenTimer = 0f;
                PickHideDestination();
            }
            else
            {
                if (toPlayer.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toPlayer);
                hiddenTimer = vision.CanSeeTarget ? 0f : hiddenTimer + Time.deltaTime;
            }
        }

        bool lostSight = hiddenTimer >= hiddenConfirmTime;
        if (hideTimer < hideDuration && !lostSight) return;
        Hiding = false;
        nextHideTime = Time.time + hideCooldown;
        MakePlan(lostSight ? "Oyuncu görüşten çıktı." : "Saklanma süresi doldu.");
    }

    // Oyuncunun göremediği, oyuncudan önce varılabilen en yakın saklanma noktası.
    // Yoksa oyuncudan uzağa doğru kaçış noktası döner (false).
    bool FindHideSpot(out Vector3 point)
    {
        Vector3 threat = vision.target.position;
        Vector3 eye = Vector3.up * vision.eyeHeight;
        var path = new NavMeshPath();
        float best = float.MaxValue;
        point = transform.position;
        foreach (Transform spot in hideSpots)
        {
            Vector3 p = spot.position;
            if (!InRoom(p)) continue;
            float myDistance = Vector3.Distance(Flat(p), Flat(transform.position));
            if (Vector3.Distance(Flat(p), Flat(threat)) < myDistance) continue;            // oyuncu oraya benden önce varır
            if (!LineBlocked(threat + eye, p + eye)) continue;                              // oyuncu orayı görüyor
            if (!NavMesh.SamplePosition(p, out NavMeshHit navHit, 1f, NavMesh.AllAreas)) continue;
            if (!agent.CalculatePath(navHit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            if (myDistance < best) { best = myDistance; point = navHit.position; }
        }
        if (best < float.MaxValue) return true;

        // Kaçış: oyuncunun tersi ve iki yanındaki yönleri dene; oda içinde, ulaşılabilir ve oyuncudan en uzak olanı seç
        Vector3 away = Flat(transform.position - threat);
        away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
        float farthest = -1f;
        foreach (float angle in new[] { 0f, 45f, -45f, 90f, -90f })
        {
            Vector3 candidate = ClampToRoom(transform.position + Quaternion.Euler(0f, angle, 0f) * away * fleeDistance);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit fleeHit, 2f, NavMesh.AllAreas) || !InRoom(fleeHit.position)) continue;
            if (Vector3.Distance(Flat(fleeHit.position), Flat(transform.position)) < 2f) continue;     // duvar dibi: kaçamaz
            if (!agent.CalculatePath(fleeHit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            float fromPlayer = Vector3.Distance(Flat(fleeHit.position), Flat(threat));
            if (fromPlayer > farthest) { farthest = fromPlayer; point = fleeHit.position; }
        }
        return false;
    }

    // Oyuncudan noktaya görüş hattı kesiliyor mu (hırsızın kendi gövdesi engel sayılmaz)
    bool LineBlocked(Vector3 from, Vector3 to)
    {
        Vector3 dir = (to - from).normalized;
        for (int i = 0; i < 2; i++)
        {
            if (!Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.transform.IsChildOf(vision.target)) return false;
            if (!hit.transform.IsChildOf(transform)) return true;
            from = hit.point + dir * 0.05f;      // kendi gövdesine çarptı: ötesinden devam
        }
        return false;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // Oda sınırı: hedefler Oda 5 alanının içine kırpılır (önceki odaya ya da koridora kaçmasın)
    bool InRoom(Vector3 p)
    {
        if (roomBounds == null) return true;
        Bounds b = roomBounds.bounds;
        return p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z;
    }

    Vector3 ClampToRoom(Vector3 p)
    {
        if (roomBounds == null) return p;
        Bounds b = roomBounds.bounds;
        return new Vector3(Mathf.Clamp(p.x, b.min.x, b.max.x), p.y, Mathf.Clamp(p.z, b.min.z, b.max.z));
    }

    // Geçerli hedef: oda içine kırp, NavMesh'e oturt, durdurulmuşsa yeniden yürüt ve SetDestination ver
    bool SetDestinationSafe(Vector3 point)
    {
        point = ClampToRoom(point);
        if (!NavMesh.SamplePosition(point, out NavMeshHit hit, destinationSampleRadius, NavMesh.AllAreas)) return false;
        if (!InRoom(hit.position)) return false;
        agent.isStopped = false;
        return agent.SetDestination(hit.position);
    }

    // Eylemin yerine yürü. Yol hesaplanırken (pathPending) yeniden SetDestination verilmez; yoksa hesap her karede
    // baştan başlar ve ajan yerinde sayar. Hedef değişmişse, yol yoksa ya da ajan durdurulmuşsa yeni hedef verilir.
    void MoveTo(Vector3 point)
    {
        if (agent.pathPending) return;
        point = ClampToRoom(point);
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, destinationSampleRadius, NavMesh.AllAreas)) point = hit.position;
        if (agent.isStopped || !agent.hasPath || (agent.destination - point).sqrMagnitude > 0.01f) SetDestinationSafe(point);
    }

    // Oyuncuyla iç içe geçmesin: minPlayerDistance'tan yakınsa NavMesh üzerinde geri çekilir.
    // Yalnızca konumu düzeltir; plan, saklanma ya da engel durumu değişmez (sürtünme tek başına tetik değildir).
    void KeepDistanceFromPlayer()
    {
        if (player == null || agent.isOnOffMeshLink) return;
        Vector3 d = Flat(transform.position - player.position);
        float m = d.magnitude;
        if (m >= minPlayerDistance) return;
        Vector3 dir = m > 0.01f ? d / m : -transform.forward;
        Vector3 step = dir * (minPlayerDistance - m);
        if (InRoom(transform.position + step)) agent.Move(step);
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
