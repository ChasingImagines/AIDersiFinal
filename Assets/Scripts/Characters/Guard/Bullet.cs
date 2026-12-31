using UnityEngine;

// Bekçinin mermisi: düz gider, oyuncuya çarparsa canını azaltır, duvara ya da sipere çarparsa yok olur.
// Hızlı olduğu için çarpışmaya değil, her karede gideceği yola atılan ışına bakar (arada engel atlamaz).
public class Bullet : MonoBehaviour
{
    const float Size = 0.25f;               // m
    const float LifeTime = 3f;              // sn

    Transform shooter;
    Vector3 velocity;
    int damage;

    public static void Fire(Transform shooter, Vector3 from, Vector3 target, float speed, int damage)
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Bullet";
        body.GetComponent<Collider>().enabled = false;      // görüş ışınlarını kesmesin
        body.GetComponent<Renderer>().material.color = Color.red;
        body.transform.position = from;
        body.transform.localScale = Vector3.one * Size;

        Bullet bullet = body.AddComponent<Bullet>();
        bullet.shooter = shooter;
        bullet.velocity = (target - from).normalized * speed;
        bullet.damage = damage;
        Destroy(body, LifeTime);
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
            if (health != null) health.Damage(damage);
            Destroy(gameObject);
            return;
        }
        transform.position += step;
    }

    // Oda sıfırlandı: havadaki mermiler de kalkar
    void OnRoomRestarted(int room) => Destroy(gameObject);
}
