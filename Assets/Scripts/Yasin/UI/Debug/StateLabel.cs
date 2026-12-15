using UnityEngine;

// Nesnenin üstünde yazı gösterir ve kameraya döner. NPC'nin etkin durumunu yazmak için.
public class StateLabel : MonoBehaviour
{
    public float characterSize = 0.15f;
    public int fontSize = 48;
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
        GetComponent<MeshRenderer>().enabled = DebugView.Visible;      // yalnızca F1 açıkken görünür
        transform.rotation = Camera.main.transform.rotation;
    }
}
