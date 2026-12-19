using UnityEngine;

// Kaçağın ya da dronun yöneldiği noktayı (saklanma noktası, dolaşma hedefi, rota noktası...) çizgiyle gösterir.
// Hata ayıklama içindir; yalnızca F1 açıkken görünür. Çizgi alt nesnede, Runaway / SupportDrone üst nesnede durur (PathView gibi).
[RequireComponent(typeof(LineRenderer))]
public class SteeringTargetView : MonoBehaviour
{
    public Material lineMaterial;
    public float width = 0.08f;
    public Color color = Color.yellow;
    public float height = 0.1f;                 // çizginin yerden yüksekliği (m)

    LineRenderer line;
    Runaway runaway;
    SupportDrone drone;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        runaway = GetComponentInParent<Runaway>();
        drone = GetComponentInParent<SupportDrone>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.widthMultiplier = width;
        line.material = lineMaterial;
        line.material.SetColor("_BaseColor", color);
    }

    void LateUpdate()
    {
        line.enabled = DebugView.Visible;
        if (!line.enabled) return;
        Vector3 from = transform.parent.position;
        Vector3 to = runaway != null ? runaway.Target : drone.LineTarget;
        from.y = to.y = height;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
    }
}
