using UnityEngine;

// F1: bekçinin o anki işitme yarıçapını çizer. Oyuncu bu halkanın içindeyse bekçi onu duyar.
// Yarıçap oyuncunun sesine bağlıdır: koşarken büyür, sessiz yürürken ve dururken kaybolur.
[RequireComponent(typeof(LineRenderer))]
public class HearingRingView : MonoBehaviour
{
    public Material lineMaterial;
    public int segments = 48;
    public float width = 0.06f;
    public Color color = Color.magenta;

    LineRenderer line;
    Hearing hearing;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        hearing = GetComponentInParent<Hearing>();      // çizgi alt nesnede, işitme bekçide
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = segments;
        line.widthMultiplier = width;
        line.material = lineMaterial;
        line.material.SetColor("_BaseColor", color);
    }

    void LateUpdate()
    {
        float radius = hearing.Radius;
        line.enabled = DebugView.Visible && radius > 0f;
        if (!line.enabled) return;
        Vector3 center = hearing.transform.position + Vector3.up * 0.1f;
        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        }
    }
}
