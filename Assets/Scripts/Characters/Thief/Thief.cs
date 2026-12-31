using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;

// Hırsız (Oda 5): çekirdeği çalmak isteyen bozuk robot. Kararı GOAP verir: dünya durumu + hedef + eylemler (aynı nesnedeki GoapAction'lar).
// Algı:    kasa açık mı, konsol bozuk mu, oyuncu görünüyor mu (Vision), oyuncu eylem yerlerine ne kadar yakın.
// Hedef:   iki hedefi vardır. Normalde "kacti" (çekirdekle kaç); oyuncuyu görünce bir süre "gizli" (gözden kaybol).
// Karar:   GoapPlanner en ucuz eylem dizisini bulur. Oyuncuya yakın yerlerdeki eylemler pahalılaşır,
//          bu yüzden plan oyuncunun durduğu yere göre değişir. Eylem engellenirse ya da belirgin ucuz bir yol çıkarsa yeniden plan yapar.
// Hareket: ThiefMover (NavMeshAgent).
// Oyuncu odaya girince başlar, oda sıfırlanınca başa döner. Çekirdekle çıkışa varırsa oda baştan başlar.
[RequireComponent(typeof(ThiefMover), typeof(HideFromPlayer))]
public class Thief : MonoBehaviour, IProgress
{
    public int roomIndex = 4;                   // Oda 5 (sayım 0'dan başlar)
    public Transform player;
    public ThiefRole helper;                    // dron: eylemin yerini koruyabilir, kaçarken yavaşlatır

    [Header("Algı")]
    public Vision vision;                       // bekçilerle aynı görüş bileşeni; hedefi oyuncu
    public Door mainDoor;
    public NavMeshLink ventLink;                // menfez açık mı
    public FusePanel panel;                     // bozuksa konsol çalışmaz

    [Header("Oyuncudan çekinme (eylem maliyeti)")]
    public float fearCost = 6f;                 // oyuncu eylemin tam yerindeyse eklenen maliyet
    public float fearRange = 10f;               // bu uzaklıkta ek maliyet sıfıra iner (m)

    [Header("Yeniden plan")]
    public float reconsiderInterval = 1f;       // yürürken bu aralıkla daha ucuz plan arar (sn)
    public float switchMargin = 2f;             // yeni plan en az bu kadar ucuz değilse fikir değiştirmez
    public float skipDuration = 3f;             // ulaşılamayan eylem bu süre plana alınmaz (sn)

    [Header("Saklanma")]
    public float hideTimeout = 6f;              // en çok bu kadar saklanır (sn)
    public float hideCooldown = 6f;             // sonra bu süre yeniden saklanmaz (sn)
    public float hideRecheck = 0.5f;            // seçtiği yer hâlâ saklı mı diye bakma aralığı (sn)
    public float hideSpeed = 1.3f;              // saklanmaya koşarken hız çarpanı

    [Header("Sersemleme ve kaçış")]
    public float stunTime = 4f;
    public float stunImmunity = 8f;             // ayıldıktan sonra bu süre yeniden sersemlemez (sn)
    public float escapeFailDelay = 2f;          // çekirdekle kaçınca oda bu kadar sonra başa döner (sn)

    public WorldState World { get; private set; } = new WorldState();
    public List<GoapAction> Plan { get; private set; }
    public int Step { get; private set; }
    public GoapAction CurrentAction => Plan != null && Step < Plan.Count ? Plan[Step] : null;
    public bool Performing { get; private set; }    // eylemin yerine vardı, uğraşıyor
    public bool GoalReached { get; private set; }   // çekirdekle kaçtı
    public bool Caught { get; private set; }
    public bool VaultTampered { get; private set; } // kasaya müdahale başladı (konsol bunu bekler)
    public bool HasCore => World.Get("cekirdekVar");
    public bool Hiding => goal == hideGoal;
    public bool Stunned => stunTimer > 0f;
    public bool CanBeStunned => active && !Stunned && !mover.InVent && Time.time >= stunnableAt;

    readonly WorldState escapeGoal = new WorldState(), hideGoal = new WorldState();
    WorldState goal;
    ThiefMover mover;
    HideFromPlayer hide;
    GoapAction[] actions;
    bool active;                                // oyuncu odaya girdi mi
    float actionTimer, reconsiderTimer, stunTimer, stunnableAt, escapeTimer;
    float hideTimer, recheckTimer, nextHideTime;
    GoapAction skipAction;                      // ulaşılamayan eylem (skipUntil'e kadar plana alınmaz)
    float skipUntil;

