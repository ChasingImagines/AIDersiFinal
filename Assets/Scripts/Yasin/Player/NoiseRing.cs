using UnityEngine;

// Yere, bekçilerin oyuncuyu duyabileceği yarıçapı halka olarak çizer. Ses yoksa halka görünmez.
[RequireComponent(typeof(LineRenderer), typeof(PlayerNoise), typeof(PlayerVisual))]
public class NoiseRing : MonoBehaviour
{
    public Material ringMaterial;
    public int segments = 64;
    public float width = 0.12f;
    public float growSpeed = 40f;           // m/sn: halka hedef yarıçapa bu hızla yaklaşır

    LineRenderer line;
    PlayerNoise noise;
    PlayerVisual look;
    CharacterController cc;
    float shownRadius;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        noise = GetComponent<PlayerNoise>();
        look = GetComponent<PlayerVisual>();
        cc = GetComponent<CharacterController>();
        line.loop = true;
        line.useWorldSpace = true;
        line.positionCount = segments;
        line.widthMultiplier = width;
        line.material = ringMaterial;
    }

    void LateUpdate()
    {
        shownRadius = Mathf.MoveTowards(shownRadius, noise.CurrentRadius, growSpeed * Time.deltaTime);
        line.enabled = shownRadius > 0.05f;
        if (!line.enabled) return;

        line.material.SetColor("_BaseColor", look.CurrentColor);
        Vector3 feet = transform.position + cc.center - Vector3.up * (cc.height * 0.5f - 0.05f);
        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            line.SetPosition(i, feet + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * shownRadius);
        }
    }
}
