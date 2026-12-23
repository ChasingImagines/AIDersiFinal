using UnityEngine;
using UnityEngine.AI;

// Oyuncudan hedefe giden NavMesh yolu: ne kadar kaldığını ve yolun biraz ilerisindeki noktayı söyler.
public class PlayerPath
{
    public float Length { get; private set; }           // yolun uzunluğu (m)

    readonly NavMeshPath path = new NavMeshPath();
    Vector3 goal;

    public void Recalculate(Vector3 from, Vector3 to, float sampleRadius)
    {
        goal = to;
        DroneMotor.FindPath(from, to, sampleRadius, path);
        Length = 0f;
        Vector3[] c = path.corners;
        for (int i = 1; i < c.Length; i++) Length += Vector3.Distance(c[i - 1], c[i]);
    }

    // Yol boyunca distance kadar ilerideki nokta: köşeden köşeye yürür, mesafenin bittiği parçada durur
    public Vector3 PointAhead(float distance)
    {
        Vector3[] c = path.corners;
        for (int i = 1; i < c.Length; i++)
        {
            float length = Vector3.Distance(c[i - 1], c[i]);
            if (length >= distance) return Vector3.MoveTowards(c[i - 1], c[i], distance);
            distance -= length;
        }
        return c.Length > 0 ? c[c.Length - 1] : goal;
    }
}
