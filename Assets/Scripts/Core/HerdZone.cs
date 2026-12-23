using UnityEngine;

// Oda 4'ün şarj alanı: sürünün ne kadarının alanın içinde olduğunu sayar.
// Oyuncu bu odadayken oran requiredRatio'ya ulaşınca alan tamamlanır (bir kez; sürü sonra dağılsa da
// tamam kalır) ve zemini yeşile döner. Çıkış kapısı bu bilgiyi okur (SwitchDoor).
// Oda sıfırlanınca yeniden başa döner. Sayım her karede değil checkInterval aralığıyla yapılır.
public class HerdZone : MonoBehaviour
{
    public int roomIndex = 3;                   // Oda 4 (sayım 0'dan başlar)
    public Flock flock;
    public StateLabel label;                    // F1 ile görünen oran yazısı (boş bırakılabilir)
    public Renderer visual;                     // alanın zemini: tamamlanınca rengi değişir
    public Color incompleteColor = new Color(0.25f, 0.3f, 0.3f);
    public Color completeColor = Color.green;
    public Vector2 halfSize = new Vector2(4f, 4f);      // alanın x ve z yönünde yarı genişliği (m)
    [Range(0f, 1f)] public float requiredRatio = 0.8f;
    public float checkInterval = 0.2f;          // sn

    public float Ratio { get; private set; }    // alandaki ajanların oranı (0–1)
    public bool IsComplete { get; private set; }

    float timer;

    void Start() => CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < checkInterval) return;
        timer = 0f;

        int inside = 0;
        foreach (FlockAgent agent in flock.Agents)
            if (Contains(agent.transform.position)) inside++;
        Ratio = flock.Agents.Count > 0 ? (float)inside / flock.Agents.Count : 0f;

        // Oyuncu odaya gelmeden sürünün kendiliğinden alana dolaşması görevi tamamlamasın
        bool playerInRoom = CheckpointManager.Instance.CurrentRoom == roomIndex;
        if (!IsComplete && playerInRoom && Ratio >= requiredRatio) IsComplete = true;
        if (visual != null) visual.material.color = IsComplete ? completeColor : incompleteColor;
        if (label != null)
            label.Show($"Sürü {inside}/{flock.Agents.Count} (%{Ratio * 100f:0}) / hedef %{requiredRatio * 100f:0}",
                       IsComplete ? Color.green : Color.white);
    }

    // margin: alanı her yönden bu kadar genişleterek bakar (m)
    public bool Contains(Vector3 position, float margin = 0f)
    {
        Vector3 d = position - transform.position;
        return Mathf.Abs(d.x) <= halfSize.x + margin && Mathf.Abs(d.z) <= halfSize.y + margin;
    }

    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        IsComplete = false;
        Ratio = 0f;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, new Vector3(halfSize.x * 2f, 0.1f, halfSize.y * 2f));
    }
}
