using UnityEngine;
using UnityEngine.AI;

// Çamurlu / sızıntılı zemin (Oda 1). İki iş yapar:
// 1) Yol bulma: zeminin NavMesh alanının ("Leak") maliyetini areaCost yapar. A* maliyeti
//    uzunluk × alan maliyeti olduğundan kısa ama çamurlu yol pahalılaşır, kuru yol seçilir.
//    (Zemin, üzerindeki NavMeshModifier ile bu alana bake edilmiştir.)
// 2) Oyuncu: oyuncu zeminin üstündeyse hızı slowMultiplier ile çarpılır; çıkınca normale döner.
//    Tetikleyici kullanmaz: oyuncunun konumunun zeminin sınırları içinde olup olmadığına bakar.
[RequireComponent(typeof(Collider))]
public class MudZone : MonoBehaviour
{
    public PlayerController player;

    [Header("Yol bulma")]
    public string areaName = "Leak";
    public float areaCost = 5f;                 // 1 = normal zemin; büyüdükçe rota çamurdan kaçar

    [Header("Oyuncu")]
    [Range(0.1f, 1f)] public float slowMultiplier = 0.4f;   // çamurdaki hız = normal hız × bu

    [Header("Hata ayıklama (F1)")]
    public float debugTop = 155f;               // yazının ekrandaki yeri

    public bool PlayerInside { get; private set; }

    Collider area;

    void Awake()
    {
        area = GetComponent<Collider>();
        ApplyAreaCost();
    }

    // Inspector'da oyun sırasında değiştirilince de uygulansın
    void OnValidate()
    {
        if (Application.isPlaying) ApplyAreaCost();
    }

    void ApplyAreaCost()
    {
        int index = NavMesh.GetAreaFromName(areaName);
        if (index >= 0) NavMesh.SetAreaCost(index, areaCost);
    }

    void Update()
    {
        Bounds b = area.bounds;
        Vector3 p = player.transform.position;
        bool inside = p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z;
        if (inside == PlayerInside) return;     // yalnızca girip çıkarken değiştir
        PlayerInside = inside;
        player.speedMultiplier = inside ? slowMultiplier : 1f;
    }

    void OnDisable()
    {
        if (PlayerInside) player.speedMultiplier = 1f;
        PlayerInside = false;
    }

    // F1: çamur bilgisi (oyuncu panelinin altında)
    void OnGUI()
    {
        if (!DebugView.Visible) return;
        Ui.Begin();
        Ui.TextPanel(new Vector2(Ui.Margin, debugTop), Vector2.zero,
                  $"Çamur ({areaName}) alan maliyeti: {areaCost:0.#}  |  oyuncu çamurda: {(PlayerInside ? $"evet, hız ×{slowMultiplier:0.##}" : "hayır")}", 17, Color.white);
    }
}
