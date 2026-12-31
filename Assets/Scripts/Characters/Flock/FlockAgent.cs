using System.Collections.Generic;
using UnityEngine;

// Sürü ajanı: ateş böceği (Oda 4). Her ajan aynı kodu çalıştırır; merkezi bir karar verici yoktur.
// Algı:    komşular (uzamsal ızgara) ve tehditlere uzaklık.
// Karar:   tehdit yakınsa kaç, bölge dışındaysa geri dön; yoksa sürü halinde gezin.
// Hareket: Vehicle + ağırlıklı kuvvet toplamı (ayrılma, hizalanma, birleşme, kaçma, gezinme, kaçınma).
// Ağırlıklar ve yarıçaplar Flock bileşeninde durur; Play modunda değiştirince tüm sürü hemen etkilenir.
[RequireComponent(typeof(Vehicle))]
public class FlockAgent : MonoBehaviour
{
    public Color normalColor = new Color(0.3f, 1f, 0.8f);
    public float glow = 2.5f;                   // kuyruğun parlaklığı: 1'in üstü bloom'da ışır
    public Color fleeColor = new Color(1f, 0.4f, 0.2f);  // F1 açıkken kaçan ajan bu renge döner

    [HideInInspector] public Flock flock;               // Flock oluştururken atar

    public Vehicle Vehicle { get; private set; }
    public bool IsFleeing { get; private set; }

    readonly List<Vehicle> neighbors = new List<Vehicle>();
    Vector3 wanderTarget;
    Renderer body;
    MaterialPropertyBlock block;

    void Awake()
    {
        Vehicle = GetComponent<Vehicle>();
        body = GetComponentInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable() => wanderTarget = Vector3.forward;     // Wander onu her adımda daire yarıçapına ölçekler

    void FixedUpdate()
    {
        Flock f = flock;

        // Algı: komşular ve tehditler
        f.FindNeighbors(Vehicle, neighbors);
        Vector3 flee = Vector3.zero;
        IsFleeing = false;
        foreach (Transform threat in f.threats)
        {
            if (threat == null || !threat.gameObject.activeInHierarchy) continue;
            float radius = threat == f.helper ? f.helperFleeRadius : f.fleeRadius;
            if (SteeringBehaviors.Flat(threat.position - Vehicle.Position).magnitude > radius) continue;
            flee += SteeringBehaviors.Flee(Vehicle, threat.position);
            IsFleeing = true;
            if (threat != f.helper) f.ReportChase();
        }

        // Sürü kuvvetleri ayrı ayrı hesaplanır, sonra ağırlıklı toplanır
        Vector3 separation = SteeringBehaviors.Separation(Vehicle, neighbors);
        Vector3 alignment = SteeringBehaviors.Alignment(Vehicle, neighbors);
        Vector3 cohesion = SteeringBehaviors.Cohesion(Vehicle, neighbors);
        Vector3 wander = SteeringBehaviors.Wander(Vehicle, ref wanderTarget, f.wanderRadius, f.wanderDistance, f.wanderJitter);
        Vector3 avoidance = SteeringBehaviors.ObstacleAvoidance(Vehicle, f.feelerLength, f.feelerAngle, f.obstacleMask);
        Vector3 contain = f.OutsideArea(Vehicle.Position) ? SteeringBehaviors.Seek(Vehicle, f.areaCenter) : Vector3.zero;
        // Sürü sakinken şarj alanına girmez; görevi oyuncunun gütmesi tamamlar
        Vector3 avoidZone = f.ShouldAvoidZone(Vehicle.Position)
            ? SteeringBehaviors.Flee(Vehicle, f.zone.transform.position) : Vector3.zero;
        // Tehdit yokken hız gezinme hızına çekilir: sürü yavaşlar, oyuncu onu güdebilir
        Vector3 cruise = IsFleeing ? Vector3.zero : Vehicle.Heading * f.cruiseSpeed - Vehicle.Velocity;

        Vehicle.Force = separation * f.separationWeight
                      + alignment * f.alignmentWeight
                      + cohesion * f.cohesionWeight
                      + flee * f.fleeWeight
                      + wander * f.wanderWeight
                      + cruise * f.cruiseWeight
                      + contain * f.containWeight
                      + avoidZone * f.zoneAvoidWeight
                      + avoidance * f.avoidanceWeight;
    }

    // F1 açıkken kaçan ajanı farklı renkte göster
    void LateUpdate()
    {
        if (body == null) return;
        body.GetPropertyBlock(block);
        block.SetColor("_BaseColor", DebugView.Visible && IsFleeing ? fleeColor * glow : normalColor * glow);
        body.SetPropertyBlock(block);
    }
}
