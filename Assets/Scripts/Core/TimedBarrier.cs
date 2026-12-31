using UnityEngine;
using UnityEngine.AI;

// Pres gibi çalışan zamanlı bariyer (Oda 1). Döngüsü: yukarıda bekler → uyarı (titrer) → hızla iner → yerde bekler → yavaşça kalkar.
// İnerken altında kalan oyuncu ezilir. Aşağıdayken NavMeshObstacle yolu oyar; kalkınca rota yeniden hesaplanır.
public class TimedBarrier : MonoBehaviour
{
    public enum Phase { Up, Warning, Falling, Down, Rising }

    [Header("Zamanlama ve hız")]
    public float openSeconds = 2f;              // yukarıda bekleme (sn)
    public float warningSeconds = 0.6f;         // inmeden önceki uyarı (sn)
    public float closedSeconds = 1.5f;          // yerde bekleme (sn)
    public float fallSpeed = 14f;               // m/sn
    public float riseSpeed = 3f;                // m/sn

    [Header("Pres")]
    public float raiseHeight = 2.8f;            // yukarıdayken yerden yüksekliği (m)
    public float passHeight = 2.2f;             // altı bundan yüksekse oyuncu geçebilir (m)
    public float crushMargin = 0.2f;            // oyuncunun ekseni kenara bu kadar yakınsa da ezilir (m)
    public float shakeAmount = 0.05f;           // uyarıdaki titreme (m)

    public float landShake = 0.25f;             // yere vurunca kamera sarsıntısı (m)
    public float shakeRange = 14f;              // sarsıntının hissedildiği uzaklık (m)

    public NavMeshObstacle obstacle;
    public Collider blocker;
    public Renderer visual;                     // presin kapladığı alan buradan ölçülür
    public Renderer lamp;                       // duruma göre renk değiştiren ışıklar
    public Color closedColor = Color.red;
    public Color warningColor = new Color(1f, 0.5f, 0f);
    public Color openColor = Color.green;

    public Phase Current { get; private set; }
    public bool IsClosed { get; private set; }  // yolu kapatıyor mu

    Vector3 groundPosition;                     // presin yere inmiş konumu
    float lift;                                 // altının yerden yüksekliği (m)
    float timer;

    void Start()
    {
        groundPosition = transform.position;
        lift = raiseHeight;
        Enter(Phase.Up);
    }

    void Update()
    {
        timer += Time.deltaTime;
        switch (Current)
        {
            case Phase.Up: if (timer >= openSeconds) Enter(Phase.Warning); break;
            case Phase.Warning: if (timer >= warningSeconds) Enter(Phase.Falling); break;
            case Phase.Falling:
                lift = Mathf.MoveTowards(lift, 0f, fallSpeed * Time.deltaTime);
                if (lift < passHeight && PlayerUnder()) Crush();
                if (lift == 0f) Land();
                break;
            case Phase.Down: if (timer >= closedSeconds) Enter(Phase.Rising); break;
            case Phase.Rising:
                lift = Mathf.MoveTowards(lift, raiseHeight, riseSpeed * Time.deltaTime);
                if (lift == raiseHeight) Enter(Phase.Up);
                break;
        }

        SetClosed(Current == Phase.Down || (Current == Phase.Rising && lift < passHeight));
        float shake = Current == Phase.Warning ? Random.Range(-shakeAmount, shakeAmount) : 0f;
        transform.position = groundPosition + Vector3.up * (lift + shake);
    }

    void Enter(Phase next)
    {
        Current = next;
        timer = 0f;
        lamp.material.color = next == Phase.Up ? openColor : next == Phase.Warning ? warningColor : closedColor;
    }

    void SetClosed(bool closed)
    {
        IsClosed = closed;
        obstacle.enabled = closed;
        blocker.enabled = closed;               // inerken kapalı: oyuncuyu kenara itmez, ezer
    }

    bool PlayerUnder()
    {
        Bounds b = visual.bounds;
        Vector3 d = CheckpointManager.Instance.health.transform.position - b.center;
        return Mathf.Abs(d.x) <= b.extents.x + crushMargin && Mathf.Abs(d.z) <= b.extents.z + crushMargin;
    }

    void Land()
    {
        Enter(Phase.Down);
        Effects.Play("PressDust", groundPosition);
        Vector3 toPlayer = CheckpointManager.Instance.health.transform.position - groundPosition;
        if (toPlayer.magnitude < shakeRange) CameraFollow.Shake(landShake);
    }

    // Canın tamamı gider: oda baştan başlar
    void Crush()
    {
        PlayerHealth health = CheckpointManager.Instance.health;
        health.Damage(health.maxHealth);
    }
}
