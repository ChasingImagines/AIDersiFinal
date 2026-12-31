using UnityEngine;

// Odanın reaktörü: E ile etkinleştirilir ve çıkış kapısının kilidini açar.
// Oda sıfırlanınca (yakalanma) reaktör söner, kapı yeniden kilitlenir ve kapanır.
public class Reactor : MonoBehaviour, IInteractable
{
    public int roomIndex = 1;
    public Door exitDoor;
    public Renderer body;
    public Color offColor = Color.red;
    public Color onColor = Color.green;

    public bool IsActive { get; private set; }
    public bool CanInteract => !IsActive;
    public string Prompt => "Kapının gücünü aç";

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        SetActive(false);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    public void Interact(GameObject who) => SetActive(true);

    void SetActive(bool active)
    {
        IsActive = active;
        exitDoor.locked = !active;
        if (!active) exitDoor.SetOpen(false);
        body.material.color = active ? onColor : offColor;
    }

    void OnRoomRestarted(int room)
    {
        if (room == roomIndex) SetActive(false);
    }
}
