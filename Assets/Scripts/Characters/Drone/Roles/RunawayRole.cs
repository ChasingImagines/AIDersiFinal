using System.Linq;
using UnityEngine;

// Oda 3 (Kovalamaca): odada birkaç kaçak vardır; dron her an oyuncuya en yakın olanla ilgilenir (runaway).
// Onun öbür tarafına geçer ve kaçış yönünü kapatır. Kaçak drondan da kaçınır (Runaway.helper),
// ama dron onu yakalayamaz: yakalamak oyuncunun işidir (E).
// Müdahale: kaçak bir engelin arkasına saklanınca o noktayı oyuncuya gösterir.
public class RunawayRole : DroneRole
{
    public Runaway[] runaways;
    public float switchMargin = 2f;             // başka kaçak bu kadar daha yakın değilse hedef değiştirmez (m)

    [Header("Yolu kapatma")]
    public float interceptLead = 3f;            // kaçağın kaçış yönünde bu kadar önü (m)
    public float blockRadius = 2.5f;            // kaçak dronun bu kadar yakınına girmek istemez (m)
    public float blockSpeed = 6f;
    public float blockHeight = 1.6f;            // önünü keserken alçalır
    public float minEscapeSpeed = 1f;           // kaçak bundan yavaşsa kaçış yönü güncellenmez (m/sn)
    public float escapeSmoothing = 3f;          // kaçış yönünün yeni yöne dönme hızı

    [Header("Saklandığı yeri gösterme")]
    public float markHeight = 3f;               // üstten gösterir, kaçağı ürkütmez

    Runaway runaway;                            // ilgilendiği kaçak
    Vehicle runawayVehicle;
    Vector3 escapeDirection;                    // yumuşatılmış kaçış yönü

    protected override void Awake()
    {
        base.Awake();
        Choose(runaways[0]);
    }

    public override void ResetRole() => Choose(runaways[0]);

    void FixedUpdate()
    {
        if (drone.Role != this || LeftCount == 0) return;
        Runaway nearest = runaways.Where(r => r.isActiveAndEnabled).OrderBy(Distance).First();
        if (nearest != runaway && (!Loose || Distance(nearest) < Distance(runaway) - switchMargin)) Choose(nearest);
    }

    void Choose(Runaway next)
    {
        runaway = next;
        runawayVehicle = next.GetComponent<Vehicle>();
        escapeDirection = Vector3.zero;
    }

    float Distance(Runaway r) => FlatDistance(r.transform.position, player.position);
    int LeftCount => runaways.Count(r => r.isActiveAndEnabled);

    bool Loose => runaway.isActiveAndEnabled;   // yakalanınca nesne kapanır

    // Kaçak oyuncudan kaçarken dron yolunu kapatır; saklanırken ya da dolaşırken ürkütmez
    public bool Blocking => isActiveAndEnabled && drone.Role == this && Loose && runaway.CurrentMode == Runaway.Mode.Kac;

    const float CatchStep = 10f;                // HelpNeed.progressMargin'den büyük: her yakalama ilerleme sayılır

    // Her yakalanan kaçak bir ilerlemedir; hepsi yakalanınca süre durur
    public override float Progress => (runaways.Length - LeftCount) * CatchStep;
    public override bool TimerPaused => LeftCount == 0;

    public override NodeState Work()
    {
        if (!Loose) return NodeState.Failure;
        drone.Motor.MoveTo(InterceptPoint(), blockSpeed, blockHeight);
        drone.View.Inform($"Kalan kaçak: {LeftCount}");
        return NodeState.Running;
    }

    // Kesme noktası: kaçağın kaçış yönünde interceptLead kadar önü, bölgenin içinde
    Vector3 InterceptPoint()
    {
        Vector3 pos = SteeringBehaviors.Flat(runaway.transform.position);
        Vector3 velocity = SteeringBehaviors.Flat(runawayVehicle.Velocity);
        if (escapeDirection == Vector3.zero) escapeDirection = SteeringBehaviors.Flat(pos - player.position).normalized;
        if (velocity.magnitude > minEscapeSpeed)
            escapeDirection = Vector3.Slerp(escapeDirection, velocity.normalized, escapeSmoothing * Time.fixedDeltaTime).normalized;

        Vector3 min = runaway.areaCenter - new Vector3(runaway.areaHalfSize.x, 0f, runaway.areaHalfSize.y);
        Vector3 max = runaway.areaCenter + new Vector3(runaway.areaHalfSize.x, 0f, runaway.areaHalfSize.y);
        Vector3 point = pos + escapeDirection * interceptLead;
        return new Vector3(Mathf.Clamp(point.x, min.x, max.x), 0f, Mathf.Clamp(point.z, min.z, max.z));
    }

    public override NodeState Intervene()
    {
        if (!Loose || runaway.CurrentMode != Runaway.Mode.Saklan) return NodeState.Failure;
        drone.Motor.MoveTo(runaway.Target, blockSpeed, markHeight);
        drone.View.PointAt(runaway.Target, "Burada saklanıyor!");
        return NodeState.Running;
    }

    public override string WarnText => Loose ? $"Köşeye sıkıştır, E ile yakala (kalan: {LeftCount})" : "";
    public override string Status => !Loose ? "Kaçaklar yakalandı" : Blocking ? "Yolunu kapatıyor" : "Öbür tarafta bekliyor";
}
