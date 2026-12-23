using UnityEngine;

// Nesnenin üstünde yazı gösterir ve kameraya döner. NPC'nin etkin durumunu (F1) ya da
// dronun ipucu balonunu (alwaysVisible) yazmak için.
public class StateLabel : MonoBehaviour
{
    public float characterSize = 0.15f;
    public int fontSize = 48;
    public bool alwaysVisible;              // işaretliyse F1 kapalıyken de görünür
    TextMesh mesh;

    void Awake()
    {
        mesh = gameObject.AddComponent<TextMesh>();
        mesh.anchor = TextAnchor.LowerCenter;
        mesh.characterSize = characterSize;
        mesh.fontSize = fontSize;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
    }

    public void Show(string text, Color color)
    {
        mesh.text = text;
        mesh.color = color;
    }

    void LateUpdate()
    {
        GetComponent<MeshRenderer>().enabled = alwaysVisible || DebugView.Visible;
        transform.rotation = Camera.main.transform.rotation;
    }
}
