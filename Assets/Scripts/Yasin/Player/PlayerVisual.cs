using UnityEngine;

// Oyuncunun görünümü: gövde yüksekliği ve modun rengi. NoiseRing ve PlayerHud aynı rengi CurrentColor'dan okur.
[RequireComponent(typeof(PlayerController), typeof(CharacterController))]
public class PlayerVisual : MonoBehaviour
{
    public Renderer visual;                 // gövde (kapsül)
    public Color idleColor = new Color(0.2f, 0.4f, 0.95f);
    public Color walkColor = new Color(0.9f, 0.8f, 0.2f);
    public Color sprintColor = new Color(0.95f, 0.2f, 0.2f);
    public Color sneakColor = new Color(0.1f, 0.2f, 0.45f);

    public Color CurrentColor { get; private set; }

    PlayerController pc;
    CharacterController cc;
    MaterialPropertyBlock block;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        cc = GetComponent<CharacterController>();
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        CurrentColor = pc.Mode switch
        {
            PlayerController.MoveMode.Sprint => sprintColor,
            PlayerController.MoveMode.Walk => walkColor,
            PlayerController.MoveMode.Sneak => sneakColor,
            _ => idleColor
        };

        // Gövde yüksekliği CharacterController'ı izler (kapsül mesh'i 2 birim yüksekliğinde)
        visual.transform.localScale = new Vector3(1f, cc.height * 0.5f, 1f);
        visual.transform.localPosition = cc.center;
        visual.GetPropertyBlock(block);
        block.SetColor("_BaseColor", CurrentColor);
        visual.SetPropertyBlock(block);
    }
}
