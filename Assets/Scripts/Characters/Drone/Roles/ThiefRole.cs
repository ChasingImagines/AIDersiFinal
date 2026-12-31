using UnityEngine;

// Oda 5 (Hırsız): kartın ya da kasa kapısının başında nöbet tutar. Yeri kendisi seçer: oyuncunun uzağında kalanı korur.
// Oyuncu dronun yanında E'ye basarsa öbür yere geçer. Korunan yer engellenmiş sayılır (Thief.Usable) ve hırsız yeniden plan yapar.
// Menfez ve pano korunamaz: hırsızın hep bir yolu kalır, dron odayı tek başına bitiremez.
// Müdahale: pano bozuksa panoyu, hırsız kasaya girerken konsolu gösterir; bunu nöbet yerinden ayrılmadan yapar.
// Hırsız çekirdekle kaçarken nöbeti bırakıp yolunu keser (hırsız yavaşlar, oyuncu E ile yakalar).
public class ThiefRole : DroneRole
{
    public Thief thief;
    public CoreConsole console;
    public Transform exit;                      // hırsızın kaçtığı yer
    public Transform keyCard;
    public Door vaultDoor;
    public FusePanel panel;
    public float catchRange = 3f;               // hırsız oyuncuya bu kadar yakınken E onu yakalamak içindir (m)

    [Header("Koruma")]
    public float guardRadius = 1.5f;            // nesneye bu kadar yakınken korur (m)
    public float guardHeight = 1.4f;

    [Header("Yol kesme")]
    public float blockDistance = 1f;            // hırsızın çıkış yönünde bu kadar önü (m)
    public float blockRadius = 3f;              // hırsız dronun bu kadar yakınındayken yavaşlar (m)
    [Range(0.1f, 1f)] public float slowMultiplier = 0.4f;
    public float blockHeight = 1.2f;

    public float talkRange = 4f;                // oyuncu bu kadar yakınken E ipucunu gösterir (m)

    Transform post;                             // nöbet tuttuğu nesne

    public override void ResetRole() => post = null;

    bool Active => isActiveAndEnabled && drone.Role == this;
    bool Over => console.Locked || thief.Caught || thief.GoalReached;

    // Hırsız bu iki değeri okur
    public bool IsGuarding(Transform target) =>
        Active && post == target && target != null && FlatDistance(transform.position, target.position) < guardRadius;
    public float ThiefSpeedMultiplier =>
        Active && thief.HasCore && FlatDistance(transform.position, thief.transform.position) < blockRadius ? slowMultiplier : 1f;

    // Tehdit oyuncuya değil çekirdeğedir: hırsız kasadaysa 0, kasaya gidiyorsa girişe uzaklığı, yoksa sonsuz
    public override float ThreatDistance
    {
        get
        {
            if (Over) return float.PositiveInfinity;
            if (console.Ready || thief.HasCore || panel.Broken) return 0f;
            if (ThiefOpeningVault) return FlatDistance(thief.transform.position, thief.CurrentAction.target.position);
            return float.PositiveInfinity;
        }
    }

    // Hırsızın sıradaki GOAP eylemi kasayı açıyor mu? (karta giderken kasanın yanından geçmesi tehdit değildir)
    bool ThiefOpeningVault => thief.CurrentAction != null && thief.CurrentAction.Effects.Get("kasaAcik");

    public override bool TimerPaused => true;   // bu odada beklemek de bir taktiktir

    // E tuşu o an konsol, pano ya da hırsız için gerekiyorsa dron araya girip emir almaz
    bool PlayerNeedsE => console.Ready || thief.HasCore || panel.Broken
        || FlatDistance(thief.transform.position, player.position) < catchRange;

    public override bool CanCommand => !Over && !PlayerNeedsE && Guardable(OtherPost);

    // Oyuncunun emri: öbür yere geç
    public override void Command() => post = OtherPost;

    Transform OtherPost => post == keyCard ? vaultDoor.transform : keyCard;

    // Alınmamış kart ya da hâlâ kapalı kasa kapısı korunabilir
    bool Guardable(Transform t) => t == keyCard ? keyCard.gameObject.activeSelf : t != null && !vaultDoor.IsOpen;

    // Oyuncudan uzak olan: yakındakini oyuncu zaten kendisi koruyabilir
    Transform ChoosePost()
    {
        bool cardFarther = FlatDistance(player.position, keyCard.position) > FlatDistance(player.position, vaultDoor.transform.position);
        Transform far = cardFarther ? keyCard : vaultDoor.transform;
        Transform near = cardFarther ? vaultDoor.transform : keyCard;
        return Guardable(far) ? far : Guardable(near) ? near : null;
    }

    // Nöbet yerine git ve orada kal. Korunacak bir şey kalmadıysa Failure: ağaç oyuncuyu izlemeye geçer.
    public override NodeState Work()
    {
        if (Over) return NodeState.Failure;
        if (!Guardable(post)) post = ChoosePost();
        if (post == null) return NodeState.Failure;
        drone.Motor.MoveTo(post.position, drone.followSpeed, guardHeight);
        bool offer = CanCommand && FlatDistance(transform.position, player.position) < talkRange;
        drone.View.Inform((IsGuarding(post) ? "Nöbetteyim: " : "Nöbete gidiyorum: ") + PostName + (offer ? "\nE: öbür yeri koru" : ""));
        return NodeState.Running;
    }

    string PostName => post == keyCard ? "kart" : "kasa kapısı";

    public override NodeState Intervene()
    {
        if (thief.HasCore) return BlockThief();
        if (panel.Broken) return Show(panel.transform, "Pano bozuldu, onar (E basılı)!");
        if (console.Ready) return Show(console.transform, "Çekirdeği buradan kapat (E basılı)!");
        return NodeState.Failure;
    }

    NodeState BlockThief()
    {
        Vector3 toExit = SteeringBehaviors.Flat(exit.position - thief.transform.position).normalized;
        drone.Motor.MoveTo(thief.transform.position + toExit * blockDistance, drone.followSpeed, blockHeight);
        drone.View.PointAt(thief.transform.position, "Yolunu kestim, yakala (E)!");
        return NodeState.Running;
    }

    // Yeri halkayla işaretler. Nöbeti varsa yerinde kalır, yoksa oraya gider.
    NodeState Show(Transform place, string text)
    {
        if (Work() == NodeState.Failure) drone.Motor.MoveTo(place.position, drone.followSpeed, drone.flyHeight);
        drone.View.PointAt(place.position, text);
        return NodeState.Running;
    }

    public override string WarnText => Over ? "" : panel.Broken ? "Pano bozuldu, konsolda güç yok!" : "Hırsız kasaya giriyor, konsola git!";
    public override string Status => post != null ? $"Nöbet: {PostName}" : "Nöbet yok";
}
