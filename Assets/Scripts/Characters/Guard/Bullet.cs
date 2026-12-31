using UnityEngine;

// Bekçinin mermisi: düz gider, oyuncuya çarparsa canını azaltır, duvara ya da sipere çarparsa yok olur.
// Hızlı olduğu için çarpışmaya değil, her karede gideceği yola atılan ışına bakar (arada engel atlamaz).
public class Bullet : MonoBehaviour
{
    const float Size = 0.25f;               // m
    const float LifeTime = 3f;              // sn
    const float TrailTime = 0.12f;          // arkasındaki izin süresi (sn)
    const float HitShake = 0.2f;            // oyuncuya çarpınca kamera sarsıntısı (m)
    const string BulletMaterial = "Effects/BulletGlow";

    Transform shooter;
    Vector3 velocity;
    int damage;

    public static void Fire(Transform shooter, Vector3 from, Vector3 target, float speed, int damage)
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Bullet";
        body.GetComponent<Collider>().enabled = false;      // görüş ışınlarını kesmesin
        Material glow = Resources.Load<Material>(BulletMaterial);
        body.GetComponent<Renderer>().sharedMaterial = glow;
        AddTrail(body, glow);
        body.transform.position = from;
        body.transform.localScale = Vector3.one * Size;

        Bullet bullet = body.AddComponent<Bullet>();
        bullet.shooter = shooter;
        bullet.velocity = (target - from).normalized * speed;
        bullet.damage = damage;
        Destroy(body, LifeTime);
    }

    static void AddTrail(GameObject body, Material glow)
    {
        TrailRenderer trail = body.AddComponent<TrailRenderer>();
        trail.sharedMaterial = glow;
        trail.time = TrailTime;
        trail.startWidth = Size * 0.7f;
        trail.endWidth = 0f;
    }

    void Start() => CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update()
    {
        Vector3 step = velocity * Time.deltaTime;
        if (Physics.Raycast(transform.position, step.normalized, out RaycastHit hit, step.magnitude,
                            ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(shooter))
        {
            PlayerHealth health = hit.collider.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                health.Damage(damage);
                CameraFollow.Shake(HitShake);
            }
            Effects.Play("Impact", hit.point, hit.normal);
            Destroy(gameObject);
            return;
        }
        transform.position += step;
    }

    // Oda sıfırlandı: havadaki mermiler de kalkar
    void OnRoomRestarted(int room) => Destroy(gameObject);
}
