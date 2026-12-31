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
    public Vector2 size = new Vector2(270f, 50f);

    IProgress source;

    void Awake() => source = GetComponent<IProgress>();

    void OnGUI()
    {
        string text = source.ProgressText;
        if (Ui.Covered || string.IsNullOrEmpty(text)) return;
        Ui.Begin();
        if (!Ui.WorldToUi(transform.position + Vector3.up * height, out Vector2 p)) return;

        // Ekran dışında kalan nesnenin barı ekranın kenarında kalır
        float x = Mathf.Clamp(p.x - size.x / 2f, 0f, Ui.Width - size.x);
        float y = Mathf.Clamp(p.y - size.y, 0f, Ui.SafeBottom - size.y);
        Ui.Box(new Rect(x, y, size.x, size.y), Ui.PanelColor);
        Ui.Text(new Rect(x, y + 4f, size.x, 26f), text, 17, Color.white, TextAnchor.MiddleCenter);
        Ui.Bar(new Rect(x + 14f, y + 33f, size.x - 28f, 9f), source.Progress, source.ProgressColor);
    }
}
