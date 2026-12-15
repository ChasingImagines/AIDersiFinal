using UnityEngine;
using UnityEngine.AI;

namespace AIDersiFinal.Core
{
    /// <summary>
    /// Belirli aralıklarla açılıp kapanan bariyer (Oda 1). Kapalıyken NavMeshObstacle yolu oyar,
    /// açıkken rota yeniden hesaplanır. Geçiş anını oyuncu seçer.
    /// </summary>
    public class TimedBarrier : MonoBehaviour
    {
        [SerializeField] float closedSeconds = 3f;
        [SerializeField] float openSeconds = 2f;
        [SerializeField] NavMeshObstacle obstacle;
        [SerializeField] Collider blocker;
        [SerializeField] Renderer visual;
        [SerializeField] Color closedColor = Color.red;
        [SerializeField] Color openColor = Color.green;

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
            if (obstacle) obstacle.enabled = closed;
            if (blocker) blocker.enabled = closed;
            if (visual) visual.material.color = closed ? closedColor : openColor;
        }
    }
}
