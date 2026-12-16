using UnityEngine;

// Bekçinin devriye noktaları (Hafta 5, döngü modu). Son noktadan sonra ilkine döner.
public class PatrolRoute : MonoBehaviour
{
    public Transform[] points;
    int index;

    public Vector3 Current => points[index].position;
    public void Next() => index = (index + 1) % points.Length;
    public void Reset() => index = 0;

    // Scene görünümünde rotayı çiz
    void OnDrawGizmos()
    {
        if (points == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null) continue;
            Gizmos.DrawSphere(points[i].position, 0.3f);
            Transform next = points[(i + 1) % points.Length];
            if (next != null) Gizmos.DrawLine(points[i].position, next.position);
        }
    }
}
