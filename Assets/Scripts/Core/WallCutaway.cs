using UnityEngine;

// Oyuncuyla kamera arasına giren duvarın görünen kısmı zemine iner, arkası açılınca geri çıkar.
// Yalnızca görüntü iner: çarpıştırıcı yerinde kaldığı için hareket, görüş ışınları ve NavMesh değişmez.
public class WallCutaway : MonoBehaviour
{
    public Collider wall;
    public Transform visual;
    public float drop = 2.6f;               // inme miktarı (m)
    public float speed = 9f;                // m/sn
    public float feetHeight = 0.2f;         // oyuncunun bu yüksekliği görünmeli (m)

    float lowered;
    Vector3 rest;

    void Awake() => rest = visual.position;

    void LateUpdate()
    {
        Vector3 player = CheckpointManager.Instance.player.transform.position;
        player.y = feetHeight;
        Vector3 toCamera = Camera.main.transform.position - player;
        bool hides = wall.Raycast(new Ray(player, toCamera.normalized), out _, toCamera.magnitude);
        lowered = Mathf.MoveTowards(lowered, hides ? drop : 0f, speed * Time.deltaTime);
        visual.position = rest + Vector3.down * lowered;
    }
}
