using UnityEngine;

// Algı katmanı: işitme. Ses kaynağı, kendi ses yarıçapı içindeyse duyulur.
// Bekçi ve hırsız aynı bileşeni kullanır. Kontrol her karede değil checkInterval aralığıyla yapılır (performans).
public class Hearing : MonoBehaviour
{
    public PlayerNoise source;              // dinlenen ses kaynağı (oyuncu)
    public float checkInterval = 0.1f;      // sn
    public float sensitivity = 1f;          // ses yarıçapı çarpanı: 0,5 sağır, 2 çok hassas

    // Şu an duyabildiği uzaklık (m): oyuncunun sesi × hassasiyet
    public float Radius => source.CurrentRadius * sensitivity;

    bool heard;
    Vector3 heardPosition;
    float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < checkInterval) return;
        timer = 0f;

        Vector3 d = source.transform.position - transform.position;
        d.y = 0f;                                           // yalnızca XZ düzleminde ölç
        float radius = Radius;
        if (radius > 0f && d.sqrMagnitude <= radius * radius)
        {
            heard = true;
            heardPosition = source.transform.position;
        }
    }

    // Yeni bir ses duyulduysa true döner, konumu verir ve bayrağı temizler.
    public bool TryConsumeSound(out Vector3 position)
    {
        position = heardPosition;
        bool result = heard;
        heard = false;
        return result;
    }
}
