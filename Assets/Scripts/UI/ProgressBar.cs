using UnityEngine;

// Üstünde dolan bar gösterilebilen nesneler bunu uygular (konsol, elektrik panosu, hırsız).
public interface IProgress
{
    float Progress { get; }                     // 0–1
    string ProgressText { get; }                // boşsa bar çizilmez
    Color ProgressColor { get; }
}

// Aynı nesnedeki IProgress'i, nesnenin üstünde yazılı bir bar olarak ekrana çizer.
public class ProgressBar : MonoBehaviour
{
    public float height = 2.4f;                 // nesnenin ne kadar üstünde (m)
    public Vector2 size = new Vector2(280f, 26f);
    public int fontSize = 15;
    public Color background = new Color(0f, 0f, 0f, 0.75f);

    IProgress source;
    GUIStyle style;

    void Awake() => source = GetComponent<IProgress>();

    void OnGUI()
    {
        string text = source.ProgressText;
        if (string.IsNullOrEmpty(text)) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = fontSize, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };

        // Ekran dışında kalan nesnenin barı ekranın kenarında kalır
        Vector3 p = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * height);
        if (p.z < 0f) return;
        float x = Mathf.Clamp(p.x - size.x / 2f, 0f, Screen.width - size.x);
        float y = Mathf.Clamp(Screen.height - p.y, 0f, Screen.height - size.y);
        Rect area = new Rect(x, y, size.x, size.y);
        Rect fill = area;
        fill.width *= source.Progress;

        GUI.color = background;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = source.ProgressColor;
        GUI.DrawTexture(fill, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(area, text, style);
    }
}
