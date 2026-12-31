using UnityEngine;

// Duvarda gezen lazer (Oda 3). Başlık iki uç arasında gidip gelir; ışın baktığı yönde (forward) dümdüz çıkar.
// Döngüsü: kapalı → uyarı (ince çizgi, hasar yok) → açık (kalın ışın, değen oyuncuya hasar).
// Işını duvar, sütun ve kutular keser: arkasındaki oyuncu güvendedir. NPC'ler ışını kesmez ve etkilenmez.
public class SweepingLaser : MonoBehaviour
{
    public enum Phase { Off, Warning, On }

    public int roomIndex = 2;                   // Oda 3 (sayım 0'dan başlar)

    [Header("Gezinme")]
    public float travel = 26f;                  // başlangıç noktasından sağa doğru gittiği yol (m)
    public float speed = 3.5f;                  // m/sn: oyuncunun yürüyüşünden yavaş, kaçılabilir

    [Header("Zamanlama (sn)")]
    public float offTime = 2.5f;
    public float warningTime = 0.8f;
    public float onTime = 3f;

    [Header("Işın")]
    public int damage = 20;
    public float damageInterval = 0.5f;         // ışında kalan oyuncu bu aralıkla hasar alır (sn)
    public float hitRadius = 0.5f;              // oyuncunun ekseni ışına bu kadar yakınsa temas sayılır (m)
    public float maxLength = 40f;               // m
    public float warningWidth = 0.04f;
    public float beamWidth = 0.25f;
    public LayerMask obstacleMask = ~0;
    public Transform beam;                      // ışının silindiri (Unity silindiri 2 m boyundadır)

    public Phase Current { get; private set; }

    Vector3 start;
    float clock;                                // döngü ve gezinme aynı saati kullanır
    float damageTimer;

    void Start()
    {
        start = transform.position;
        CheckpointManager.Instance.RoomChanged += OnRoom;
        CheckpointManager.Instance.RoomRestarted += OnRoom;
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance == null) return;
        CheckpointManager.Instance.RoomChanged -= OnRoom;
        CheckpointManager.Instance.RoomRestarted -= OnRoom;
    }

    // Odaya girince ve oda sıfırlanınca lazer baştan, kapalı olarak başlar
    void OnRoom(int room)
    {
        if (room == roomIndex) clock = 0f;
    }

    void Update()
    {
        clock += Time.deltaTime;
        damageTimer -= Time.deltaTime;
        transform.position = start + transform.right * Mathf.PingPong(clock * speed, travel);
        Current = PhaseAt(Mathf.Repeat(clock, offTime + warningTime + onTime));

        float length = BeamLength();
        DrawBeam(length);
        if (Current != Phase.On || damageTimer > 0f || !TouchesPlayer(length)) return;
        damageTimer = damageInterval;
        CheckpointManager.Instance.health.Damage(damage);
    }

    Phase PhaseAt(float t) => t < offTime ? Phase.Off : t < offTime + warningTime ? Phase.Warning : Phase.On;

    // Işın ilk katı engelde biter; karakterlerden (CharacterController) geçer
    float BeamLength()
    {
        float length = maxLength;
        foreach (RaycastHit hit in Physics.RaycastAll(transform.position, transform.forward, maxLength,
                                                      obstacleMask, QueryTriggerInteraction.Ignore))
            if (!(hit.collider is CharacterController)) length = Mathf.Min(length, hit.distance);
        return length;
    }

    // Oyuncunun yeri ışın yönüne izdüşürülür: ileri = ışın boyunca uzaklık, yan = ışına dik uzaklık
    bool TouchesPlayer(float length)
    {
        Vector3 toPlayer = SteeringBehaviors.Flat(CheckpointManager.Instance.health.transform.position - transform.position);
        float along = Vector3.Dot(toPlayer, transform.forward);
        float side = Mathf.Abs(Vector3.Dot(toPlayer, transform.right));
        return side <= hitRadius && along >= 0f && along <= length;
    }

    void DrawBeam(float length)
    {
        beam.gameObject.SetActive(Current != Phase.Off);
        float width = Current == Phase.On ? beamWidth : warningWidth;
        beam.localPosition = Vector3.forward * (length / 2f);
        beam.localScale = new Vector3(width, length / 2f, width);
    }

    void OnDrawGizmos()
    {
        Vector3 from = Application.isPlaying ? start : transform.position;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(from, from + transform.right * travel);
        Gizmos.DrawRay(transform.position, transform.forward * 5f);
    }
}
