using UnityEngine;

// Oda 4'ün çıkışı: tüm şalterler açık ve sürü şarj alanına güdülmüşse çıkış kapısının kilidini açar ve kapıyı açar.
// Şalterler arasında sıra yoktur. zone boş bırakılırsa sürü şartı aranmaz.
// Oda sıfırlanınca kapı yeniden kilitlenir ve kapanır (Reactor ile aynı kalıp).
public class SwitchDoor : MonoBehaviour
{
    public int roomIndex = 3;                   // Oda 4 (sayım 0'dan başlar)
    public PowerSwitch[] switches;
    public HerdZone zone;
    public Door exitDoor;

    public bool IsOpen { get; private set; }

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        SetOpen(false);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update()
    {
        if (IsOpen) return;
        foreach (PowerSwitch s in switches)
            if (!s.IsOn) return;
        if (zone != null && !zone.IsComplete) return;
        SetOpen(true);
    }

    void SetOpen(bool open)
    {
        IsOpen = open;
        exitDoor.locked = !open;
        exitDoor.SetOpen(open);
    }

    void OnRoomRestarted(int room)
    {
        if (room == roomIndex) SetOpen(false);
    }
}
