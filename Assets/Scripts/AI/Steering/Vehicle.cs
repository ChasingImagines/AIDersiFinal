using UnityEngine;

// Hareket katmanı: araç modeli (Hafta 2 ve 9). Kuvvet → ivme → hız → konum, adım adım entegrasyon.
// Karar bileşeni her fizik adımında Force'u yazar; bu sınıf onu aynı adımda uygular.
// [DefaultExecutionOrder(100)] sayesinde karar bileşeninin FixedUpdate'i bundan önce çalışır.
// CharacterController varsa onunla yürür (duvarların içinden geçmez), yoksa konumu doğrudan değiştirir.
[DefaultExecutionOrder(100)]
public class Vehicle : MonoBehaviour
{
    [Header("Araç modeli")]
    public float mass = 1f;
    public float maxSpeed = 5f;                 // m/sn
    public float maxForce = 20f;                // N: büyükse keskin döner
    public float minTurnSpeed = 0.1f;           // m/sn: bunun altında yönünü değiştirmez

    [HideInInspector] public Vector3 Force;     // bu adımın direksiyon kuvveti (karar katmanı yazar)

    public Vector3 Velocity { get; private set; }
    public Vector3 Position => transform.position;
    // Gidiş yönü: duruyorsa baktığı yön
    public Vector3 Heading => Velocity.magnitude > minTurnSpeed ? Velocity.normalized : transform.forward;

    CharacterController body;

    void Awake() => body = GetComponent<CharacterController>();

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 force = Vector3.ClampMagnitude(SteeringBehaviors.Flat(Force), maxForce);
        Vector3 acceleration = force / mass;                                        // a = F / m
        Velocity = Vector3.ClampMagnitude(Velocity + acceleration * dt, maxSpeed);  // v = v + a·Δt

        Vector3 step = Velocity * dt;                                               // x = x + v·Δt
        if (body != null)
        {
            body.Move(step);
            Velocity = SteeringBehaviors.Flat(body.velocity);   // engele takıldıysa gerçek hız
        }
        else transform.position += step;

        if (Velocity.magnitude > minTurnSpeed) transform.rotation = Quaternion.LookRotation(Velocity);
    }

    // Hızı ve kuvveti sıfırlar
    public void Stop()
    {
        Velocity = Vector3.zero;
        Force = Vector3.zero;
    }

    // Oda sıfırlanınca CharacterController'ı bozmadan ışınlar
    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        Stop();
        if (body != null) body.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        if (body != null) body.enabled = true;
    }

    // Scene görünümünde hızı mavi çizgiyle göster
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, transform.position + Velocity);
    }
}
