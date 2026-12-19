using System.Collections.Generic;
using UnityEngine;

// Destek dronu (Aşama 3, Hafta 12): oyuncuya eşlik eder, rota varsa önden gider, oyuncu geride kalırsa bekler.
// Bekçili odada (Oda 2) gizliliğe yardım eder: bekçi yakınken oyuncunun arkasında alçalır,
// tehlike büyürse en uygun saklanma noktasına gidip orayı işaret eder.
// Kaçak odasında (Oda 3) yaratığın kaçış yönüne göre "kesme noktasını" (yaratığın birazdan olacağı yer)
// yandan ve yukarıdan gösterir; oyuncu oraya giderse yaratığın önünü keser.
// Algı:    oyuncuya yatay uzaklık, oyuncuyu duvar arkasından görüp görmediği (son görülen konum),
//          sıradaki rota noktasına uzaklık; en yakın bekçiye uzaklık, oyuncunun bekçiden saklı olup olmadığı
//          (bekçinin gözünden oyuncuya ışın bir saklanma engeline çarpıyor mu), oyuncunun sessiz yürüyüp yürümediği.
//          kaçağın hızı (kaçış yönü).
// Karar:   birkaç if, öncelik sırasıyla:
//          oyuncu kaçağın odasında ve kaçak serbest → Yonlendir;
//          bekçi çok yakın ve oyuncu açıkta → Saklan;  bekçi yakın ya da oyuncu sessiz yürüyor (açıktayken) → Sessiz;
//          yoksa: rota yok → Takip;  rota var → Rehber;  Rehber'de oyuncu çok geride → Bekle.
// Hareket: Vehicle + Arrive (hedefe yavaşlayarak varır) + engelden kaçınma, ağırlıklı toplam. Yükseklik yumuşakça değişir.
// Çarpıştırıcısı yoktur: oyuncuyu itemez, bekçilerin görüş ışınını kesmez, NavMesh'i etkilemez.
[RequireComponent(typeof(Vehicle))]
public class SupportDrone : MonoBehaviour
{
    public enum Mode { Takip, Rehber, Bekle, Sessiz, Saklan, Yonlendir }

    public Transform player;
    public StateLabel label;                    // F1 ile görünen durum yazısı (boş bırakılabilir)

    [Header("Rehberlik kancası")]
    // Oda numarasına göre rota: roomRoutes[0] = Oda 1. Rotanın çocuk nesneleri sırayla waypoint'tir.
    // Boş bırakılan odada dron yalnızca oyuncuyu takip eder.
    public Transform[] roomRoutes;
    public float waypointRadius = 0.6f;         // bu kadar yaklaşınca sıradaki noktaya geçer (m)

    [Header("Hız (m/sn)")]
    public float followSpeed = 7f;              // takipte: oyuncu koşarken de yetişsin
    public float guideSpeed = 5f;               // rehberlikte: yürüyüşten (4) biraz hızlı, öne geçip bekler

    [Header("Mesafeler (m)")]
    public float flyHeight = 2.4f;              // uçuş yüksekliği (oyuncunun başının üstü)
    public float followDistance = 2f;           // takipte oyuncudan bu kadar uzakta durur
    public float arriveSlowingRadius = 3f;      // Arrive: hedefe bu kadar kala yavaşlamaya başlar
    public float waitDistance = 6f;             // rehberlikte oyuncu bundan uzaksa bekler
    public float resumeDistance = 4f;           // beklerken oyuncu bundan yakına gelince devam eder

