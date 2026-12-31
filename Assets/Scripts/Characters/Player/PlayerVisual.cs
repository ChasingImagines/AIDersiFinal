using UnityEngine;

// Oyuncunun görünümü: sessiz yürürken eğilir, sırt lambası modun rengini alır. NoiseRing ve PlayerHud aynı rengi CurrentColor'dan okur.
[RequireComponent(typeof(PlayerController))]
public class PlayerVisual : MonoBehaviour
{
    public HumanoidVisual model;
    public Renderer lamp;                   // sırt çantasındaki lamba
    public Color idleColor = new Color(0.2f, 0.4f, 0.95f);
    public Color walkColor = new Color(0.9f, 0.8f, 0.2f);
    public Color sprintColor = new Color(0.95f, 0.2f, 0.2f);
    public Color sneakColor = new Color(0.1f, 0.2f, 0.45f);

    public Color CurrentColor { get; private set; }

    PlayerController pc;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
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

        model.crouch = pc.Mode == PlayerController.MoveMode.Sneak ? 1f : 0f;
        lamp.material.color = CurrentColor;
    }
}
