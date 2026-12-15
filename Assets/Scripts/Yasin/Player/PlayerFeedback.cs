using UnityEngine;

namespace AIDersiFinal.Player
{
    /// <summary>
    /// Oyuncuya moduna dair görsel geri bildirim verir: gövde yüksekliği, renk,
    /// yere çizilen ses halkası (bekçilerin duyma yarıçapı) ve ekran yazısı.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerNoise), typeof(CharacterController))]
    public class PlayerFeedback : MonoBehaviour
    {
        [SerializeField] Renderer visual;
        [SerializeField] Color idleColor = new Color(0.2f, 0.4f, 0.95f);
        [SerializeField] Color walkColor = new Color(0.9f, 0.8f, 0.2f);
        [SerializeField] Color sprintColor = new Color(0.95f, 0.2f, 0.2f);
        [SerializeField] Color sneakColor = new Color(0.1f, 0.2f, 0.45f);
        [SerializeField] int ringSegments = 64;
        [SerializeField] float ringWidth = 0.12f;

        PlayerController pc;
        PlayerNoise noise;
        CharacterController cc;
        LineRenderer ring;
        MaterialPropertyBlock block;
        float shownRadius;
        GUIStyle style;

        void Awake()
        {
            pc = GetComponent<PlayerController>();
            noise = GetComponent<PlayerNoise>();
            cc = GetComponent<CharacterController>();
            block = new MaterialPropertyBlock();

            var go = new GameObject("NoiseRing");
            go.transform.SetParent(transform, false);
            ring = go.AddComponent<LineRenderer>();
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = ringSegments;
            ring.widthMultiplier = ringWidth;
            ring.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            Color c = ModeColor();

            if (visual != null)
            {
                // Gövde yüksekliği CharacterController'ı izler
                float s = cc.height * 0.5f;
                visual.transform.localScale = new Vector3(1f, s, 1f);
                visual.transform.localPosition = cc.center;
                visual.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                visual.SetPropertyBlock(block);
            }

            // Halka hedef yarıçapa yumuşakça yaklaşır; 0 ise gizlenir
            shownRadius = Mathf.MoveTowards(shownRadius, noise.CurrentRadius, 40f * Time.deltaTime);
            ring.enabled = shownRadius > 0.05f;
            if (ring.enabled)
            {
                ring.material.SetColor("_BaseColor", c);
                Vector3 feet = transform.position + cc.center - Vector3.up * (cc.height * 0.5f) + Vector3.up * 0.05f;
                for (int i = 0; i < ringSegments; i++)
                {
                    float a = i / (float)ringSegments * Mathf.PI * 2f;
                    ring.SetPosition(i, feet + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * shownRadius);
                }
            }
        }

        Color ModeColor() => pc.Mode switch
        {
            PlayerController.MoveMode.Sprint => sprintColor,
            PlayerController.MoveMode.Walk => walkColor,
            PlayerController.MoveMode.Sneak => sneakColor,
            _ => idleColor
        };

        void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            string text = pc.Mode switch
            {
                PlayerController.MoveMode.Sprint => $"KOŞUYOR - SESLİ (duyulma {noise.CurrentRadius:0} m)",
                PlayerController.MoveMode.Walk => $"YÜRÜYOR (duyulma {noise.CurrentRadius:0} m)",
                PlayerController.MoveMode.Sneak => "SESSİZ YÜRÜYOR (duyulmaz)",
                _ => "DURUYOR (duyulmaz)"
            };
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(21, 21, 700, 40), text, style);
            style.normal.textColor = ModeColor() == idleColor ? Color.white : Color.Lerp(ModeColor(), Color.white, 0.35f);
            GUI.Label(new Rect(20, 20, 700, 40), text, style);
        }
    }
}
