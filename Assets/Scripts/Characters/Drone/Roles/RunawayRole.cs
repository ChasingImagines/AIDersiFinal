using UnityEngine;

// Oda 3 (Kovalamaca): kaçağın öbür tarafına geçer ve kaçış yönünü kapatır. Kaçak drondan da kaçınır (Runaway.helper),
// ama dron onu yakalayamaz: yakalamak oyuncunun işidir (E).
// Müdahale: kaçak bir engelin arkasına saklanınca o noktayı oyuncuya gösterir.
public class RunawayRole : DroneRole
{
    public Runaway runaway;

    [Header("Yolu kapatma")]
    public float interceptLead = 3f;            // kaçağın kaçış yönünde bu kadar önü (m)
    public float blockRadius = 2.5f;            // kaçak dronun bu kadar yakınına girmek istemez (m)
    public float blockSpeed = 6f;
    public float blockHeight = 1.6f;            // önünü keserken alçalır
    public float minEscapeSpeed = 1f;           // kaçak bundan yavaşsa kaçış yönü güncellenmez (m/sn)
    public float escapeSmoothing = 3f;          // kaçış yönünün yeni yöne dönme hızı

    [Header("Saklandığı yeri gösterme")]
    public float markHeight = 3f;               // üstten gösterir, kaçağı ürkütmez

    Vehicle runawayVehicle;
    Vector3 escapeDirection;                    // yumuşatılmış kaçış yönü

    protected override void Awake()
    {
        base.Awake();
        runawayVehicle = runaway.GetComponent<Vehicle>();
    }

    public override void ResetRole() => escapeDirection = Vector3.zero;

    bool Loose => runaway.isActiveAndEnabled;   // yakalanınca nesne kapanır

    // Kaçak oyuncudan kaçarken dron yolunu kapatır; saklanırken ya da dolaşırken ürkütmez
    public bool Blocking => isActiveAndEnabled && drone.Role == this && Loose && runaway.CurrentMode == Runaway.Mode.Kac;

    // Tek adım yakalamaktır, ara ilerleme yok: süre odaya girişten sayılır, yakalanınca durur
    public override bool TimerPaused => !Loose;

    public override NodeState Work()
    {
        if (!Loose) return NodeState.Failure;
        drone.Motor.MoveTo(InterceptPoint(), blockSpeed, blockHeight);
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

    public override string WarnText => Loose ? "Yaratığı köşeye sıkıştır, E ile yakala" : "";
    public override string Status => !Loose ? "Kaçak yakalandı" : Blocking ? "Yolunu kapatıyor" : "Öbür tarafta bekliyor";
}
