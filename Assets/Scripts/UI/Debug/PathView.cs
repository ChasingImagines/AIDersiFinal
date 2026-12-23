using UnityEngine;
using UnityEngine.AI;

// Üst nesnenin (NavMeshAgent ya da dronun DroneMotor'u) izlediği yolu çizer. Yalnızca F1 açıkken görünür.
[RequireComponent(typeof(LineRenderer))]
public class PathView : MonoBehaviour
{
    public Material lineMaterial;
    public float width = 0.08f;
    public Color color = Color.cyan;

    LineRenderer line;
    NavMeshAgent agent;
    DroneMotor motor;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        agent = GetComponentInParent<NavMeshAgent>();   // çizgi alt nesnede, ajan bekçide
        motor = GetComponentInParent<DroneMotor>();
        line.useWorldSpace = true;
        line.widthMultiplier = width;
        line.material = lineMaterial;
        line.material.SetColor("_BaseColor", color);
    }

    void LateUpdate()
    {
        bool show = DebugView.Visible && (agent != null ? agent.hasPath : motor.FollowingPath);
        line.enabled = show;
        if (!show) return;
        Vector3[] corners = (agent != null ? agent.path : motor.Path).corners;
        line.positionCount = corners.Length;
        line.SetPositions(corners);
    }
}
