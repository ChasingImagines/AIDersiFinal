using UnityEngine;

// Bekçinin görüş konisini oyun ekranında çizer (hata ayıklama). Oyuncuyu görünce kırmızıya döner.
[RequireComponent(typeof(LineRenderer), typeof(Vision))]
public class VisionConeView : MonoBehaviour
{
    public Material lineMaterial;
    public int arcSegments = 16;
    public float width = 0.06f;
    public Color idleColor = Color.white;
    public Color seenColor = Color.red;

    LineRenderer line;
    Vision vision;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        vision = GetComponent<Vision>();
        line.useWorldSpace = true;
        line.positionCount = arcSegments + 3;       // merkez + yay (arcSegments+1 nokta) + merkez
        line.widthMultiplier = width;
        line.material = lineMaterial;
    }

    void LateUpdate()
    {
        line.enabled = DebugView.Visible;           // yalnızca F1 açıkken görünür
        if (!line.enabled) return;
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        line.SetPosition(0, origin);
        for (int i = 0; i <= arcSegments; i++)
        {
            float angle = (i / (float)arcSegments - 0.5f) * vision.viewAngle;           // -yarım açı ... +yarım açı
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            line.SetPosition(i + 1, origin + direction * vision.viewDistance);
        }
        line.SetPosition(arcSegments + 2, origin);
        line.material.SetColor("_BaseColor", vision.CanSeeTarget ? seenColor : idleColor);
    }
}
