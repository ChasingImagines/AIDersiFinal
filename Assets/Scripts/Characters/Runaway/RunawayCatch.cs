using UnityEngine;

// Oda 3'ün kuralı: oyuncu kaçağa yaklaşıp E'ye basarsa onu yakalar ve çıkış kapısının kilidi açılır.
// Oda sıfırlanınca kaçak başlangıç noktasına döner, kapı yeniden kilitlenir (Reactor ile aynı kalıp).
// Menzili oyuncunun Interactor bileşeni belirler; kaçağın CharacterController'ı onun bulduğu çarpıştırıcıdır.
[RequireComponent(typeof(Vehicle))]
public class RunawayCatch : MonoBehaviour, IInteractable
{
    public int roomIndex = 2;                   // Oda 3 (sayım 0'dan başlar)
    public Door exitDoor;

    public bool IsCaught { get; private set; }
    public bool CanInteract => !IsCaught;

    Vehicle vehicle;
    Vector3 startPosition;
    Quaternion startRotation;

    void Awake()
    {
        vehicle = GetComponent<Vehicle>();
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        SetCaught(false);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    public void Interact(GameObject who) => SetCaught(true);

    void SetCaught(bool caught)
    {
        IsCaught = caught;
        exitDoor.locked = !caught;
        if (!caught) exitDoor.SetOpen(false);
        vehicle.Stop();
        gameObject.SetActive(!caught);          // yakalanan kaçak sahneden kalkar (karantinaya alındı)
    }

    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        vehicle.TeleportTo(startPosition, startRotation);
        SetCaught(false);
    }
}
