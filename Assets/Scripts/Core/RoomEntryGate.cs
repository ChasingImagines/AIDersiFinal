using UnityEngine;

// Bir odaya girilince arkadaki giriş kapısını kapatıp kilitler (Oda 5: Oda 4'ten gelen ara kapı).
// Önceki odanın kapı bileşenine (ör. SwitchDoor) dokunmaz; yalnızca bu oda etkinken kapıyı kapalı ve kilitli tutar.
// Böylece oyuncu geri dönemez, hırsız da NavMesh'te önceki odaya yol bulamaz.
public class RoomEntryGate : MonoBehaviour
{
    public int roomIndex = 4;                   // Oda 5 (sayım 0'dan başlar)
    public Door door;                           // arkada kalan giriş kapısı

    void Start()
    {
        CheckpointManager.Instance.RoomChanged += OnRoom;
        CheckpointManager.Instance.RoomRestarted += OnRoom;
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance == null) return;
        CheckpointManager.Instance.RoomChanged -= OnRoom;
        CheckpointManager.Instance.RoomRestarted -= OnRoom;
    }

    void OnRoom(int room)
    {
        if (room == roomIndex) Lock();
    }

    // Oda etkinken kapı başka bir yerden açılırsa yeniden kapat
    void Update()
    {
        if (CheckpointManager.Instance.CurrentRoom == roomIndex && (door.IsOpen || !door.locked)) Lock();
    }

    void Lock()
    {
        door.SetOpen(false);
        door.locked = true;
    }
}
