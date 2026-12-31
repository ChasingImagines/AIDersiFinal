using UnityEngine;

// Bekçinin gördüğü alanı yerde kırmızı ışık olarak gösterir (F1'den bağımsız, oyuncu için).
// Açı ve menzil doğrudan Vision'dan okunur; ışınlar engelde kesilir, bu yüzden siperin arkası karanlık kalır.
[RequireComponent(typeof(Vision))]
public class VisionLight : MonoBehaviour
{
    public Material material;
    public Light eye;                           // çevreyi kızıla boyayan göz ışığı
    public int rays = 48;
    public float height = 0.07f;                // yerden yükseklik (m)
    public Color idleColor = new Color(1f, 0.05f, 0.03f, 0.30f);
    public Color seenColor = new Color(1f, 0.02f, 0.01f, 0.75f);
    public float colorSpeed = 6f;
    public float seenBoost = 2.5f;              // oyuncuyu görünce göz ışığı bu kadar güçlenir

    Vision vision;
    Mesh mesh;
    Vector3[] points;
    Color[] colors;
    float alert, eyeIntensity;                  // alert: 0 sakin, 1 gördü

    void Awake()
    {
        vision = GetComponent<Vision>();
        eyeIntensity = eye.intensity;
        points = new Vector3[rays + 2];         // merkez + yay
        colors = new Color[points.Length];
        BuildMesh();
    }

    void BuildMesh()
    {
        var uv = new Vector2[points.Length];
        System.Array.Fill(uv, Vector2.one * 0.5f);          // parçacık dokusunun dolu ortası
        var triangles = new int[rays * 3];
        for (int i = 0; i < rays; i++)
        {
            triangles[i * 3 + 1] = i + 1;                   // [i * 3] merkezdir: 0
            triangles[i * 3 + 2] = i + 2;
        }
        mesh = new Mesh { vertices = points, uv = uv, triangles = triangles };
        mesh.MarkDynamic();
    }

    void OnDestroy() => Destroy(mesh);

    void LateUpdate()
    {
        alert = Mathf.MoveTowards(alert, vision.CanSeeTarget ? 1f : 0f, colorSpeed * Time.deltaTime);
        eye.intensity = eyeIntensity * Mathf.Lerp(1f, seenBoost, alert);
        Color color = Color.Lerp(idleColor, seenColor, alert);

        points[0] = transform.position + Vector3.up * height;
        colors[0] = color;
        for (int i = 0; i <= rays; i++)
        {
            float angle = (i / (float)rays - 0.5f) * vision.viewAngle;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            float length = FreeLength(direction);
            points[i + 1] = points[0] + direction * length;
            color.a = colors[0].a * (1f - 0.75f * length / vision.viewDistance);       // uzakta soluklaşır
            colors[i + 1] = color;
        }
        mesh.vertices = points;
        mesh.colors = colors;
        mesh.RecalculateBounds();
        Graphics.DrawMesh(mesh, Matrix4x4.identity, material, gameObject.layer, null, 0, null, false, false);
    }

    // Göz hizasından bu yönde engele kadar olan yol
    float FreeLength(Vector3 direction)
    {
        Vector3 from = transform.position + Vector3.up * vision.eyeHeight;
        return Physics.Raycast(from, direction, out RaycastHit hit, vision.viewDistance, ~0, QueryTriggerInteraction.Ignore)
            ? hit.distance : vision.viewDistance;
    }
}
