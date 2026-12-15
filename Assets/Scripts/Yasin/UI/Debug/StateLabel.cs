using UnityEngine;

namespace AIDersiFinal.UI.Debug
{
    /// <summary>Nesnenin üstünde yazı gösterir ve kameraya döner. NPC'nin etkin durumunu yazmak için.</summary>
    public class StateLabel : MonoBehaviour
    {
        TextMesh mesh;

        void Awake()
        {
            mesh = gameObject.AddComponent<TextMesh>();
            mesh.anchor = TextAnchor.LowerCenter;
            mesh.characterSize = 0.15f;
            mesh.fontSize = 48;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        }

        public void Show(string text, Color color)
        {
            mesh.text = text;
            mesh.color = color;
        }

        void LateUpdate() => transform.rotation = Camera.main.transform.rotation;
    }
}
