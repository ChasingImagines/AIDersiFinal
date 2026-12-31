using UnityEngine;

// Kaçak yaratığın görünen hareketi: jöle gibi ezilip uzar, kaçarken zıplar ve kollarını sallar. Karar vermez.
public class RunawayVisual : MonoBehaviour
{
    public Transform body;
    public Transform[] arms;                // sol, sağ
    public Transform[] eyes;

    public float idleRate = 1.2f;           // dururken saniyedeki sallanma
    public float runRate = 3.5f;            // tam hızda
    public float fullSpeed = 4f;            // m/sn
    public float squash = 0.12f;            // ezilme oranı
    public float hopHeight = 0.15f;         // m
    public float armAngle = 40f;            // derece

    Quaternion[] armRest;
    Vector3 lastPosition;
    float phase, run;                       // run: 0 duruyor, 1 tam hız

    void Awake()
    {
        armRest = System.Array.ConvertAll(arms, a => a.localRotation);
        phase = Random.Range(0f, 2f * Mathf.PI);                // üç kaçak aynı anda sallanmasın
        lastPosition = transform.position;
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;                       // oyun durdu
        float speed = SteeringBehaviors.Flat(transform.position - lastPosition).magnitude / Time.deltaTime;
        lastPosition = transform.position;
        run = Mathf.MoveTowards(run, Mathf.Clamp01(speed / fullSpeed), 4f * Time.deltaTime);
        phase += Mathf.Lerp(idleRate, runRate, run) * 2f * Mathf.PI * Time.deltaTime;

        float wave = Mathf.Sin(phase);
        float stretch = wave * squash * Mathf.Lerp(0.3f, 1f, run);
        body.localScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f);
        body.localPosition = Vector3.up * (Mathf.Max(0f, wave) * hopHeight * run);

        for (int i = 0; i < arms.Length; i++)
        {
            float swing = Mathf.Sin(phase + i * Mathf.PI) * armAngle * Mathf.Lerp(0.2f, 1f, run);
            arms[i].localRotation = Quaternion.AngleAxis(swing, Vector3.forward) * armRest[i];
        }
        foreach (Transform eye in eyes) eye.localScale = Vector3.one * (1f + 0.12f * run * Mathf.Abs(wave));
    }
}
