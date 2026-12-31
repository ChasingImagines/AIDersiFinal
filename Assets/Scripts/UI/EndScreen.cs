using UnityEngine;
using UnityEngine.InputSystem;

// Bitiş ekranı (şartname §2.3): toplam süre, görev başına süre, yakalanma sayısı. R ile baştan başlatır.
[RequireComponent(typeof(GameProgress))]
public class EndScreen : MonoBehaviour
{
    public Color background = new Color(0.02f, 0.03f, 0.05f, 0.94f);
    public Vector2 tableSize = new Vector2(620f, 48f);      // genişlik ve satır yüksekliği

    GameProgress progress;

    void Awake() => progress = GetComponent<GameProgress>();

    void Update()
    {
        if (progress.Finished && Keyboard.current.rKey.wasPressedThisFrame) progress.Restart();
    }

    void OnGUI()
    {
        if (!progress.Finished) return;
        GUI.depth = -1;                     // diğer yazıların önünde
        Ui.Begin();
        Ui.Box(new Rect(0f, 0f, Ui.Width, Ui.Height), background, 0f);
        Ui.Text(new Rect(0f, 150f, Ui.Width, 80f), "ÇEKİRDEK GÜVENDE", 60, Ui.Accent, TextAnchor.MiddleCenter);
        Ui.Text(new Rect(0f, 235f, Ui.Width, 40f), "Görev tamamlandı", 26, Ui.Dim, TextAnchor.MiddleCenter);

        float y = 330f;
        for (int i = 0; i < TaskList.Names.Length; i++)
            DrawRow(ref y, $"{i + 1}. {TaskList.Names[i]}", Clock(progress.RoomTimes[i]), Color.white);
        y += 20f;
        DrawRow(ref y, "Toplam süre", Clock(progress.TotalTime), Ui.Accent);
        DrawRow(ref y, "Yakalanma sayısı", CheckpointManager.Instance.CaughtCount.ToString(), Ui.Accent);

        Ui.Text(new Rect(0f, 830f, Ui.Width, 50f), "Yeniden oynamak için R", 28, Ui.Accent, TextAnchor.MiddleCenter);
    }

    // Solda ad, sağda değer olan bir tablo satırı
    void DrawRow(ref float y, string title, string value, Color color)
    {
        Rect row = new Rect((Ui.Width - tableSize.x) / 2f, y, tableSize.x, tableSize.y - 6f);
        Ui.Box(row, Ui.TrackColor);
        Rect text = new Rect(row.x + 20f, row.y, row.width - 40f, row.height);
        Ui.Text(text, title, 24, color);
        Ui.Text(text, value, 24, color, TextAnchor.MiddleRight);
        y += tableSize.y;
    }

    // Saniyeyi dakika:saniye olarak yazar (75 → 01:15)
    static string Clock(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";
}
