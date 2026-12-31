using UnityEngine;

// Oda 5'in konsolu: oyuncu E'ye basılı tutup barı doldurunca çekirdek kapanır ve oda kazanılır (GameProgress Locked'a bakar).
// Hırsız kasaya müdahale edince (ana kapıyı ya da menfezi açmaya başlayınca) hazır olur, çekirdeği alınca geç kalınmıştır.
// Elektrik panosu bozuksa çalışmaz. Oda sıfırlanınca başa döner.
public class CoreConsole : MonoBehaviour, IHoldInteractable, IProgress
{
    public int roomIndex = 4;                   // Oda 5 (sayım 0'dan başlar)
    public Thief thief;
    public FusePanel panel;
    public HoldTask shutdown = new HoldTask { duration = 5f };
    public Renderer body;
    public Color idleColor = Color.gray;        // hırsız henüz kasaya dokunmadı
    public Color readyColor = Color.yellow;     // kapatılabilir
    public Color noPowerColor = new Color(0.4f, 0.05f, 0.05f);
    public Color lockedColor = Color.green;     // çekirdek kapatıldı

    public bool Locked { get; private set; }
    public bool Ready => thief.VaultTampered && !thief.HasCore && !thief.Caught;
    public bool CanInteract => !Locked && Ready && !panel.Broken;
    public string Prompt => "Çekirdeği kapat";

    public float Progress => shutdown.Progress;
    public string ProgressText => Locked || !Ready ? "" : panel.Broken ? "GÜÇ YOK: panoyu onar"
        : Progress > 0f ? $"Çekirdek kapanıyor %{Progress * 100f:0}" : "Çekirdeği kapat";
    public Color ProgressColor => new Color(0.1f, 0.7f, 0.9f);

    void Start() => CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update()
    {
        shutdown.Decay(Time.deltaTime);
        body.material.color = Locked ? lockedColor : panel.Broken ? noPowerColor : Ready ? readyColor : idleColor;
    }

    public void Interact(GameObject who) { }    // tek basış yetmez, basılı tutulur

    public void Hold(float dt)
    {
        shutdown.Fill(dt);
        if (shutdown.Done) Locked = true;
    }

    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        Locked = false;
        shutdown.Reset();
    }
}
