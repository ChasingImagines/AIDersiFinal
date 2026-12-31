using UnityEngine;

// İki ayaklı karakterin (teknisyen, hırsız) görünen hareketi: gittiği yol kadar adım atar, kollarını sallar, eğilir. Karar vermez.
public class HumanoidVisual : MonoBehaviour
{
    public Transform body;
    public Transform[] arms;                // sol, sağ
    public Transform[] thighs;
    public Transform[] calves;

    [Header("Yürüyüş")]
    public float strideLength = 2.2f;       // iki adımlık tam döngüde gidilen yol (m)
    public float legAngle = 35f;            // yürürken bacak açılması (derece)
    public float armAngle = 30f;
    public float kneeAngle = 45f;
    public float fullSpeed = 5f;            // bu hızda adımlar tam boydadır (m/sn)
    public float leanAngle = 10f;           // koşarken öne eğilme

    [Header("Eğilme")]
    public float crouchHip = 65f;           // kalçanın ve dizin bükülmesi (derece)
    public float crouchLean = 30f;
    public float thighLength = 0.43f;       // m
    public float calfLength = 0.4f;
    public float crouchSpeed = 6f;

    [HideInInspector] public float crouch;  // hedef: 0 ayakta, 1 eğik (PlayerVisual yazar)

    Vector3 lastPosition, bodyRest;
    Vector3[] thighRest;
    float phase, weight, bend;

    void Awake()
    {
        bodyRest = body.localPosition;
        thighRest = System.Array.ConvertAll(thighs, t => t.localPosition);
        lastPosition = transform.position;
    }

    void LateUpdate()
    {
        float moved = SteeringBehaviors.Flat(transform.position - lastPosition).magnitude;
        lastPosition = transform.position;
        if (Time.deltaTime <= 0f) return;                       // oyun durdu
        phase += moved / strideLength * 2f * Mathf.PI;
        float speed = Mathf.Clamp01(moved / Time.deltaTime / fullSpeed);
        weight = Mathf.MoveTowards(weight, speed > 0.02f ? Mathf.Max(0.5f, speed) : 0f, 6f * Time.deltaTime);
        bend = Mathf.MoveTowards(bend, crouch, crouchSpeed * Time.deltaTime);

        // Diz bükülünce kalça bu kadar alçalır; ayaklar yerde kalır
        float hip = crouchHip * bend * Mathf.Deg2Rad;
        Vector3 drop = Vector3.down * ((thighLength + calfLength) * (1f - Mathf.Cos(hip)));

        body.localPosition = bodyRest + drop + Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * 0.04f * weight);
        body.localRotation = Quaternion.Euler(leanAngle * speed + crouchLean * bend, 0f, 0f);
        for (int i = 0; i < 2; i++) MoveLimb(i, drop);
    }

    // Sağ ve sol yarım döngü farklıdır; kol, aynı taraftaki bacağın tersine sallanır
    void MoveLimb(int i, Vector3 drop)
    {
        float swing = Mathf.Sin(phase + i * Mathf.PI) * weight;
        float knee = Mathf.Max(0f, Mathf.Cos(phase + i * Mathf.PI)) * weight * kneeAngle;   // bacak öne gelirken diz bükülür
        thighs[i].localPosition = thighRest[i] + drop;
        thighs[i].localRotation = Quaternion.Euler(-swing * legAngle - crouchHip * bend, 0f, 0f);
        calves[i].localRotation = Quaternion.Euler(knee + 2f * crouchHip * bend, 0f, 0f);
        arms[i].localRotation = Quaternion.Euler(swing * armAngle - crouchLean * bend, 0f, 0f);
    }
}
