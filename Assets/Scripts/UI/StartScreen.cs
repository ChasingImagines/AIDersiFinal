using UnityEngine;
using UnityEngine.InputSystem;

// Giriş ekranı: hikâyeyi ve tuşları gösterir, Enter'a basılana kadar oyunu durdurur. "Yeniden oyna"da tekrar çıkmaz.
public class StartScreen : MonoBehaviour
{
    public Color background = new Color(0.02f, 0.03f, 0.05f, 0.94f);

    const string Story =
        "Laboratuvar yıllar önce kapatıldı ama içerideki nükleer çekirdek açık unutuldu.\n" +
        "Bakımsız kalan robotlar bozuldu ve kimseyi tanımıyor.\n" +
        "Sen gönderilen teknisyensin: odaları geç, çekirdeğe ulaş ve onu kapat.\n" +
        "Eski bir destek dronu sana yardım edecek.";

    static readonly string[,] Keys =
    {
        { "WASD", "Yürü" }, { "Shift", "Koş (gürültülü)" }, { "C / Ctrl", "Sessiz yürü" },
        { "E", "Kullan, yakala, dronla konuş" }, { "F1", "Yapay zekâ görünümü" }
    };

    static bool seen;

    bool open;

    // Editörde her Play'de yeniden gösterilsin
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSeen() => seen = false;

    void Start() => SetOpen(!seen);

    void Update()
    {
        if (open && Keyboard.current.enterKey.wasPressedThisFrame) SetOpen(false);
    }

    void SetOpen(bool value)
    {
        open = value;
        seen = true;
        Time.timeScale = value ? 0f : 1f;
    }

    void OnGUI()
    {
        if (!open) return;
        GUI.depth = -1;                     // diğer yazıların önünde
        Ui.Begin();
        Ui.Box(new Rect(0f, 0f, Ui.Width, Ui.Height), background, 0f);
        Ui.Text(new Rect(0f, 150f, Ui.Width, 90f), "LAST SHIFT", 72, Ui.Accent, TextAnchor.MiddleCenter);
        Ui.Text(new Rect(0f, 270f, Ui.Width, 170f), Story, 26, Color.white, TextAnchor.MiddleCenter);

        float x = Ui.Width / 2f - 230f;
        for (int i = 0; i < Keys.GetLength(0); i++)
        {
            float y = 510f + i * 46f;
            Ui.Box(new Rect(x, y, 120f, 36f), Ui.TrackColor);
            Ui.Text(new Rect(x, y, 120f, 36f), Keys[i, 0], 20, Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(x + 145f, y, 400f, 36f), Keys[i, 1], 22, Ui.Dim);
        }
        Ui.Text(new Rect(0f, 830f, Ui.Width, 50f), "Başlamak için Enter", 28, Ui.Accent, TextAnchor.MiddleCenter);
    }
}