    [Header("Gizlilik (bekçili odalar)")]
    public Guard[] guards;                      // yalnızca oyuncunun bulunduğu odadakiler dikkate alınır
    public Collider[] hidingSpots;              // saklanma engelleri (Oda 2'de Cover1-4)
    public float cautionDistance = 10f;         // bekçi bundan yakınsa Sessiz (bekçinin görüş mesafesi kadar)
    public float dangerDistance = 6f;           // bekçi bundan yakınsa ve oyuncu açıktaysa Saklan
    public float dangerExitMargin = 1f;         // Saklan'dan çıkmak için bekçi dangerDistance + bu kadar uzaklaşmalı
    public float stealthDistance = 1.2f;        // Sessiz: oyuncunun arkasında bu kadar uzakta durur
    public float hideBoundaryDistance = 1.2f;   // saklanma noktası engelin kenarından bu kadar arkada
    public float switchMargin = 2f;             // yeni engel en az bu kadar yakın değilse işaret ettiği engeli değiştirmez
    public float stealthSpeed = 3f;
    public float hideSpeed = 5f;
    public float stealthHeight = 1.6f;          // Sessiz'deki uçuş yüksekliği
    public float markHeight = 1.2f;             // saklanma noktasını işaret ederken yükseklik
    public float climbSpeed = 2f;               // yükseklik değişim hızı (m/sn)

    [Header("Yönlendirme (kaçak odası)")]
    public Runaway runaway;                     // odası aynı nesnedeki RunawayCatch.roomIndex'ten okunur
    public float interceptLead = 3f;            // kesme noktası: kaçağın kaçış yönünde bu kadar önü (m)
    public float sideOffset = 2.5f;             // dron kesme noktasının bu kadar yanında durur (m)
    public float herdHeight = 3.2f;             // yönlendirirken uçuş yüksekliği
    public float herdSpeed = 6f;
    public float minEscapeSpeed = 1f;           // kaçak bundan yavaşsa kaçış yönü güncellenmez (titreme payı)
    public float escapeSmoothing = 3f;          // kaçış yönü bu hızla yeni yöne döner (büyük = çabuk)
    public float sideSwitchMargin = 1f;         // oyuncu kaçış çizgisinin öbür yanına bu kadar geçmeden dron yan değiştirmez
    public string herdLabel = "Yönlendir";      // F1 durum yazısı

    [Header("Engelden kaçınma")]
    public float feelerLength = 2f;
    public float feelerAngle = 35f;
    public LayerMask obstacleMask = ~0;         // hem bıyıklar hem oyuncuyu görme ışını için

    [Header("Kuvvet ağırlıkları")]
    public float arriveWeight = 4f;             // Arrive "istenen hız − hız" verir; ağırlık ne kadar sıkı izleyeceğidir
    public float avoidanceWeight = 8f;

    public Mode CurrentMode { get; private set; }
    public Vector3 Target { get; private set; }  // Arrive'ın gittiği nokta (hata ayıklama çizgisi)
    public int WaypointIndex { get; private set; }
    public int WaypointCount => waypoints.Count;
    public float PlayerDistance { get; private set; }
    public bool SeesPlayer { get; private set; }
    public float GuardDistance { get; private set; } = float.PositiveInfinity;  // oyuncuya en yakın bekçi
    public bool PlayerHidden { get; private set; }
    public Collider HideCover { get; private set; }   // işaret ettiği saklanma engeli
    public Vector3 LineTarget { get; private set; }   // hedef çizgisinin gösterdiği nokta (Yonlendir'de kesme noktası)
    public float RunawayDistance { get; private set; } = float.PositiveInfinity;

    Vehicle vehicle;
    PlayerController playerController;
    Vehicle runawayVehicle;                      // kaçağın hızı buradan okunur
    int runawayRoom = -1;
    Vector3 escapeDirection;                     // yumuşatılmış kaçış yönü (sıfır = henüz yok)
    float herdSide = 1f;                         // dron kaçış çizgisinin hangi yanında (+1 / -1)
    Runaway.Mode lastRunawayMode;
    readonly List<Vector3> waypoints = new List<Vector3>();
    Vector3 waitPoint;                           // beklemeye geçtiği yer
    Vector3 lastSeenPlayer;                      // oyuncuyu en son gördüğü konum (uçuş yüksekliğinde)

    void Awake()
    {
        vehicle = GetComponent<Vehicle>();
        playerController = player.GetComponent<PlayerController>();
        if (runaway != null)
        {
            runawayVehicle = runaway.GetComponent<Vehicle>();
            runawayRoom = runaway.GetComponent<RunawayCatch>().roomIndex;
        }
    }

