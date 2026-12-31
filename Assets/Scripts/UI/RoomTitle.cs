using UnityEngine;

// Odaya girince görevin adını, oda baştan başlayınca nedenini ekranın ortasında kısa süre gösterir ve söner.
public class RoomTitle : MonoBehaviour
{
    public float duration = 2f;           // sn
    public float fadeTime = 0.6f;           // sonunda bu sürede söner (sn)
    public float top = 250f;
    public Color failColor = new Color(1f, 0.35f, 0.3f);

    string title = "", subtitle = "";
    Color color;
    float shownAt = float.NegativeInfinity;

    void Start()
    {
        CheckpointManager.Instance.RoomChanged += OnRoomChanged;
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        OnRoomChanged(CheckpointManager.Instance.CurrentRoom);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance == null) return;
        CheckpointManager.Instance.RoomChanged -= OnRoomChanged;
        CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void OnRoomChanged(int room) => Show(TaskList.Names[room], $"Oda {room + 1}", Color.white);
    void OnRoomRestarted(int room) => Show("Başaramadın", "Odanın başından yeniden dene", failColor);

    void Show(string newTitle, string newSubtitle, Color newColor)
    {
        title = newTitle;
        subtitle = newSubtitle;
        color = newColor;
        shownAt = Time.time;
    }

    void OnGUI()
    {
        float left = shownAt + duration - Time.time;
        if (Ui.Covered || left <= 0f) return;
        Ui.Begin();
        float alpha = Mathf.Clamp01(left / fadeTime);
        Ui.Box(new Rect(0f, top, Ui.Width, 130f), new Color(0f, 0f, 0f, 0.55f * alpha), 0f);
        Ui.Text(new Rect(0f, top + 12f, Ui.Width, 64f), title, 48, Fade(color, alpha), TextAnchor.MiddleCenter);
        Ui.Text(new Rect(0f, top + 78f, Ui.Width, 36f), subtitle, 22, Fade(Ui.Dim, alpha), TextAnchor.MiddleCenter);
    }

    static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
}
