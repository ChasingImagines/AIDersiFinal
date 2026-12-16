using UnityEngine;

// Algı katmanı: görüş (Hafta 10 Vision.cs). Görmek için üç koşulun hepsi gerekir:
// 1. mesafe (vektör uzunluğu)  2. koni (nokta çarpımı)  3. görüş hattı (raycast, engel keser).
// Gördüğü yeri duyusal belleğe yazar; bellek memoryDuration sonra unutulur.
public class Vision : MonoBehaviour
{
    public Transform target;                    // aranan hedef (oyuncu)
    public float viewDistance = 10f;            // m
    [Range(0f, 360f)] public float viewAngle = 120f;
    public float eyeHeight = 1f;                // ışının çıktığı yükseklik
    public float checkInterval = 0.1f;          // sn: raycast her karede değil, aralıkla atılır (performans)
    public float memoryDuration = 8f;           // sn: bellek bu süre sonra unutulur

    public bool CanSeeTarget { get; private set; }
    public Vector3 LastSeenPosition { get; private set; }
    public float LastSeenTime { get; private set; } = float.NegativeInfinity;
    public bool HasMemory => Time.time - LastSeenTime <= memoryDuration;

    float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < checkInterval) return;
        timer = 0f;

        CanSeeTarget = CanSee(target);
        if (CanSeeTarget)
        {
            LastSeenPosition = target.position;     // gördü: belleğe yaz
            LastSeenTime = Time.time;
        }
    }

    bool CanSee(Transform t)
    {
        Vector3 toTarget = t.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        if (distance > viewDistance) return false;                                  // 1. mesafe

        // Koni: bakış yönü ile hedef yönünün nokta çarpımı = cos(aradaki açı)
        float cosHalfAngle = Mathf.Cos(viewAngle / 2f * Mathf.Deg2Rad);
        if (Vector3.Dot(transform.forward, toTarget.normalized) < cosHalfAngle) return false;   // 2. koni

        // Görüş hattı: ışın hedeften önce başka bir şeye çarparsa arada engel var
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 ray = t.position - eye;
        bool blocked = Physics.Raycast(eye, ray.normalized, out RaycastHit hit, ray.magnitude,
                                       ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(t);
        return !blocked;                                                            // 3. görüş hattı
    }

    // Bellek ve görüş durumunu siler (oda sıfırlanınca)
    public void Forget()
    {
        CanSeeTarget = false;
        LastSeenTime = float.NegativeInfinity;
    }
}