    void Start()
    {
        CheckpointManager.Instance.RoomChanged += OnRoomChanged;
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        OnRoomRestarted(CheckpointManager.Instance.CurrentRoom);   // ilk oda: oyuncunun yanına gel, rotayı yükle
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance == null) return;
        CheckpointManager.Instance.RoomChanged -= OnRoomChanged;
        CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    // ---- Rehberlik kancaları: başka scriptler de çağırabilir ----

    // Rotanın çocuklarını sırayla waypoint yapar ve rehberliğe başlar. null → takip.
    public void SetRoute(Transform route)
    {
        waypoints.Clear();
        if (route != null)
            foreach (Transform point in route) waypoints.Add(point.position);
        WaypointIndex = 0;
        SetMode(NormalMode());
    }

    // Tek bir hedef noktası göster (ör. kapı, reaktör)
    public void SetTarget(Vector3 point)
    {
        waypoints.Clear();
        waypoints.Add(point);
        WaypointIndex = 0;
        SetMode(Mode.Rehber);
    }

    // Rehberliği bırak, oyuncuyu takip et
    public void ClearRoute() => SetRoute(null);

    // Gizlilik bitince dönülecek durum: rota sürüyorsa Rehber, yoksa Takip
    Mode NormalMode() => WaypointIndex < waypoints.Count ? Mode.Rehber : Mode.Takip;

    // ---- Oda olayları ----

    void OnRoomChanged(int room) => SetRoute(RouteOf(room));

    // Oyuncu odanın başına ışınlandı: dron da yanına gelir, rota baştan başlar
    void OnRoomRestarted(int room)
    {
        // Rota varsa oyuncunun önüne (ilk rota noktası yönüne), yoksa arkasına gelir
        Transform route = RouteOf(room);
        Vector3 ahead = route != null && route.childCount > 0
            ? SteeringBehaviors.Flat(route.GetChild(0).position - player.position).normalized
            : -player.forward;
        Vector3 pos = player.position + ahead * followDistance;
        pos.y = flyHeight;
        vehicle.TeleportTo(pos, Quaternion.LookRotation(ahead));
        lastSeenPlayer = pos;
        HideCover = null;
        escapeDirection = Vector3.zero;
        SetRoute(route);
    }

    Transform RouteOf(int room) => roomRoutes != null && room < roomRoutes.Length ? roomRoutes[room] : null;

    // ---- Algı + karar + hareket (Vehicle bu kuvveti aynı fizik adımında uygular) ----

