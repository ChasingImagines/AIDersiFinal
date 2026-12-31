using System.Collections.Generic;
using UnityEngine;

// Arayüzün ortak çizim araçları: renkler, yuvarlak köşeli panel, yazı ve bar. Bütün HUD ve F1 yazıları bunu kullanır.
// Her çizim 1080 birim yüksekliğinde sanal bir ekrana yapılır; Begin bunu gerçek ekrana ölçekler.
public static class Ui
{
    public const float Height = 1080f;
    public const float Margin = 20f;                // ekran kenarı boşluğu
    public const float SafeBottom = 890f;           // altı, dronun alt yazısına ve F1 paneline ayrılmıştır
    const float Corner = 8f;                        // panel köşe yuvarlaklığı
    const float PadX = 14f, PadY = 8f;              // yazı ile panel kenarı arası

    public static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.1f, 0.78f);
    public static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.14f);     // barın boş kısmı
    public static readonly Color Accent = new Color(0.35f, 0.85f, 1f);
    public static readonly Color Dim = new Color(0.68f, 0.74f, 0.8f);

    public static float Width => Screen.width / Scale;
    public static bool Covered => Time.timeScale == 0f;     // oyun durduysa giriş ya da bitiş ekranı açıktır: HUD gizlenir
    static float Scale => Screen.height / Height;

    static GUIStyle style;

    // Her OnGUI'nin başında çağrılır
    public static void Begin()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        if (style == null) style = new GUIStyle(GUI.skin.label) { padding = new RectOffset(), richText = true };
    }

    public static void Box(Rect area, Color color, float corner = Corner) =>
        GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, corner);

    public static void Text(Rect area, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        SetStyle(size, color, anchor);
        GUI.Label(area, text, style);
    }

    // Boş bir zemin üstünde value (0–1) kadar dolu bar
    public static void Bar(Rect area, float value, Color color)
    {
        Box(area, TrackColor, area.height / 2f);
        area.width *= Mathf.Clamp01(value);
        if (area.width >= 1f) Box(area, color, Mathf.Min(area.width, area.height) / 2f);
    }

    // Yazının boyuna göre açılan panel. pivot: panelin hangi noktası position'a gelsin (0,0 sol üst; 1,1 sağ alt).
    // Panel ekranın dışına taşmaz. avoid verilirse listedeki panellerin üstüne binmez, yukarı kayar ve listeye eklenir.
    public static Rect TextPanel(Vector2 position, Vector2 pivot, string text, int size, Color color, float maxWidth = 700f, List<Rect> avoid = null)
    {
        SetStyle(size, color, TextAnchor.MiddleLeft);
        GUIContent content = new GUIContent(text);
        float width = Mathf.Min(Mathf.Ceil(style.CalcSize(content).x) + 1f, maxWidth);
        Vector2 box = new Vector2(width + 2f * PadX, style.CalcHeight(content, width) + 2f * PadY);

        float x = Mathf.Clamp(position.x - box.x * pivot.x, 0f, Width - box.x);
        float y = Mathf.Clamp(position.y - box.y * pivot.y, 0f, Height - box.y);
        Rect area = new Rect(x, y, box.x, box.y);
        if (avoid != null) MoveAbove(ref area, avoid);
        Box(area, PanelColor);
        GUI.Label(new Rect(area.x + PadX, area.y + PadY, width, box.y - 2f * PadY), content, style);
        return area;
    }

    // Üst üste binen panel, bindiği panelin hemen üstüne çıkar. Yukarı kaydıkça başka panele değebilir, bu yüzden hepsi denenir.
    static void MoveAbove(ref Rect area, List<Rect> others)
    {
        for (int i = 0; i < others.Count; i++)
            foreach (Rect other in others)
                if (area.Overlaps(other)) area.y = Mathf.Max(0f, other.y - area.height - 2f);
        others.Add(area);
    }

    // Dünya noktasının sanal ekrandaki yeri; nokta kameranın arkasındaysa false
    public static bool WorldToUi(Vector3 world, out Vector2 position)
    {
        Vector3 p = Camera.main.WorldToScreenPoint(world);
        position = new Vector2(p.x, Screen.height - p.y) / Scale;
        return p.z > 0f;
    }

    static void SetStyle(int size, Color color, TextAnchor anchor)
    {
        style.fontSize = size;
        style.normal.textColor = style.hover.textColor = color;
        style.alignment = anchor;
        style.wordWrap = true;
    }
}
