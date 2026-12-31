using UnityEngine;

// Bekçi robotun görünen hareketi: gittiği yol kadar bacak atar, ateş edince silahları geri teper. Karar vermez.
// Çapraz bacaklar birlikte adım atar. Adımın yarısında ayak yerde geriye gider, öbür yarısında kalkıp öne gelir.
public class GuardVisual : MonoBehaviour
{
    public Guard guard;
    public Transform body;
    public Transform[] legs;                // sıra: ön sol, ön sağ, arka sol, arka sağ
    public Transform[] guns;

    [Header("Yürüyüş")]
    public float strideLength = 0.9f;       // iki adımlık tam döngüde gidilen yol (m)
    public float swingAngle = 28f;          // bacağın öne ve arkaya açılması (derece)
    public float liftAngle = 22f;           // öne gelirken kalkması (derece)
    public float fullSpeed = 1f;            // bu hızda adımlar tam boydadır (m/sn)
    public float bobHeight = 0.03f;         // gövdenin yaylanması (m)

    [Header("Silah")]
    public float recoilDistance = 0.12f;    // m
    public float recoilTime = 0.25f;        // sn

    Quaternion[] legRest;
    Vector3[] gunRest;
    Vector3 bodyRest, lastPosition;
    float phase, weight;                    // weight: 0 duruyor, 1 tam adım

    void Awake()
    {
        legRest = System.Array.ConvertAll(legs, l => l.localRotation);
        gunRest = System.Array.ConvertAll(guns, g => g.localPosition);
        bodyRest = body.localPosition;
        lastPosition = transform.position;
    }

    void LateUpdate()
    {
        float moved = SteeringBehaviors.Flat(transform.position - lastPosition).magnitude;
        lastPosition = transform.position;
        if (Time.deltaTime <= 0f) return;                       // oyun durdu
        phase += moved / strideLength * 2f * Mathf.PI;
        float target = Mathf.Clamp01(moved / Time.deltaTime / fullSpeed);
        weight = Mathf.MoveTowards(weight, target, 5f * Time.deltaTime);

        for (int i = 0; i < legs.Length; i++) MoveLeg(i);
        body.localPosition = bodyRest + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * bobHeight * weight);
        MoveGuns();
    }

    void MoveLeg(int i)
    {
        bool firstPair = i == 0 || i == 3;                      // ön sol ile arka sağ birlikte
        float p = phase + (firstPair ? 0f : Mathf.PI);
        Vector3 outward = SteeringBehaviors.Flat(legs[i].localPosition).normalized;
        float yaw = -Mathf.Sign(outward.x) * Mathf.Cos(p) * swingAngle * weight;
        float lift = Mathf.Max(0f, -Mathf.Sin(p)) * liftAngle * weight;
        legs[i].localRotation = Quaternion.AngleAxis(yaw, Vector3.up)
                              * Quaternion.AngleAxis(lift, Vector3.Cross(outward, Vector3.up)) * legRest[i];
    }

    void MoveGuns()
    {
        float left = Mathf.Clamp01(1f - (Time.time - guard.weapon.LastShotTime) / recoilTime);
        for (int i = 0; i < guns.Length; i++)
            guns[i].localPosition = gunRest[i] + Vector3.back * (recoilDistance * left);
    }
}
