using UnityEngine;

// Kaçak deney yaratığı (Oda 3). Hafta 10'daki Runaway'in üzerine Hide ve engelden kaçınma eklendi.
// Algı:    oyuncuya uzaklık (vektör uzunluğu) ve oyuncunun hızı (CharacterController.velocity).
// Karar:   birkaç if, öncelik sırasıyla: Bölgeye dön > Kaç (Evade) > Saklan (Hide) > Dolaş (Wander).
// Hareket: Vehicle + SteeringBehaviors. Seçilen davranış ile engelden kaçınma ağırlıklı toplanır.
[RequireComponent(typeof(Vehicle))]
public class Runaway : MonoBehaviour
{
    public enum Mode { Dolas, BolgeyeDon, Saklan, Kac }

    public Transform player;
    public StateLabel label;                    // F1 ile görünen durum yazısı (boş bırakılabilir)

    public RunawayRole helper;                  // dron yolunu kapatıyorsa ondan da kaçınır (boş bırakılabilir)

    [Header("Karar mesafeleri (m)")]
    public float panicDistance = 4f;            // oyuncu bundan yakınsa Evade
    public float hideDistance = 9f;             // oyuncu bundan yakınsa Hide

    [Header("Bölge (dışına çıkarsa merkeze döner)")]
    public Vector3 areaCenter = new Vector3(72f, 0f, 0f);
    public Vector2 areaHalfSize = new Vector2(12f, 12f);    // x ve z yönünde yarı genişlik

    [Header("Wander")]
    public float wanderRadius = 1.2f;
    public float wanderDistance = 2f;
    public float wanderJitter = 40f;

    [Header("Hide")]
    public Collider[] hidingObstacles;          // sütunlar ve kutular
    public float distanceFromBoundary = 1.5f;   // engelin kenarından ne kadar arkada durur (m)
    public float arriveSlowingRadius = 2f;      // saklanma noktasına yaklaşırken yavaşlama yarıçapı (m)
    public float switchMargin = 2f;             // yeni engel en az bu kadar yakın değilse engel değiştirmez (m)
    public float hideHoldTime = 3f;             // oyuncu uzaklaştıktan sonra bu kadar süre saklı kalır (sn)

    [Header("Engelden kaçınma")]
    public float feelerLength = 2.5f;           // tam hızdaki bıyık uzunluğu (m)
    public float feelerAngle = 35f;             // yan bıyıkların açısı (derece)
    public LayerMask obstacleMask = ~0;

    [Header("Kuvvet ağırlıkları")]
    public float behaviourWeight = 1f;
    public float avoidanceWeight = 3f;
    public float helperWeight = 1f;             // yolunu kapatan drondan kaçınma

    public Mode CurrentMode { get; private set; }
    public Vector3 Target { get; private set; }  // davranışın yöneldiği nokta (hata ayıklama çizgisi)

    Vehicle vehicle;
    CharacterController playerBody;              // oyuncunun hızını buradan okuruz
    Vector3 wanderTarget;
    Collider hideObstacle;                       // şu an arkasına saklandığı engel
    float lastThreatTime;                        // oyuncu en son ne zaman hideDistance içindeydi (bellek)

    void Awake()
    {
        vehicle = GetComponent<Vehicle>();
        playerBody = player.GetComponent<CharacterController>();
    }

    void OnEnable()
    {
        wanderTarget = Vector3.forward * wanderRadius;
        hideObstacle = null;
        lastThreatTime = float.NegativeInfinity;
    }

    // Start'ta: alt nesnedeki StateLabel'ın Awake'i bu noktada çalışmış olur
    void Start() => SetMode(Mode.Dolas, true);

