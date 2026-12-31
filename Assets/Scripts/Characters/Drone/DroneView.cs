using UnityEngine;

// Dronun oyuncuya gösterdikleri: söylediği ipucu (ekrana DroneSubtitle yazar), yerdeki işaret halkası ve F1 durum yazısı. Karar vermez.
// Her fizik adımında: Clear → ağaç çalışırken Say / PointAt → Show.
public class DroneView : MonoBehaviour
{
    public StateLabel label;                    // F1 durum yazısı
    public Transform marker;                    // işaret edilen noktaya konan halka
    public float markerHeight = 0.1f;           // halkanın yerden yüksekliği (m)
    public Color infoColor = Color.white;
    public Color warnColor = Color.yellow;
    public Color interveneColor = new Color(1f, 0.5f, 0.1f);

    public string HintText { get; private set; } = "";  // dronun şu an söylediği (yoksa "")
    public Color HintColor { get; private set; }
    public Vector3? Pointed { get; private set; }       // bu adımda işaret edilen nokta (yoksa null)

    public void Clear()
    {
        HintText = "";
        Pointed = null;
    }

    // Bilgi en düşük önceliktir: uyarı varsa üstüne yazmaz
    public void Inform(string text)
    {
        if (HintText == "") Say(text, infoColor);
    }

    public void Warn(string text) => Say(text, warnColor);

    // Söylediği bir şey varsa altına ekler (ör. uyarırken can da basıyorsa)
    public void Add(string text)
    {
        if (HintText == "") Say(text, infoColor);
        else HintText += "\n" + text;
    }

    // Müdahale: noktayı halkayla işaretle ve söyle
    public void PointAt(Vector3 point, string text)
    {
        Pointed = point;
        Say(text, interveneColor);
    }

    void Say(string text, Color color)
    {
        HintText = text;
        HintColor = color;
    }

    public void Show(string status)
    {
        label.Show(status, Color.cyan);
        marker.gameObject.SetActive(Pointed.HasValue);
        if (Pointed.HasValue) marker.position = SteeringBehaviors.Flat(Pointed.Value) + Vector3.up * markerHeight;
    }

    void OnDisable()
    {
        if (marker != null) marker.gameObject.SetActive(false);
    }
}
