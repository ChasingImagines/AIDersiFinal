using UnityEngine;

// Dronun söylediklerini (DroneView) ekranın alt ortasında alt yazı olarak gösterir: oyuncunun üstünü kapatmaz.
[RequireComponent(typeof(DroneView))]
public class DroneSubtitle : MonoBehaviour
{
    public float bottom = 1050f;
    public float maxWidth = 640f;           // F1 dron panelinin üstüne binmesin
    public int fontSize = 24;

    DroneView view;

    void Awake() => view = GetComponent<DroneView>();

    void OnGUI()
    {
        if (Ui.Covered || string.IsNullOrEmpty(view.HintText)) return;
        Ui.Begin();
        Ui.TextPanel(new Vector2(Ui.Width / 2f, bottom), new Vector2(0.5f, 1f),
                     $"<color=#59D9FF><b>DRON</b></color>   {view.HintText}", fontSize, view.HintColor, maxWidth);
    }
}
