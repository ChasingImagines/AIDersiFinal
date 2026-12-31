using UnityEngine;

// Işığın titremesi: bozuk lamba arada bir kesilir, çekirdek ve sızıntı yavaşça nefes alır.
[RequireComponent(typeof(Light))]
public class Flicker : MonoBehaviour
{
    public float pulse = 0.15f;             // yavaş dalgalanma oranı (0–1)
    public float pulseSpeed = 1.5f;
    public float dropChance = 0f;           // saniyede kesilme olasılığı (0 = kesilmez)
    public float dropTime = 0.08f;          // kesilme süresi (sn)
    public Renderer shaft;                  // ışıkla birlikte sönen ışık huzmesi (boş bırakılabilir)

    Light lamp;
    float full, offset, dark;               // dark: karanlıkta kalan süre (sn)

    void Awake()
    {
        lamp = GetComponent<Light>();
        full = lamp.intensity;
        offset = Random.value * 100f;       // bütün lambalar aynı anda titremesin
    }

    void Update()
    {
        dark -= Time.deltaTime;
        if (Random.value < dropChance * Time.deltaTime) dark = dropTime * Random.Range(0.5f, 3f);
        float wave = 1f + pulse * (2f * Mathf.PerlinNoise(Time.time * pulseSpeed, offset) - 1f);
        lamp.intensity = dark > 0f ? full * 0.1f : full * wave;
        if (shaft != null) shaft.enabled = dark <= 0f;
    }
}
