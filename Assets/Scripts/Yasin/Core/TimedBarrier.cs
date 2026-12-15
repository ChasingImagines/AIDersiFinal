using UnityEngine;
using UnityEngine.AI;

// Belirli aralıklarla açılıp kapanan bariyer (Oda 1). Kapalıyken NavMeshObstacle yolu oyar;
// açılınca rota yeniden hesaplanır. Geçiş anını oyuncu seçer.
public class TimedBarrier : MonoBehaviour
{
    public float closedSeconds = 3f;
    public float openSeconds = 2f;
    public NavMeshObstacle obstacle;
    public Collider blocker;
    public Renderer visual;
    public Color closedColor = Color.red;
    public Color openColor = Color.green;

    public bool IsClosed { get; private set; }
    float timer;

    void Start() => Set(true);

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= (IsClosed ? closedSeconds : openSeconds)) Set(!IsClosed);
    }

    void Set(bool closed)
    {
        IsClosed = closed;
        timer = 0f;
        obstacle.enabled = closed;
        blocker.enabled = closed;
        visual.material.color = closed ? closedColor : openColor;
    }
}
