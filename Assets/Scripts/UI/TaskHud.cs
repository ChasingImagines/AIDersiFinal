using UnityEngine;

// Ekranın üst ortasında etkin görevi ve amacını yazar (şartname §2.3: her zaman görünür).
public class TaskHud : MonoBehaviour
{
    public Vector2 size = new Vector2(720f, 78f);

    void OnGUI()
    {
        if (Ui.Covered) return;
        Ui.Begin();
        int room = CheckpointManager.Instance.CurrentRoom;
        Rect area = new Rect((Ui.Width - size.x) / 2f, Ui.Margin, size.x, size.y);
        Ui.Box(area, Ui.PanelColor);
        Ui.Text(new Rect(area.x, area.y + 8f, area.width, 24f),
                $"GÖREV {room + 1}/{TaskList.Names.Length}  ·  {TaskList.Names[room]}", 17, Ui.Accent, TextAnchor.MiddleCenter);
        Ui.Text(new Rect(area.x, area.y + 34f, area.width, 34f), TaskList.Goals[room], 22, Color.white, TextAnchor.MiddleCenter);
    }
}
