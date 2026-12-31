using UnityEngine;

// Oda 4'ün şalteri (Güç Şalteri ve Ana Kulp aynı bileşeni kullanır). Oyuncu E ile açar; açılınca
// kırmızıdan parlayan yeşile döner. Şalterler arasında sıra yoktur; kapıyı SwitchDoor açar.
// Oda sıfırlanınca kapanır.
public class PowerSwitch : MonoBehaviour, IInteractable
{
    public int roomIndex = 3;                   // Oda 4 (sayım 0'dan başlar)
    public Renderer body;
    public Color offColor = Color.red;
    public Color onColor = Color.green;
    public float onGlow = 1.5f;                 // açıkken parlama şiddeti

    public bool IsOn { get; private set; }
    public bool CanInteract => !IsOn;
    public string Prompt => "Şalteri aç";

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        SetOn(false);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    public void Interact(GameObject who) => SetOn(true);

    void SetOn(bool on)
    {
        IsOn = on;
        Material m = body.material;
        m.color = on ? onColor : offColor;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", on ? onColor * onGlow : Color.black);
    }

    void OnRoomRestarted(int room)
    {
        if (room == roomIndex) SetOn(false);
    }
}
