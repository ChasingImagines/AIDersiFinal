using UnityEngine;

// Ekranın sol üstüne oyuncunun modunu (koşuyor, sessiz yürüyor...) ve can çubuğunu çizer. OnGUI yalnızca yazı göstermek için; girdi okumaz.
[RequireComponent(typeof(PlayerController), typeof(PlayerNoise), typeof(PlayerVisual))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerHud : MonoBehaviour
{
    public int fontSize = 22;
    public Rect healthBar = new Rect(20f, 56f, 220f, 22f);

    PlayerController pc;
    PlayerNoise noise;
    PlayerVisual look;
    PlayerHealth health;
    GUIStyle style;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        noise = GetComponent<PlayerNoise>();
        look = GetComponent<PlayerVisual>();
        health = GetComponent<PlayerHealth>();
    }

    void OnGUI()
    {
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = fontSize, fontStyle = FontStyle.Bold };
        string text = pc.Mode switch
        {
            PlayerController.MoveMode.Sprint => $"KOŞUYOR - SESLİ (duyulma {noise.CurrentRadius:0} m)",
            PlayerController.MoveMode.Walk => $"YÜRÜYOR (duyulma {noise.CurrentRadius:0} m)",
            PlayerController.MoveMode.Sneak => "SESSİZ YÜRÜYOR (duyulmaz)",
            _ => "DURUYOR (duyulmaz)"
        };
        style.normal.textColor = Color.black;                       // gölge
        GUI.Label(new Rect(21, 21, 700, 40), text, style);
        style.normal.textColor = Color.Lerp(look.CurrentColor, Color.white, 0.35f);
        GUI.Label(new Rect(20, 20, 700, 40), text, style);
        DrawHealth();
    }

    // Koyu zemin üstünde cana göre kırmızıdan yeşile dönen çubuk
    void DrawHealth()
    {
        Rect fill = healthBar;
        fill.width *= health.Normalized;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(healthBar, Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, health.Normalized);
        GUI.DrawTexture(fill, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(healthBar.x + 6f, healthBar.y, healthBar.width, healthBar.height), $"CAN {health.Current}/{health.maxHealth}");
    }
}
