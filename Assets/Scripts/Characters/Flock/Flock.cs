using System.Collections.Generic;
using UnityEngine;

// Sürü (Oda 4). Bu bileşen yalnızca ajanları oluşturur, ortak ayarları tutar ve uzamsal ızgarayı günceller.
// Karar vermez: her ajan kendi kuvvetini kendi hesaplar (FlockAgent). Sürü davranışı ajanlardan ortaya çıkar.
// [DefaultExecutionOrder(-10)]: ızgara, ajanlar komşu aramadan önce aynı fizik adımında yenilenir.
[DefaultExecutionOrder(-10)]
public class Flock : MonoBehaviour
{
    [Header("Ajanlar")]
    public FlockAgent agentPrefab;
    public int agentCount = 12;                         // 10, 50, 100 ile performans ölçümü
    public float flyHeight = 1f;                        // ajanların yerden yüksekliği (m)
    public int roomIndex = 3;                           // Oda 4 (sayım 0'dan başlar)

    [Header("Bölge (ajanlar dışına çıkarsa merkeze döner)")]
    public Vector3 areaCenter = new Vector3(108f, 0f, 0f);
    public Vector2 areaHalfSize = new Vector2(12f, 12f);
    public Vector3 spawnCenter = new Vector3(103f, 0f, -4f);
    public Vector2 spawnHalfSize = new Vector2(7f, 7f);

    [Header("Komşu araması")]
    public bool usePartitioning = true;                 // kapalıysa her ajan tüm sürüyü tarar (karşılaştırma için)
    public float cellSize = 3f;                         // ızgara hücre boyu (m)
    public float neighborRadius = 6f;                   // komşu sayılma yarıçapı (m)

    [Header("Kuvvet ağırlıkları")]
    public float separationWeight = 1f;
    public float alignmentWeight = 1f;
    public float cohesionWeight = 2f;
    public float fleeWeight = 4f;
    public float wanderWeight = 0.3f;
    public float cruiseWeight = 1f;                     // gezinme hızını koruma
    public float containWeight = 3f;
    public float avoidanceWeight = 3f;

    [Header("Tehdit (oyuncu ve dron)")]
    public Transform[] threats;
    public float fleeRadius = 6f;                       // tehdit bundan yakınsa kaçar (m)
    public Transform helper;                            // dron: tehditlerden biri, ama daha az ürkütür
    public float helperFleeRadius = 4f;                 // drondan bu kadar yakında kaçar; büyürse alana girenleri de kovar (m)

    [Header("Şarj alanı")]
    public HerdZone zone;                               // sürü buraya kendiliğinden girmez, ancak oyuncu kovalayınca girer
    public float zoneMargin = 2f;                       // sürü sakinken alanın kenarına bu kadar yaklaşan ajan geri döner (m)
    public float zoneAvoidWeight = 2f;
    public float chaseMemory = 5f;                      // oyuncu kovalamayı bıraktıktan bu kadar sonra sürü sakinleşir (sn)

    [Header("Hareket")]
    public float cruiseSpeed = 1f;                      // tehdit yokken gezinme hızı (m/sn)
    public float wanderRadius = 1f;
    public float wanderDistance = 2f;
    public float wanderJitter = 20f;
    public float feelerLength = 2f;                     // tam hızdaki bıyık uzunluğu (m)
    public float feelerAngle = 35f;
    public LayerMask obstacleMask = ~0;

    [Header("Hata ayıklama (F1)")]
    public float frameTimeSmoothing = 0.05f;            // kare süresi ortalamasının yumuşatma katsayısı

    public List<FlockAgent> Agents { get; } = new List<FlockAgent>();

    SpatialGrid grid;
    float averageFrameMs;
    float lastChaseTime = float.NegativeInfinity;

