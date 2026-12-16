using System.Collections.Generic;
using UnityEngine;

// Destek dronu (Aşama 3, Hafta 12): oyuncuya eşlik eder, rota varsa önden gider, oyuncu geride kalırsa bekler.
// Algı:    oyuncuya yatay uzaklık, oyuncuyu duvar arkasından görüp görmediği (son görülen konum),
//          sıradaki rota noktasına uzaklık.
// Karar:   birkaç if:  rota yok → Takip;  rota var → Rehber;  Rehber'de oyuncu çok geride → Bekle.
// Hareket: Vehicle + Arrive (hedefe yavaşlayarak varır) + engelden kaçınma, ağırlıklı toplam.
// Çarpıştırıcısı yoktur ve baş üstü yükseklikte uçar: oyuncuyu itemez, bekçilerin görüş ışınını kesmez.
[RequireComponent(typeof(Vehicle))]
public class SupportDrone : MonoBehaviour
{
    public enum Mode { Takip, Rehber, Bekle }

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

    Vehicle vehicle;
    readonly List<Vector3> waypoints = new List<Vector3>();
    Vector3 waitPoint;                           // beklemeye geçtiği yer
    Vector3 lastSeenPlayer;                      // oyuncuyu en son gördüğü konum (uçuş yüksekliğinde)

    void Awake() => vehicle = GetComponent<Vehicle>();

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
        SetMode(waypoints.Count > 0 ? Mode.Rehber : Mode.Takip);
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
        SetRoute(route);
    }

    Transform RouteOf(int room) => roomRoutes != null && room < roomRoutes.Length ? roomRoutes[room] : null;

    // ---- Algı + karar + hareket (Vehicle bu kuvveti aynı fizik adımında uygular) ----

    void FixedUpdate()
    {
        // Algı
        Vector3 fromPlayer = SteeringBehaviors.Flat(transform.position - player.position);
        PlayerDistance = fromPlayer.magnitude;
        // Uçuş yüksekliğinde oyuncuya ışın: yalnızca yüksek duvarlar keser (oyuncu bu yükseklikten kısadır)
        Vector3 playerAtHeight = new Vector3(player.position.x, transform.position.y, player.position.z);
        SeesPlayer = !Physics.Linecast(transform.position, playerAtHeight, obstacleMask, QueryTriggerInteraction.Ignore);
        if (SeesPlayer) lastSeenPlayer = playerAtHeight;

        // Karar
        if (CurrentMode == Mode.Rehber && PlayerDistance > waitDistance) SetMode(Mode.Bekle);
        else if (CurrentMode == Mode.Bekle && PlayerDistance < resumeDistance) SetMode(Mode.Rehber);

        if (CurrentMode == Mode.Rehber && ReachedWaypoint())
        {
            WaypointIndex++;
            if (WaypointIndex >= waypoints.Count) SetMode(Mode.Takip);  // rota bitti
            else ShowMode();
        }

        // Hedef noktası
        if (CurrentMode == Mode.Takip)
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

        // Hareket
        Vector3 arrive = SteeringBehaviors.Arrive(vehicle, Target, arriveSlowingRadius);
        Vector3 avoid = SteeringBehaviors.ObstacleAvoidance(vehicle, feelerLength, feelerAngle, obstacleMask);
        vehicle.Force = arrive * arriveWeight + avoid * avoidanceWeight;
    }

    bool ReachedWaypoint() =>
        SteeringBehaviors.Flat(waypoints[WaypointIndex] - transform.position).magnitude < waypointRadius;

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
        else label.Show("Bekle", Color.yellow);
    }

    // F1: sol altta dronun durumu
    void OnGUI()
    {
        if (!DebugView.Visible) return;
        string route = waypoints.Count > 0 ? $"{Mathf.Min(WaypointIndex + 1, waypoints.Count)}/{waypoints.Count}" : "yok";
        GUI.Label(new Rect(20, Screen.height - 70, 420, 60),
                  $"Dron: {CurrentMode}  |  rota noktası: {route}  |  oyuncuyu görüyor: {(SeesPlayer ? "evet" : "hayır")}\n" +
                  $"Oyuncuya uzaklık: {PlayerDistance:0.0} m (bekle > {waitDistance:0.#}, devam < {resumeDistance:0.#})  |  hız: {vehicle.Velocity.magnitude:0.0}");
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
