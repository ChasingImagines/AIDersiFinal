using UnityEngine;
using UnityEngine.AI;

// Üst nesnedeki NavMeshAgent'ın gittiği yolu çizer (hata ayıklama). Yalnızca F1 açıkken görünür.
[RequireComponent(typeof(LineRenderer))]
public class PathView : MonoBehaviour
{
    public Material lineMaterial;
    public float width = 0.08f;
    public Color color = Color.cyan;

    LineRenderer line;
    NavMeshAgent agent;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        agent = GetComponentInParent<NavMeshAgent>();   // çizgi alt nesnede, ajan bekçide
        line.useWorldSpace = true;
        line.widthMultiplier = width;
        line.material = lineMaterial;
        line.material.SetColor("_BaseColor", color);
    }

    void LateUpdate()
    {
        bool show = DebugView.Visible && agent.hasPath;
        line.enabled = show;
        if (!show) return;
        Vector3[] corners = agent.path.corners;
        line.positionCount = corners.Length;
        line.SetPositions(corners);
    }
}
