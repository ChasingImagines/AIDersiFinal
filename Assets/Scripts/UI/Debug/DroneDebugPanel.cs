using UnityEngine;

// F1: dronun kararını sayılarla gösterir (sol alt): bulanık girdiler, çıktı, ağacın etkin dalı.
[RequireComponent(typeof(SupportDrone))]
public class DroneDebugPanel : MonoBehaviour
{
    public float maxWidth = 580f;
    public int fontSize = 17;

    SupportDrone drone;

    void Awake() => drone = GetComponent<SupportDrone>();

    void OnGUI()
    {
        if (!DebugView.Visible) return;
        Ui.Begin();
        HelpNeed n = drone.Need;
        string threat = float.IsPositiveInfinity(n.Threat) ? "yok" : $"{n.Threat:0.0} m";
        Ui.TextPanel(new Vector2(Ui.Margin, Ui.Height - Ui.Margin), new Vector2(0f, 1f),
            $"DRON  {drone.TreePath}\n" +
            $"Rol: {(drone.Role != null ? $"{drone.Role.GetType().Name}: {drone.Role.Status}" : "yok")}\n" +
            $"Girdiler: can %{n.Health * 100f:0}  |  tehdit {threat}  |  ilerlemesiz {n.Timer.Seconds:0} sn\n" +
            $"Bulanık: anlık ihtiyaç {n.Immediate:0}  →  yardım ihtiyacı {n.Value:0} ({n.Level})\n" +
            $"[Uyarı ≥ {n.warnThreshold:0}, Müdahale ≥ {n.interveneThreshold:0}]", fontSize, Color.white, maxWidth);
    }
}