    void Start()
    {
        grid = new SpatialGrid(cellSize);
        for (int i = 0; i < agentCount; i++)
        {
            FlockAgent agent = Instantiate(agentPrefab, RandomSpawnPoint(), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            agent.name = $"{agentPrefab.name}_{i}";
            agent.flock = this;
            Agents.Add(agent);
        }
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    // Her fizik adımında ızgarayı yeniden doldurur (ajanlar hareket ettiği için)
    void FixedUpdate()
    {
        if (!usePartitioning) return;
        grid.Clear();
        foreach (FlockAgent agent in Agents) grid.Add(agent.Vehicle);
    }

    // Komşu araması: ızgarayla ya da (karşılaştırma için) tüm sürüyü tarayarak
    public void FindNeighbors(Vehicle self, List<Vehicle> results)
    {
        results.Clear();
        if (usePartitioning)
        {
            grid.Query(self, neighborRadius, results);
            return;
        }
        float radiusSqr = neighborRadius * neighborRadius;
        foreach (FlockAgent agent in Agents)
        {
            Vehicle other = agent.Vehicle;
            if (other == self) continue;
            if (SteeringBehaviors.Flat(other.Position - self.Position).sqrMagnitude < radiusSqr) results.Add(other);
        }
    }

    public bool OutsideArea(Vector3 position)
    {
        Vector3 d = position - areaCenter;
        return Mathf.Abs(d.x) > areaHalfSize.x || Mathf.Abs(d.z) > areaHalfSize.y;
    }

    // Oyuncudan kaçan her ajan bunu çağırır: önde gidenler oyuncuya uzak olsa da sürü "kovalanıyor" sayılır
    public void ReportChase() => lastChaseTime = Time.time;
    bool Calm => Time.time - lastChaseTime > chaseMemory;

    // Sakin sürünün ajanı alanın kenarına geldi mi? (içeri güdülmüş ajan sayılmaz, yoksa geri çıkardı)
    public bool ShouldAvoidZone(Vector3 position) =>
        Calm && zone.Contains(position, zoneMargin) && !zone.Contains(position);

    Vector3 RandomSpawnPoint() => new Vector3(
        spawnCenter.x + Random.Range(-spawnHalfSize.x, spawnHalfSize.x),
        flyHeight,
        spawnCenter.z + Random.Range(-spawnHalfSize.y, spawnHalfSize.y));

    // Oda sıfırlanınca sürü yeniden dağıtılır
    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        lastChaseTime = float.NegativeInfinity;
        foreach (FlockAgent agent in Agents)
            agent.Vehicle.TeleportTo(RandomSpawnPoint(), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

    // F1 açıkken sağ üstte sürü bilgisi: ajan sayısı, komşu araması yöntemi, kare süresi (rapor ölçümü için)
    void Update()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        averageFrameMs = averageFrameMs <= 0f ? ms : Mathf.Lerp(averageFrameMs, ms, frameTimeSmoothing);
    }

    void OnGUI()
    {
        if (!DebugView.Visible) return;
        string method = usePartitioning ? $"ızgara ({cellSize:0.#} m)" : "tümünü tara";
        Ui.Begin();
        Ui.TextPanel(new Vector2(Ui.Width - Ui.Margin, Ui.Margin), new Vector2(1f, 0f),
                  $"Sürü: {Agents.Count} ajan, komşu araması: {method}\nKare süresi: {averageFrameMs:0.0} ms ({1000f / averageFrameMs:0} FPS)", 17, Color.white);
    }

    // Scene görünümünde bölgeyi, doğma alanını ve ızgarayı çiz
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(areaCenter + Vector3.up * flyHeight, new Vector3(areaHalfSize.x * 2f, 0.1f, areaHalfSize.y * 2f));
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(spawnCenter + Vector3.up * flyHeight, new Vector3(spawnHalfSize.x * 2f, 0.1f, spawnHalfSize.y * 2f));

        if (!usePartitioning || cellSize <= 0f) return;
        Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
        float minX = Mathf.Floor((areaCenter.x - areaHalfSize.x) / cellSize) * cellSize;
        float maxX = areaCenter.x + areaHalfSize.x;
        float minZ = Mathf.Floor((areaCenter.z - areaHalfSize.y) / cellSize) * cellSize;
        float maxZ = areaCenter.z + areaHalfSize.y;
        for (float x = minX; x <= maxX; x += cellSize)
            Gizmos.DrawLine(new Vector3(x, flyHeight, minZ), new Vector3(x, flyHeight, maxZ));
        for (float z = minZ; z <= maxZ; z += cellSize)
            Gizmos.DrawLine(new Vector3(minX, flyHeight, z), new Vector3(maxX, flyHeight, z));
    }
}