    void FixedUpdate()
    {
        // Algı: oyuncu
        Vector3 fromPlayer = SteeringBehaviors.Flat(transform.position - player.position);
        PlayerDistance = fromPlayer.magnitude;
        // Uçuş yüksekliğinde oyuncuya ışın: yalnızca yüksek duvarlar keser (oyuncu bu yükseklikten kısadır)
        Vector3 playerAtHeight = new Vector3(player.position.x, transform.position.y, player.position.z);
        SeesPlayer = !Physics.Linecast(transform.position, playerAtHeight, obstacleMask, QueryTriggerInteraction.Ignore);
        if (SeesPlayer) lastSeenPlayer = playerAtHeight;

        // Algı: bekçi
        Guard guard = NearestGuard();
        PlayerHidden = guard != null && HiddenFrom(guard);
        bool sneaking = playerController.Mode == PlayerController.MoveMode.Sneak;

        // Algı: kaçak (yalnızca oyuncu onun odasındayken ve kaçak yakalanmamışken)
        bool herding = runaway != null && runaway.isActiveAndEnabled
                       && CheckpointManager.Instance.CurrentRoom == runawayRoom;
        RunawayDistance = herding ? SteeringBehaviors.Flat(runaway.transform.position - player.position).magnitude
                                  : float.PositiveInfinity;

        // Karar: kaçak odası > gizlilik (yalnızca odada bekçi varken) > rota/takip
        bool exposed = guard != null && !PlayerHidden;
        float dangerLimit = CurrentMode == Mode.Saklan ? dangerDistance + dangerExitMargin : dangerDistance;
        if (herding) SetModeIfNew(Mode.Yonlendir);
        else if (exposed && GuardDistance < dangerLimit) SetModeIfNew(Mode.Saklan);
        else if (exposed && (GuardDistance < cautionDistance || sneaking)) SetModeIfNew(Mode.Sessiz);
        else if (CurrentMode == Mode.Saklan || CurrentMode == Mode.Sessiz || CurrentMode == Mode.Yonlendir)
        {
            HideCover = null;
            SetMode(NormalMode());              // tehlike bitti, oyuncu saklandı ya da kaçak yakalandı
        }

        if (CurrentMode == Mode.Rehber && PlayerDistance > waitDistance) SetMode(Mode.Bekle);
        else if (CurrentMode == Mode.Bekle && PlayerDistance < resumeDistance) SetMode(Mode.Rehber);

        if (CurrentMode == Mode.Rehber && ReachedWaypoint())
        {
            WaypointIndex++;
            if (WaypointIndex >= waypoints.Count) SetMode(Mode.Takip);  // rota bitti
            else ShowMode();
        }

        // Hedef noktası, hız ve yükseklik
        float height = flyHeight;
        Vector3 lineTarget = Vector3.zero;
        bool hasLineTarget = false;
        if (CurrentMode == Mode.Yonlendir)
        {
            Target = HerdPoint(out lineTarget);
            hasLineTarget = true;
            vehicle.maxSpeed = herdSpeed;
            height = herdHeight;
            if (runaway.CurrentMode != lastRunawayMode) { lastRunawayMode = runaway.CurrentMode; ShowMode(); }
        }
        else if (CurrentMode == Mode.Saklan && ChooseHidingSpot(guard, out Vector3 spot))
        {
            Target = spot;                      // saklanma noktasının üstünde alçalıp işaret eder
            vehicle.maxSpeed = hideSpeed;
            height = markHeight;
        }
        else if (CurrentMode == Mode.Saklan || CurrentMode == Mode.Sessiz)
        {
            // Oyuncunun bekçiye göre arkası: bekçi → oyuncu yönünde, oyuncunun stealthDistance gerisi
            Vector3 awayFromGuard = SteeringBehaviors.Flat(player.position - guard.transform.position).normalized;
            Target = player.position + awayFromGuard * stealthDistance;
            vehicle.maxSpeed = stealthSpeed;
            height = stealthHeight;
        }
        else if (CurrentMode == Mode.Takip)
        {
            // Oyuncunun çevresinde, dronun bulunduğu taraftaki followDistance uzaklığındaki nokta:
            // oyuncunun üstüne ya da önüne kesmeden yanında kalır.
            if (SeesPlayer)
            {
                Vector3 side = PlayerDistance > 0.01f ? fromPlayer / PlayerDistance : -player.forward;
                Target = player.position + side * followDistance;
            }
            else Target = lastSeenPlayer;       // duvar arkasında: oyuncuyu son gördüğü yere git, köşeden yine görür
            vehicle.maxSpeed = followSpeed;
        }
        else if (CurrentMode == Mode.Rehber)
        {
            Target = waypoints[WaypointIndex];
            vehicle.maxSpeed = guideSpeed;
        }
        else Target = waitPoint;                // Bekle: olduğu yerde yavaşlayıp durur
        LineTarget = hasLineTarget ? lineTarget : Target;

        // Hareket
        Vector3 arrive = SteeringBehaviors.Arrive(vehicle, Target, arriveSlowingRadius);
        Vector3 avoid = SteeringBehaviors.ObstacleAvoidance(vehicle, feelerLength, feelerAngle, obstacleMask);
        vehicle.Force = arrive * arriveWeight + avoid * avoidanceWeight;

        // Yükseklik: Vehicle yalnızca yatayda hareket ettirir, dikeyi burada yumuşakça değiştiririz
        Vector3 pos = transform.position;
        pos.y = Mathf.MoveTowards(pos.y, height, climbSpeed * Time.fixedDeltaTime);
        transform.position = pos;
    }

