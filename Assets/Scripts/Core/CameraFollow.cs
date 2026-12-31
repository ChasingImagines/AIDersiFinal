using UnityEngine;

// Oyuncuyu yukarıdan, açılı bir kamerayla takip eder.
// Shake: pres inince, oyuncu vurulunca kısa sarsıntı.
// Yumuşatma kare hızından bağımsızdır: t = 1 - e^(-k·Δt) (Hafta 3, §5.2).
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 14f, -9f);
    public float sharpness = 8f;            // k: büyük değer = daha sert takip
    public float shakeFade = 1.2f;          // sarsıntının sönme hızı (m/sn)

    static float shake;                     // o anki sarsıntı genliği (m)
    Vector3 followPosition;

    public static void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void Start()
    {
        shake = 0f;
        followPosition = transform.position;
    }

    void LateUpdate()
    {
        float t = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
        followPosition = Vector3.Lerp(followPosition, target.position + offset, t);
        transform.position = followPosition;
        transform.LookAt(target.position + Vector3.up);
        if (Time.deltaTime <= 0f) return;                       // oyun durdu
        transform.position += Random.insideUnitSphere * shake;
        shake = Mathf.MoveTowards(shake, 0f, shakeFade * Time.deltaTime);
    }
}
