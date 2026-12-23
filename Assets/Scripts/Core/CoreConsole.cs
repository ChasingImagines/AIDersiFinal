using UnityEngine;

// Oda 5'in kilitleme konsolu. Hırsız kasaya müdahale edince (ana kapıyı ya da menfezi açmaya başlayınca) hazır olur;
// oyuncu E ile çekirdeği kilitler. Kilitli çekirdeği hırsız alamaz (TakeCore yapılamaz), oda kazanılır.
// Kazanma şimdilik yalnızca durum (Locked) ve log; Bitiş ekranı sonraki adımda bu durumu kullanacak.
// Hırsız çekirdeği aldıysa kilitlemek için geç kalınmıştır. Oda sıfırlanınca kilit açılır.
public class CoreConsole : MonoBehaviour, IInteractable
{
    public int roomIndex = 4;                   // Oda 5 (sayım 0'dan başlar)
    public Thief thief;
    public Renderer body;
    public Color idleColor = Color.gray;        // hırsız henüz kasaya dokunmadı
    public Color readyColor = Color.yellow;     // kilitlenebilir
    public Color lockedColor = Color.green;     // çekirdek kilitli

    public bool Locked { get; private set; }
    public bool Ready => thief.VaultTampered && !thief.HasCore && !thief.Caught;
    public bool CanInteract => !Locked && Ready;

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        Locked = false;
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update() => body.material.color = Locked ? lockedColor : Ready ? readyColor : idleColor;

    public void Interact(GameObject who)
    {
        Locked = true;
        Debug.Log("[Konsol] Çekirdek kilitlendi: hırsız çekirdeği alamaz. Oda 5 kazanıldı.");
    }

    void OnRoomRestarted(int room)
    {
        if (room == roomIndex) Locked = false;
    }
}
