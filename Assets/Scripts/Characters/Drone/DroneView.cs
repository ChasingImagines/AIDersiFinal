using UnityEngine;

// Dronun oyuncuya gösterdikleri: ipucu balonu, yerdeki işaret halkası ve F1 durum yazısı. Karar vermez.
// Her fizik adımında: Clear → ağaç çalışırken Say / PointAt → Show.
public class DroneView : MonoBehaviour
{
    public StateLabel label;                    // F1 durum yazısı
    public StateLabel hint;                     // ipucu balonu (her zaman görünür)
    public Transform marker;                    // işaret edilen noktaya konan halka
    public float markerHeight = 0.1f;           // halkanın yerden yüksekliği (m)
    public Color infoColor = Color.white;
    public Color warnColor = Color.yellow;
    public Color interveneColor = new Color(1f, 0.5f, 0.1f);

    public Vector3? Pointed { get; private set; }       // bu adımda işaret edilen nokta (yoksa null)

    string hintText;
    Color hintColor;

    public void Clear()
    {
        hintText = "";
        Pointed = null;
    }

    // Bilgi en düşük önceliktir: balonda uyarı varsa üstüne yazmaz
    public void Inform(string text)
    {
        if (hintText == "") Say(text, infoColor);
    }

    public void Warn(string text) => Say(text, warnColor);

    // Balonda yazı varsa altına ekler (ör. uyarırken can da basıyorsa)
    public void Add(string text)
    {
        if (hintText == "") Say(text, infoColor);
        else hintText += "\n" + text;
    }

    // Müdahale: noktayı halkayla işaretle ve balonla söyle
    public void PointAt(Vector3 point, string text)
    {
        Pointed = point;
        Say(text, interveneColor);
    }

    void Say(string text, Color color)
    {
        hintText = text;
        hintColor = color;
    }

    public void Show(string status)
    {
        hint.Show(hintText, hintColor);
        label.Show(status, Color.cyan);
        marker.gameObject.SetActive(Pointed.HasValue);
        if (Pointed.HasValue) marker.position = SteeringBehaviors.Flat(Pointed.Value) + Vector3.up * markerHeight;
    }

    void OnDisable()
    {
        if (marker != null) marker.gameObject.SetActive(false);
    }
}
