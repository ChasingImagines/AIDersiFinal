using UnityEngine;

// Sol üst köşe: oyuncunun canı, dronun can bataryası ve oyuncunun çıkardığı ses. Vurulunca ekran kısa süre kızarır.
[RequireComponent(typeof(PlayerController), typeof(PlayerNoise), typeof(PlayerHealth))]
public class PlayerHud : MonoBehaviour
{
    public SupportDrone drone;
    public Vector2 panelSize = new Vector2(410f, 122f);
    public float rowHeight = 34f;
    public Color healthColor = new Color(0.35f, 0.85f, 0.45f);
    public Color lowHealthColor = new Color(0.95f, 0.25f, 0.2f);
    public Color noiseColor = new Color(1f, 0.75f, 0.25f);
    public Color hitColor = new Color(1f, 0f, 0f, 0.35f);
    public float hitFlashTime = 0.35f;      // sn

    PlayerController pc;
    PlayerNoise noise;
    PlayerHealth health;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        noise = GetComponent<PlayerNoise>();
        health = GetComponent<PlayerHealth>();
    }

    void OnGUI()
    {
        if (Ui.Covered) return;
        Ui.Begin();
        DrawHitFlash();

        Ui.Box(new Rect(Ui.Margin, Ui.Margin, panelSize.x, panelSize.y), Ui.PanelColor);
        DroneHealer healer = drone.healer;
        Color life = Color.Lerp(lowHealthColor, healthColor, health.Normalized);
        DrawRow(0, "CAN", health.Normalized, life, health.Current.ToString());
        DrawRow(1, "İLK YARDIM", healer.Charge / healer.battery, Ui.Accent, ChargeText(healer));
        DrawRow(2, "SES", noise.CurrentRadius / noise.sprintRadius, noiseColor, NoiseText);
    }

    // Ad, bar ve değerden oluşan bir satır
    void DrawRow(int row, string title, float value, Color color, string text)
    {
        float y = Ui.Margin + 10f + row * rowHeight;
        Ui.Text(new Rect(Ui.Margin + 14f, y, 110f, rowHeight), title, 17, Ui.Dim);
        Ui.Bar(new Rect(Ui.Margin + 130f, y + rowHeight / 2f - 6f, 130f, 12f), value, color);
        Ui.Text(new Rect(Ui.Margin + 272f, y, panelSize.x - 276f, rowHeight), text, 17, Color.white);
    }

    // İlk yardım, dronun oyuncuya bu odada daha ne kadar can basabileceğidir; bitince dron çalışmaya devam eder
    static string ChargeText(DroneHealer healer) =>
        healer.Active ? "can basıyor" : healer.Charge <= 0f ? "bitti" : $"{healer.Charge:0} can";

    // F1 açıkken bekçilerin duyma mesafesi de yazılır
    string NoiseText
    {
        get
        {
            string mode = pc.Mode switch
            {
                PlayerController.MoveMode.Sprint => "koşuyor",
                PlayerController.MoveMode.Walk => "yürüyor",
                PlayerController.MoveMode.Sneak => "sessiz",
                _ => "duruyor"
            };
            return DebugView.Visible ? $"{mode} {noise.CurrentRadius:0} m" : mode;
        }
    }

    // Vurulunca ekran kızarır, hitFlashTime içinde söner
    void DrawHitFlash()
    {
        float left = 1f - (Time.time - health.LastHitTime) / hitFlashTime;
        if (left <= 0f) return;
        Ui.Box(new Rect(0f, 0f, Ui.Width, Ui.Height), new Color(hitColor.r, hitColor.g, hitColor.b, hitColor.a * left), 0f);
    }
}