    // Yönlendirme noktası. intercept: kaçağın kaçış yönünde interceptLead kadar önü (kesme noktası).
    // Dron bu noktanın, kaçış yönüne dik olarak oyuncunun OLMADIĞI yanında durur: oyuncunun yolunu kesmez.
    Vector3 HerdPoint(out Vector3 intercept)
    {
        Vector3 runawayPos = SteeringBehaviors.Flat(runaway.transform.position);
        Vector3 velocity = SteeringBehaviors.Flat(runawayVehicle.Velocity);

        // Kaçış yönü: ilk anda oyuncudan uzağa; sonra yalnızca kaçak yeterince hızlıyken, yumuşakça güncellenir
        if (escapeDirection == Vector3.zero)
            escapeDirection = SteeringBehaviors.Flat(runawayPos - player.position).normalized;
        if (velocity.magnitude > minEscapeSpeed)
            escapeDirection = Vector3.Slerp(escapeDirection, velocity.normalized,
                                            escapeSmoothing * Time.fixedDeltaTime).normalized;

        // Kesme noktası kaçağın bölgesinin dışına (duvara) düşmesin
        intercept = runawayPos + escapeDirection * interceptLead;
        intercept.x = Mathf.Clamp(intercept.x, runaway.areaCenter.x - runaway.areaHalfSize.x, runaway.areaCenter.x + runaway.areaHalfSize.x);
        intercept.z = Mathf.Clamp(intercept.z, runaway.areaCenter.z - runaway.areaHalfSize.y, runaway.areaCenter.z + runaway.areaHalfSize.y);

        // Yan seçimi: oyuncu çizginin bir yanına sideSwitchMargin kadar geçince dron öbür yana geçer
        Vector3 perpendicular = new Vector3(-escapeDirection.z, 0f, escapeDirection.x);
        float playerSide = Vector3.Dot(SteeringBehaviors.Flat(player.position) - runawayPos, perpendicular);
        if (playerSide > sideSwitchMargin) herdSide = -1f;
        else if (playerSide < -sideSwitchMargin) herdSide = 1f;

        return intercept + perpendicular * herdSide * sideOffset;
    }

    // Oyuncunun odasındaki, oyuncuya en yakın bekçi (yoksa null)
    Guard NearestGuard()
    {
        Guard nearest = null;
        GuardDistance = float.PositiveInfinity;
        if (guards == null) return null;
        int room = CheckpointManager.Instance.CurrentRoom;
        foreach (Guard g in guards)
        {
            if (g == null || g.roomIndex != room) continue;
            float d = SteeringBehaviors.Flat(g.transform.position - player.position).magnitude;
            if (d < GuardDistance) { GuardDistance = d; nearest = g; }
        }
        return nearest;
    }

