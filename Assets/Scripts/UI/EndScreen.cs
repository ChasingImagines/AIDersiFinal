using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// Bitiş ekranı (şartname §2.3): toplam süre, görev başına süre, yakalanma sayısı. R ile baştan başlatır.
[RequireComponent(typeof(GameProgress))]
public class EndScreen : MonoBehaviour
{
    public int fontSize = 28;
    public Color background = new Color(0f, 0f, 0f, 0.85f);

    GameProgress progress;
    GUIStyle style;

    void Awake() => progress = GetComponent<GameProgress>();

    void Update()
    {
        if (progress.Finished && Keyboard.current.rKey.wasPressedThisFrame) progress.Restart();
    }

    void OnGUI()
    {
        if (!progress.Finished) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = fontSize, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Color.white;

        Rect screen = new Rect(0f, 0f, Screen.width, Screen.height);
        GUI.depth = -1;                     // diğer arayüz yazılarının önünde
        GUI.color = background;
        GUI.DrawTexture(screen, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(screen, ResultText(), style);
    }

    string ResultText()
    {
        var text = new StringBuilder("GÖREV TAMAMLANDI\n\n");
        for (int i = 0; i < TaskList.Names.Length; i++)
            text.AppendLine($"Görev {i + 1}, {TaskList.Names[i]}: {Clock(progress.RoomTimes[i])}");
        text.AppendLine($"\nToplam süre: {Clock(progress.TotalTime)}");
        text.AppendLine($"Yakalanma sayısı: {CheckpointManager.Instance.CaughtCount}");
        text.Append("\nR: yeniden oyna");
        return text.ToString();
    }

    // Saniyeyi dakika:saniye olarak yazar (75 → 01:15)
    static string Clock(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";
}
