using System.Collections.Generic;
using UnityEngine;

// F1: nesnenin üstünde yazı gösterir (NPC'nin etkin durumu, planı, ağaç dalı). Koyu zeminlidir; ekrandan taşmaz, yazılar birbirinin üstüne binmez.
public class StateLabel : MonoBehaviour
{
    public int fontSize = 18;
    public float maxWidth = 620f;
    public float edge = 300f;               // nesne ekrandan bu kadar çıkınca yazısı da gizlenir
    public float barSpace = 60f;            // ekranın altına dayanan yazı, iş barına (ProgressBar) bu kadar yer bırakır

    static readonly List<Rect> drawn = new List<Rect>();    // bu karede çizilen yazıların yerleri
    static int drawnFrame;

    string text = "";
    Color color = Color.white;

    public void Show(string newText, Color newColor)
    {
        text = newText;
        color = newColor;
    }

    void OnGUI()
    {
        if (!DebugView.Visible || text == "" || Event.current.type != EventType.Repaint) return;
        if (drawnFrame != Time.frameCount) drawn.Clear();
        drawnFrame = Time.frameCount;
        Ui.Begin();
        if (!Ui.WorldToUi(transform.position, out Vector2 p)) return;
        Rect visible = new Rect(-edge, -edge, Ui.Width + 2f * edge, Ui.Height + 2f * edge);
        if (!visible.Contains(p)) return;
        p.y = Mathf.Min(p.y, Ui.SafeBottom - barSpace);
        Ui.TextPanel(p, new Vector2(0.5f, 1f), text, fontSize, color, maxWidth, drawn);
    }
}