    void Awake()
    {
        mover = GetComponent<ThiefMover>();
        hide = GetComponent<HideFromPlayer>();
        actions = GetComponents<GoapAction>();
        escapeGoal.Set("kacti", true);
        hideGoal.Set("gizli", true);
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

    void ResetThief()
    {
        gameObject.SetActive(true);             // yakalandıysa sahneye geri döner
        foreach (GoapAction action in actions) action.ResetAction();
        World = new WorldState();
        goal = escapeGoal;
        Plan = null;
        active = Performing = GoalReached = Caught = VaultTampered = false;
        stunTimer = stunnableAt = nextHideTime = escapeTimer = 0f;
        skipAction = null;
        vision.Forget();
        mover.ReturnToStart();
    }

    void Update()
    {
        if (!active)
        {
            if (CheckpointManager.Instance.CurrentRoom != roomIndex) return;
            active = true;
            Sense();
            SetGoal(escapeGoal);
        }
        if (GoalReached) { UpdateEscapeFail(); return; }
        mover.KeepDistance(player.position);
        if (Stunned) { UpdateStun(); return; }

        Sense();
        UpdateGoal();
        mover.SetSpeed((Hiding ? hideSpeed : 1f) * helper.ThiefSpeedMultiplier);
        Reconsider();
        if (CurrentAction != null) Execute(CurrentAction);
    }

    // ---- Algı ----

    void Sense()
    {
        bool open = mainDoor.IsOpen || ventLink.enabled;
        World.Set("kasaAcik", open);            // oyuncu kapıyı kapatırsa bilgi düşer
        World.Set("konsolBozuk", panel.Broken); // oyuncu panoyu onarırsa düşer
        if (open) VaultTampered = true;
    }

    // ---- Hedef seçimi: gözden kaybol ya da çekirdekle kaç ----

    void UpdateGoal()
    {
        if (!Hiding)
        {
            // Çekirdek ondaysa saklanmaz, çıkışa koşar
            if (!vision.CanSeeTarget || HasCore || mover.InVent || Time.time < nextHideTime || !hide.Choose()) return;
            hideTimer = recheckTimer = 0f;
            SetGoal(hideGoal);
            return;
        }

        hideTimer += Time.deltaTime;
        recheckTimer += Time.deltaTime;
        if (World.Satisfies(hideGoal) || hideTimer >= hideTimeout)
        {
            World.Set("gizli", false);
            nextHideTime = Time.time + hideCooldown;
            SetGoal(escapeGoal);
        }
        else if (recheckTimer >= hideRecheck)
        {
            recheckTimer = 0f;
            if (hide.Exposed && hide.Choose()) Performing = false;      // oyuncu saklandığı yeri görüyor: yer değiştir
        }
    }

    void SetGoal(WorldState next)
    {
        goal = next;
        Adopt(FindPlan());
    }

    // ---- Karar: plan ----

    List<GoapAction> FindPlan()
    {
        foreach (GoapAction action in actions) action.ExtraCost = Fear(action);
        return GoapPlanner.Plan(World, goal, actions.Where(Usable).ToList());
    }

    // Oyuncu eylemin yerine ne kadar yakınsa o kadar pahalı. Kaçış ve saklanma etkilenmez: başka seçenekleri yok.
    float Fear(GoapAction action)
    {
        if (action == hide || action is EscapeToExit) return 0f;
        float distance = SteeringBehaviors.Flat(player.position - action.target.position).magnitude;
        return fearCost * Mathf.Clamp01(1f - distance / fearRange);
    }

    // Eylem sahnede yapılabilir mi; oyuncu ya da dron yerini tutmuyor mu
    bool Usable(GoapAction action)
    {
        if (!action.IsAvailable || helper.IsGuarding(action.target)) return false;
        if (action == skipAction && Time.time < skipUntil) return false;
        return SteeringBehaviors.Flat(player.position - action.target.position).magnitude >= action.blockRadius;
    }

    void Adopt(List<GoapAction> plan)
    {
        Plan = plan;
        Step = 0;
        Performing = false;
        reconsiderTimer = 0f;
        mover.Stop();
    }

    // Plan bozulduysa hemen, yürürken ise aralıklarla (belirgin ucuz bir yol çıktıysa) yeniden plan
    void Reconsider()
    {
        GoapAction action = CurrentAction;
        reconsiderTimer += Time.deltaTime;
        bool broken = action != null && (!Usable(action) || !World.Satisfies(action.Preconditions));
        if (broken) { Adopt(FindPlan()); return; }
        if (Performing || mover.InVent || reconsiderTimer < reconsiderInterval) return;

        reconsiderTimer = 0f;
        List<GoapAction> plan = FindPlan();
        if (action == null || (plan != null && Cost(plan) + switchMargin < Cost(Plan.Skip(Step)))) Adopt(plan);
    }

    static float Cost(IEnumerable<GoapAction> plan) => plan.Sum(a => a.TotalCost);

    // ---- Eylemi yürütme: yerine git, süresi kadar uğraş, yap ----

    void Execute(GoapAction action)
    {
        if (!Performing)
        {
            if (SteeringBehaviors.Flat(action.target.position - transform.position).magnitude > action.reachDistance)
            {
                mover.MoveTo(action.target.position);
                if (!mover.Stuck) return;
                skipAction = action;            // yol yarım kaldı: bu eylemi kısa süre atla
                skipUntil = Time.time + skipDuration;
                Adopt(FindPlan());
                return;
            }
            mover.Stop();
            Performing = true;
            actionTimer = 0f;
            if (action.Effects.Get("kasaAcik")) VaultTampered = true;
        }

        actionTimer += Time.deltaTime;
        if (actionTimer < action.duration) return;
        action.Perform(gameObject);
        World.Apply(action.Effects);
        Performing = false;
        Step++;
        GoalReached = World.Satisfies(escapeGoal);
    }

    // ---- Oyuncunun yaptıkları ----

    // Çekirdekle yakalandı: çekirdek yerine döner, oda kazanılır
    public void GetCaught()
    {
        Caught = true;
        World.Set("cekirdekVar", false);
        gameObject.SetActive(false);
    }

    // Çekirdeği almadan yakalandı: sersemler, kartı düşürür (kart yerine döner)
    public void Stun()
    {
        stunTimer = stunTime;
        goal = escapeGoal;
        Adopt(null);
        mover.Tilt(true);
        if (!World.Get("kartVar")) return;
        World.Set("kartVar", false);
        GetComponent<TakeKeyCard>().ResetAction();
    }

    void UpdateStun()
    {
        stunTimer -= Time.deltaTime;
        if (Stunned) return;
        stunnableAt = Time.time + stunImmunity;
        mover.Tilt(false);
        Sense();
        SetGoal(escapeGoal);
    }

    // Çekirdekle kaçtı: kısa bir gecikmeyle oda başa döner
    void UpdateEscapeFail()
    {
        escapeTimer += Time.deltaTime;
        if (escapeTimer >= escapeFailDelay) CheckpointManager.Instance.FailRoom();
    }

    // ---- Görünüm: iş barı ve F1 yazısı ----

    public float Progress => Performing && !Hiding ? Mathf.Clamp01(actionTimer / CurrentAction.duration) : 0f;
    public Color ProgressColor => new Color(0.9f, 0.2f, 0.2f);
    public string ProgressText => Stunned ? $"SERSEMLEDİ {stunTimer:0.0}"
        : !Performing || Hiding ? "" : CurrentAction.WorkText;

    public string DebugText => $"Hedef: {(Hiding ? "gözden kaybol" : "çekirdekle kaç")}\nPlan: {PlanText}\n{StepText}";

    string PlanText => Plan == null ? "yok"
        : string.Join(" → ", Plan.Select((a, i) => i == Step ? $"[{a.ActionName}]" : a.ActionName)) + $" (maliyet {Cost(Plan.Skip(Step)):0.0})";

    string StepText => !active ? "bekliyor (oyuncu odada değil)"
        : GoalReached ? "çekirdekle kaçtı"
        : Stunned ? "sersem"
        : CurrentAction == null ? "plan yok, yeniden denenecek"
        : $"Adım {Step + 1}/{Plan.Count}: {CurrentAction.ActionName} ({(Performing ? "yapıyor" : "gidiyor")})";
}