    // Bekçinin gözünden oyuncuya ışın bir saklanma engeline çarpıyorsa oyuncu saklıdır (Vision'daki görüş hattı gibi)
    bool HiddenFrom(Guard g)
    {
        Vector3 eye = g.transform.position + Vector3.up * g.Vision.eyeHeight;
        if (!Physics.Linecast(eye, player.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return false;
        return System.Array.IndexOf(hidingSpots, hit.collider) >= 0;
    }

    // Bekçiye göre engelin arkasındaki noktalardan oyuncuya en yakın olanı (Hide'daki gibi).
    // Bekçinin oyuncudan daha yakın olduğu noktalar elenir; işaret edilen engel switchMargin kadar avantajlıdır.
    bool ChooseHidingSpot(Guard guard, out Vector3 spot)
    {
        spot = Vector3.zero;
        Collider best = null;
        float bestScore = float.PositiveInfinity;
        if (hidingSpots == null) return false;
        foreach (Collider c in hidingSpots)
        {
            if (c == null) continue;
            Vector3 s = SteeringBehaviors.HidingSpot(c, guard.transform.position, hideBoundaryDistance);
            float playerToSpot = SteeringBehaviors.Flat(s - player.position).magnitude;
            float guardToSpot = SteeringBehaviors.Flat(s - guard.transform.position).magnitude;
            if (guardToSpot < playerToSpot) continue;
            float score = c == HideCover ? playerToSpot - switchMargin : playerToSpot;
            if (score < bestScore) { bestScore = score; best = c; spot = s; }
        }
        if (best != HideCover) { HideCover = best; ShowMode(); }
        return best != null;
    }

    bool ReachedWaypoint() =>
        SteeringBehaviors.Flat(waypoints[WaypointIndex] - transform.position).magnitude < waypointRadius;

    void SetModeIfNew(Mode mode)
    {
        if (CurrentMode != mode) SetMode(mode);
    }

    void SetMode(Mode mode)
    {
        if (mode == Mode.Bekle) waitPoint = transform.position;
        CurrentMode = mode;
        ShowMode();
    }

    void ShowMode()
    {
        if (label == null) return;
        if (CurrentMode == Mode.Takip) label.Show("Takip", Color.cyan);
        else if (CurrentMode == Mode.Rehber) label.Show($"Rehber {WaypointIndex + 1}/{waypoints.Count}", Color.green);
        else if (CurrentMode == Mode.Bekle) label.Show("Bekle", Color.yellow);
        else if (CurrentMode == Mode.Sessiz) label.Show("Sessiz", new Color(0.7f, 0.5f, 1f));
        else if (CurrentMode == Mode.Yonlendir) label.Show($"{herdLabel}: {runaway.CurrentMode}", new Color(1f, 0.85f, 0.2f));
        else label.Show(HideCover != null ? $"Saklan → {HideCover.name}" : "Saklan", new Color(1f, 0.5f, 0.1f));
    }

    // F1: sol altta dronun durumu
    void OnGUI()
    {
        if (!DebugView.Visible) return;
        string route = waypoints.Count > 0 ? $"{Mathf.Min(WaypointIndex + 1, waypoints.Count)}/{waypoints.Count}" : "yok";
        string guard = float.IsPositiveInfinity(GuardDistance) ? "odada yok" : $"{GuardDistance:0.0} m (sessiz < {cautionDistance:0.#}, saklan < {dangerDistance:0.#})";
        string runawayInfo = float.IsPositiveInfinity(RunawayDistance) ? ""
            : $"\nKaçak: {RunawayDistance:0.0} m, hız {runawayVehicle.Velocity.magnitude:0.0}, durum {runaway.CurrentMode}  |  kesme noktası ({LineTarget.x:0.0}, {LineTarget.z:0.0})";
        GUI.Label(new Rect(20, Screen.height - 110, 620, 100),
                  $"Dron: {CurrentMode}  |  rota noktası: {route}  |  oyuncuyu görüyor: {(SeesPlayer ? "evet" : "hayır")}\n" +
                  $"Oyuncuya uzaklık: {PlayerDistance:0.0} m (bekle > {waitDistance:0.#}, devam < {resumeDistance:0.#})  |  hız: {vehicle.Velocity.magnitude:0.0}\n" +
                  $"En yakın bekçi: {guard}  |  oyuncu saklı: {(PlayerHidden ? "evet" : "hayır")}" + runawayInfo);
    }

    // Scene görünümünde rotaları ve mesafe halkalarını çiz
    void OnDrawGizmosSelected()
    {
        if (roomRoutes != null)
        {
            Gizmos.color = Color.green;
            foreach (Transform route in roomRoutes)
            {
                if (route == null) continue;
                for (int i = 0; i < route.childCount; i++)
                {
                    Gizmos.DrawWireSphere(route.GetChild(i).position, waypointRadius);
                    if (i > 0) Gizmos.DrawLine(route.GetChild(i - 1).position, route.GetChild(i).position);
                }
            }
        }
        if (player == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, waitDistance);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, resumeDistance);
    }
}