    // Vehicle kuvveti FixedUpdate'te uygular; kuvveti de aynı adımda veriyoruz
    void FixedUpdate()
    {
        // Algı
        Vector3 toPlayer = SteeringBehaviors.Flat(player.position - transform.position);
        float playerDistance = toPlayer.magnitude;
        if (playerDistance < hideDistance) lastThreatTime = Time.time;
        bool threatRemembered = Time.time - lastThreatTime < hideHoldTime;     // oyuncu yakın ya da az önce yakındı

        // Karar ve hareket
        Vector3 behaviour;
        if (OutsideArea())
        {
            SetMode(Mode.BolgeyeDon);
            Target = areaCenter;
            behaviour = SteeringBehaviors.Seek(vehicle, areaCenter);
        }
        else if (playerDistance < panicDistance)
        {
            SetMode(Mode.Kac);
            Target = SteeringBehaviors.PredictPosition(vehicle, player.position, playerBody.velocity);
            behaviour = SteeringBehaviors.Evade(vehicle, player.position, playerBody.velocity, panicDistance);
        }
        else if (threatRemembered && hidingObstacles.Length > 0)
        {
            SetMode(Mode.Saklan);
            behaviour = SteeringBehaviors.Hide(vehicle, player.position, hidingObstacles, distanceFromBoundary,
                                               arriveSlowingRadius, switchMargin, ref hideObstacle, out Vector3 spot);
            Target = spot;
        }
        else
        {
            hideObstacle = null;
            SetMode(Mode.Dolas);
            behaviour = SteeringBehaviors.Wander(vehicle, ref wanderTarget, wanderRadius, wanderDistance, wanderJitter);
            Target = transform.position + behaviour;
        }

        Vector3 avoidance = SteeringBehaviors.ObstacleAvoidance(vehicle, feelerLength, feelerAngle, obstacleMask);
        vehicle.Force = behaviour * behaviourWeight + avoidance * avoidanceWeight + AvoidHelper() * helperWeight;
    }

    // Dron yolunu kapatıyor ve yakındaysa ondan uzağa kuvvet (Flee)
    Vector3 AvoidHelper()
    {
        if (helper == null || !helper.Blocking) return Vector3.zero;
        Vector3 threat = helper.transform.position;
        bool near = SteeringBehaviors.Flat(threat - transform.position).magnitude < helper.blockRadius;
        return near ? SteeringBehaviors.Flee(vehicle, threat) : Vector3.zero;
    }

    bool OutsideArea()
    {
        Vector3 d = transform.position - areaCenter;
        return Mathf.Abs(d.x) > areaHalfSize.x || Mathf.Abs(d.z) > areaHalfSize.y;
    }

    // Durum değişince başının üstündeki yazıyı günceller
    void SetMode(Mode next, bool force = false)
    {
        if (next == CurrentMode && !force) return;
        CurrentMode = next;
        if (label == null) return;
        switch (next)
        {
            case Mode.Dolas: label.Show("Dolaş", Color.white); break;
            case Mode.BolgeyeDon: label.Show("Bölgeye dön", Color.cyan); break;
            case Mode.Saklan: label.Show("Saklan", Color.yellow); break;
            case Mode.Kac: label.Show("Kaç", Color.red); break;
        }
    }

    // Kaçak seçiliyken bölgeyi, mesafeleri, saklanma noktalarını ve bıyıkları çiz
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(areaCenter, new Vector3(areaHalfSize.x * 2f, 0.1f, areaHalfSize.y * 2f));
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, panicDistance);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, hideDistance);

        if (player != null && hidingObstacles != null)
        {
            foreach (Collider obstacle in hidingObstacles)
            {
                if (obstacle == null) continue;
                Gizmos.DrawSphere(SteeringBehaviors.HidingSpot(obstacle, player.position, distanceFromBoundary), 0.25f);
            }
        }

        Gizmos.color = Color.magenta;
        for (int i = -1; i <= 1; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * feelerAngle, 0f) * transform.forward;
            Gizmos.DrawLine(transform.position, transform.position + direction * feelerLength);
        }
    }
}
