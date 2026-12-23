using UnityEngine;

// Oda 5 (Hırsız): oyuncu dronun yanında E'ye basınca kendisine en yakın nesneyi (kart ya da kasa kapısı) korumaya
// gider. Korunan nesne engellenmiş sayılır (Thief.Usable) ve hırsız yeniden plan yapar. Aynı nesne için ikinci E emri kaldırır.
// Menfez korunamaz: hırsızın hep bir yolu kalır, dron odayı tek başına bitiremez.
// Müdahale: hırsız kasaya girerken konsolu gösterir; çekirdekle kaçarken yolunu keser (hırsız yavaşlar, oyuncu E ile yakalar).
public class ThiefRole : DroneRole
{
    public Thief thief;
    public CoreConsole console;
    public Transform exit;                      // hırsızın kaçtığı yer
    public Transform keyCard;
    public Door vaultDoor;

    [Header("Koruma")]
    public float guardRadius = 1.5f;            // nesneye bu kadar yakınken korur (m)
    public float guardHeight = 1.4f;

    [Header("Yol kesme")]
    public float blockDistance = 1f;            // hırsızın çıkış yönünde bu kadar önü (m)
    public float blockRadius = 3f;              // hırsız dronun bu kadar yakınındayken yavaşlar (m)
    [Range(0.1f, 1f)] public float slowMultiplier = 0.4f;
    public float blockHeight = 1.2f;

    Transform ordered;                          // korunması istenen nesne (null = emir yok)

    public override void ResetRole() => ordered = null;

    bool Active => isActiveAndEnabled && drone.Role == this;
    bool Over => console.Locked || thief.Caught || thief.GoalReached;

    // Hırsız bu iki değeri okur
    public bool IsGuarding(Transform target) =>
        Active && ordered == target && target != null && FlatDistance(transform.position, target.position) < guardRadius;
    public float ThiefSpeedMultiplier =>
        Active && thief.HasCore && FlatDistance(transform.position, thief.transform.position) < blockRadius ? slowMultiplier : 1f;

    // Tehdit oyuncuya değil çekirdeğedir: hırsız kasadaysa 0, kasaya gidiyorsa girişe uzaklığı, yoksa sonsuz
    public override float ThreatDistance
    {
        get
        {
            if (Over) return float.PositiveInfinity;
            if (console.Ready || thief.HasCore) return 0f;
            if (ThiefOpeningVault) return FlatDistance(thief.transform.position, thief.CurrentAction.target.position);
            return float.PositiveInfinity;
        }
    }

    // Hırsızın sıradaki GOAP eylemi kasayı açıyor mu? (karta giderken kasanın yanından geçmesi tehdit değildir)
    bool ThiefOpeningVault => thief.CurrentAction != null && thief.CurrentAction.Effects.Get("kasaAcik");

    public override bool TimerPaused => true;   // bu odada beklemek de bir taktiktir

    // Kasaya girildiyse E tuşu konsolu kilitlemek ya da hırsızı yakalamak içindir; dron araya girip emir almaz
    bool PlayerNeedsE => console.Ready || thief.HasCore;

    public override bool CanCommand => !Over && !PlayerNeedsE && NearestGuardable() != null;

    public override void Command()
    {
        Transform target = NearestGuardable();
        ordered = target == ordered ? null : target;
    }

    // Oyuncuya en yakın korunabilir nesne: alınmamış kart ya da hâlâ kapalı kasa kapısı
    Transform NearestGuardable()
    {
        Transform card = keyCard.gameObject.activeSelf ? keyCard : null;
        Transform door = !vaultDoor.IsOpen ? vaultDoor.transform : null;
        if (card == null || door == null) return card != null ? card : door;
        return FlatDistance(player.position, card.position) < FlatDistance(player.position, door.position) ? card : door;
    }

    string NameOf(Transform t) => t == keyCard ? "kart" : "kasa kapısı";

    // Korunacak şey kalmadı: kart alındı ya da kasa açıldı
    bool OrderIsOver => vaultDoor.IsOpen || ordered == keyCard && !keyCard.gameObject.activeSelf;

    public override NodeState Work()
    {
        if (OrderIsOver) ordered = null;
        if (Over) return NodeState.Failure;
        if (ordered != null)
        {
            drone.Motor.MoveTo(ordered.position, drone.followSpeed, guardHeight);
            drone.View.Inform($"Koruyorum: {NameOf(ordered)}");
            return NodeState.Running;
        }
        if (CanCommand) drone.View.Inform($"E: {NameOf(NearestGuardable())} için nöbet tutayım");
        return NodeState.Failure;               // emir yok: oyuncuyu izle
    }

    public override NodeState Intervene()
    {
        if (thief.HasCore) return BlockThief();
        if (console.Ready) return ShowConsole();
        return NodeState.Failure;
    }

    NodeState BlockThief()
    {
        Vector3 toExit = SteeringBehaviors.Flat(exit.position - thief.transform.position).normalized;
        drone.Motor.MoveTo(thief.transform.position + toExit * blockDistance, drone.followSpeed, blockHeight);
        drone.View.PointAt(thief.transform.position, "Yolunu kestim, yakala (E)!");
        return NodeState.Running;
    }

    NodeState ShowConsole()
    {
        drone.Motor.MoveTo(console.transform.position, drone.followSpeed, drone.flyHeight);
        drone.View.PointAt(console.transform.position, "Çekirdeği buradan kilitle (E)!");
        return NodeState.Running;
    }

    public override string WarnText => Over ? "" : "Hırsız kasaya giriyor, konsola git!";
    public override string Status => ordered != null ? $"Nöbet: {NameOf(ordered)}" : "Emir bekliyor";
}
