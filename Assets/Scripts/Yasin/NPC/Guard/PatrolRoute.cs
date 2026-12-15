using UnityEngine;

namespace AIDersiFinal.NPC.Guard
{
    /// <summary>Bekçinin devriye noktaları. Sırayla döner.</summary>
    public class PatrolRoute : MonoBehaviour
    {
        [SerializeField] Transform[] points;
        int index;

        public bool HasPoints => points != null && points.Length > 0;
        public Vector3 Current => points[index].position;
        public void Next() => index = (index + 1) % points.Length;
        public void Reset() => index = 0;

        void OnDrawGizmos()
        {
            if (!HasPoints) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                Gizmos.DrawSphere(points[i].position, 0.3f);
                var next = points[(i + 1) % points.Length];
                if (next != null) Gizmos.DrawLine(points[i].position, next.position);
            }
        }
    }
}
