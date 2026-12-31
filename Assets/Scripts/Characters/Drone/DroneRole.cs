using UnityEngine;

// Dronun bir odadaki rolü. Her odanın kuralı ayrı bileşendir; SupportDrone oyuncunun odasındaki rolü seçer.
// Work = davranış ağacının "Görev rolü" dalı, Intervene = "Müdahale" dalı.
// Yapacak iş yoksa Failure dönerler; ağaç o zaman bir sonraki dala geçer.
[RequireComponent(typeof(SupportDrone))]
public abstract class DroneRole : MonoBehaviour
{
    public int roomIndex;                       // Oda 1 = 0

    protected SupportDrone drone;
    protected Transform player;

    protected virtual void Awake()
    {
        drone = GetComponent<SupportDrone>();
        player = drone.player;
    }

    // ---- Bulanık modülün girdileri ----
    public virtual float ThreatDistance => float.PositiveInfinity;      // tehdit yoksa sonsuz
    public virtual float Progress => 0f;                                // büyüdükçe oyuncu hedefe yakın
    public virtual bool TimerPaused => false;                           // true: "ilerlemesiz süre" sayılmaz

    // ---- Davranış ağacının dalları ----
    public abstract NodeState Work();
    public abstract NodeState Intervene();
    public abstract string WarnText { get; }                            // Uyarı dalında söylediği ("" = söyleyecek şey yok)

    public virtual string Status => "";                                 // F1 yazısı
    public virtual void ResetRole() { }                                 // odaya girince ve oda sıfırlanınca

    // ---- Oyuncu dronun yanında E'ye basınca (yalnızca Oda 5) ----
    public virtual bool CanCommand => false;
    public virtual void Command() { }

    protected static float FlatDistance(Vector3 a, Vector3 b) => SteeringBehaviors.Flat(a - b).magnitude;
}
