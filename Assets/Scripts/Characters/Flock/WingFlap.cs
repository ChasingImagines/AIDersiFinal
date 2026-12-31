using UnityEngine;

// Ateş böceğinin görünümü: kanatlarını çırpar, havada hafifçe inip çıkar, kuyruğunun parıltısı nefes alır. Sürü kararına karışmaz.
public class WingFlap : MonoBehaviour
{
    public Transform leftWing, rightWing;
    public Transform glow;                  // kuyruktaki ışık hâlesi, hep kameraya bakar
    public float flapsPerSecond = 9f;
    public float flapAngle = 55f;           // derece
    public float bobHeight = 0.12f;         // m
    public float glowPulse = 0.25f;         // hâlenin büyüyüp küçülme oranı

    float offset;                           // hepsi aynı anda çırpmasın
    Vector3 rest, glowSize;

    void Awake()
    {
        offset = Random.value * 10f;
        rest = transform.localPosition;
        glowSize = glow.localScale;
    }

    void LateUpdate()
    {
        float t = Time.time + offset;
        float angle = Mathf.Sin(t * flapsPerSecond * 2f * Mathf.PI) * flapAngle;
        leftWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
        rightWing.localRotation = Quaternion.Euler(0f, 0f, angle);
        transform.localPosition = rest + Vector3.up * (Mathf.Sin(t * 3f) * bobHeight);
        glow.rotation = Camera.main.transform.rotation;
        glow.localScale = glowSize * (1f + glowPulse * Mathf.Sin(t * 4f));
    }
}
