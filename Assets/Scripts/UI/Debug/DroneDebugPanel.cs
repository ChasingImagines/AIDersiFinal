using UnityEngine;

// F1: dronun kararını sayılarla gösterir (sol alt): bulanık girdiler, çıktı, ağacın etkin dalı.
[RequireComponent(typeof(SupportDrone))]
public class DroneDebugPanel : MonoBehaviour
{
    public Vector2 size = new Vector2(720f, 100f);
    public float margin = 20f;

    SupportDrone drone;

    void Awake() => drone = GetComponent<SupportDrone>();

    void OnGUI()
    {
        if (!DebugView.Visible) return;
        HelpNeed n = drone.Need;
        string threat = float.IsPositiveInfinity(n.Threat) ? "yok" : $"{n.Threat:0.0} m";
        GUI.Label(new Rect(margin, Screen.height - size.y - margin, size.x, size.y),
            $"DRON  {drone.TreePath}\n" +
            $"Rol: {(drone.Role != null ? $"{drone.Role.GetType().Name}: {drone.Role.Status}" : "yok")}\n" +
            $"Girdiler: can %{n.Health * 100f:0}  |  tehdit {threat}  |  ilerlemesiz {n.Timer.Seconds:0} sn\n" +
            $"Bulanık: anlık ihtiyaç {n.Immediate:0}  →  yardım ihtiyacı {n.Value:0} ({n.Level})   " +
            $"[Uyarı ≥ {n.warnThreshold:0}, Müdahale ≥ {n.interveneThreshold:0}]");
    }
}
