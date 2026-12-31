using UnityEngine;

// Yerden çıkan diken tuzağı. Döngüsü: gizli → uyarı (plaka turuncu olur, uçlar görünür) → dışarıda (hasar verir).
// Oyuncunun üstünde olup olmadığına konumuyla bakar (MudZone gibi). Bir çıkışta en çok bir kez hasar verir.
// NPC'ler etkilenmez: tesisin robotları tuzakları tanır.
public class SpikeTrap : MonoBehaviour
{
    public enum Phase { Hidden, Warning, Out }

    [Header("Zamanlama (sn)")]
    public float hiddenTime = 2f;
    public float warningTime = 0.7f;            // oyuncunun kaçma payı
    public float outTime = 1f;
    public float startOffset;                   // tuzaklar aynı anda çıkmasın diye başlangıç kaydırması

    [Header("Hasar ve boyut")]
    public int damage = 30;
    public Vector2 size = new Vector2(3f, 3f);  // m
    public float spikeHeight = 0.9f;
    public float spikeSpacing = 0.5f;
    public float moveSpeed = 8f;                // dikenin çıkma hızı (m/sn)

    [Header("Görünüm")]
    public Transform plate;
    public MeshFilter spikes;
    public Color calmColor = new Color(0.2f, 0.2f, 0.22f);
    public Color warningColor = new Color(1f, 0.5f, 0f);
    public Color outColor = new Color(0.8f, 0.1f, 0.1f);

    public Phase Current { get; private set; }

    Material plateMaterial;
    float timer;
    bool hasHit;                                // bu çıkışta hasar verdi mi

    void Start()
    {
        plate.localScale = new Vector3(size.x, plate.localScale.y, size.y);
        plateMaterial = plate.GetComponent<Renderer>().material;
        spikes.mesh = SpikeMesh.Build(size, spikeSpacing, spikeHeight);
        SetSpikeHeight(TargetHeight());
        timer = startOffset;
    }

    void Update()
    {
        timer += Time.deltaTime;
        Current = PhaseAt(Mathf.Repeat(timer, hiddenTime + warningTime + outTime));
        plateMaterial.color = Current == Phase.Hidden ? calmColor : Current == Phase.Warning ? warningColor : outColor;
        SetSpikeHeight(Mathf.MoveTowards(spikes.transform.localPosition.y, TargetHeight(), moveSpeed * Time.deltaTime));

        if (Current != Phase.Out) { hasHit = false; return; }
        PlayerHealth health = CheckpointManager.Instance.health;
        if (hasHit || !Contains(health.transform.position)) return;
        hasHit = true;
        health.Damage(damage);
    }

    Phase PhaseAt(float t) => t < hiddenTime ? Phase.Hidden : t < hiddenTime + warningTime ? Phase.Warning : Phase.Out;

    // Dikenin tabanı: gizliyken zeminin altında, uyarıda uçları görünür, dışarıdayken tam yukarıda
    float TargetHeight() => Current == Phase.Hidden ? -spikeHeight : Current == Phase.Warning ? -spikeHeight * 0.75f : 0f;

    void SetSpikeHeight(float y) => spikes.transform.localPosition = Vector3.up * y;

    bool Contains(Vector3 p)
    {
        Vector3 d = p - transform.position;
        return Mathf.Abs(d.x) <= size.x / 2f && Mathf.Abs(d.z) <= size.y / 2f;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0.1f, size.y));
    }
}
