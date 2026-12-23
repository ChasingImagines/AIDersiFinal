using UnityEngine;

// Ekranın üst ortasında etkin görevi ve amacını yazar (şartname §2.3: her zaman görünür).
[RequireComponent(typeof(GameProgress))]
public class TaskHud : MonoBehaviour
{
    public int fontSize = 20;
    public Vector2 size = new Vector2(680f, 60f);
    public float top = 90f;                 // sol üstteki can çubuğunun altında kalsın

    GameProgress progress;
    GUIStyle style;

    void Awake() => progress = GetComponent<GameProgress>();

    void OnGUI()
    {
        if (progress.Finished) return;
        if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = fontSize, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Color.white;

        int room = CheckpointManager.Instance.CurrentRoom;
        Rect area = new Rect((Screen.width - size.x) / 2f, top, size.x, size.y);
        GUI.Box(area, $"GÖREV {room + 1}/{TaskList.Names.Length}: {TaskList.Names[room]}\n{TaskList.Goals[room]}", style);
    }
}
