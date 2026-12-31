using UnityEngine;

// Oda 5'in elektrik panosu: konsola güç verir. Hırsız bozarsa (SabotagePanel) konsol çalışmaz;
// oyuncu E'ye basılı tutarak onarır. Konsoldan uzaktadır: oyuncu ikisini birden koruyamaz.
// Onarılan pano bir süre yeniden bozulamaz. Oda sıfırlanınca sağlam başlar.
public class FusePanel : MonoBehaviour, IHoldInteractable, IProgress
{
    public int roomIndex = 4;                   // Oda 5 (sayım 0'dan başlar)
    public HoldTask repair = new HoldTask { duration = 3f };
    public float protectedTime = 20f;           // onarımdan sonra bu süre bozulamaz (sn)
    public Renderer body;
    public ParticleSystem sparks;               // bozukken saçılan kıvılcımlar
    public Color workingColor = Color.green;
    public Color brokenColor = Color.red;

    public bool Broken { get; private set; }
    public bool CanBeBroken => !Broken && Time.time >= protectedUntil;
    public bool CanInteract => Broken;
    public string Prompt => "Panoyu onar";

    public float Progress => repair.Progress;
    public string ProgressText => Broken ? "Pano bozuk" : "";
    public Color ProgressColor => new Color(1f, 0.6f, 0.1f);

    float protectedUntil;

    void Start()
    {
        CheckpointManager.Instance.RoomRestarted += OnRoomRestarted;
        SetBroken(false);
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null) CheckpointManager.Instance.RoomRestarted -= OnRoomRestarted;
    }

    void Update() => repair.Decay(Time.deltaTime);

    public void Break() => SetBroken(true);

    public void Interact(GameObject who) { }    // tek basış yetmez, basılı tutulur

    public void Hold(float dt)
    {
        repair.Fill(dt);
        if (!repair.Done) return;
        SetBroken(false);
        protectedUntil = Time.time + protectedTime;
    }

    void SetBroken(bool broken)
    {
        Broken = broken;
        repair.Reset();
        body.material.color = broken ? brokenColor : workingColor;
        if (broken) sparks.Play(); else sparks.Stop();
    }

    void OnRoomRestarted(int room)
    {
        if (room != roomIndex) return;
        SetBroken(false);
        protectedUntil = 0f;
    }
}
