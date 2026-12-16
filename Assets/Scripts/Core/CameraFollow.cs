using UnityEngine;

// Oyuncuyu yukarıdan, açılı bir kamerayla takip eder.
// Yumuşatma kare hızından bağımsızdır: t = 1 - e^(-k·Δt) (Hafta 3, §5.2).
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 14f, -9f);
    public float sharpness = 8f;            // k: büyük değer = daha sert takip

    void LateUpdate()
    {
        float t = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, target.position + offset, t);
        transform.LookAt(target.position + Vector3.up);
    }
}
