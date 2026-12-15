using UnityEngine;

// Ekranın sol üstüne oyuncunun modunu yazar (koşuyor, sessiz yürüyor...). OnGUI yalnızca yazı göstermek için; girdi okumaz.
[RequireComponent(typeof(PlayerController), typeof(PlayerNoise), typeof(PlayerVisual))]
public class PlayerHud : MonoBehaviour
{
    public int fontSize = 22;

    PlayerController pc;
    PlayerNoise noise;
    PlayerVisual look;
    GUIStyle style;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        noise = GetComponent<PlayerNoise>();
        look = GetComponent<PlayerVisual>();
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
    }
}
