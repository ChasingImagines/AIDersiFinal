using UnityEngine;

// Dronun can basma ışığı: can basarken oyuncuya mavi spot ışık ve huzme tutar, oyuncunun çevresinde parçacık döndürür.
// Yalnızca görüntüdür: ne zaman can basılacağına DroneHealer karar verir, burada healer.Active okunur.
public class HealBeam : MonoBehaviour
{
    public SupportDrone drone;
    public Light spot;
    public Transform shaft;                 // görünen huzme: boyu ve taban yarıçapı 1 olan koni, yerel -Y yönünde uzanır
    public ParticleSystem motes;            // oyuncunun çevresinde dönen parçacıklar
    public float shaftRadius = 0.9f;        // huzmenin oyuncudaki yarıçapı (m)
    public float feetOffset = 1f;           // oyuncunun merkezinden ayağına (m)
    public float fadeSpeed = 4f;            // ışığın açılıp kapanma hızı
    public float holdTime = 0.8f;           // can basma kesilince bu kadar daha açık kalır (sn): sınırda kırpışmaz

    float power, fullIntensity;             // power: 0 kapalı, 1 tam açık
    float lastHeal = float.NegativeInfinity;

    void Awake()
    {
        fullIntensity = spot.intensity;
        Apply();
    }

    void LateUpdate()
    {
        if (drone.healer.Active) lastHeal = Time.time;
        bool healing = Time.time - lastHeal < holdTime;
        power = Mathf.MoveTowards(power, healing ? 1f : 0f, fadeSpeed * Time.deltaTime);
        if (healing && !motes.isEmitting) motes.Play();
        if (!healing && motes.isEmitting) motes.Stop();
        Apply();
    }

    // Işığı ve huzmeyi drondan oyuncunun ayağına çevirir, parçacıkları oyuncuya taşır
    void Apply()
    {
        Vector3 feet = drone.player.position + Vector3.down * feetOffset;
        Vector3 toFeet = feet - transform.position;
        spot.enabled = power > 0f;
        spot.intensity = fullIntensity * power;
        spot.transform.rotation = Quaternion.LookRotation(toFeet);
        shaft.gameObject.SetActive(power > 0f);
        shaft.rotation = Quaternion.FromToRotation(Vector3.down, toFeet);
        shaft.localScale = new Vector3(shaftRadius * power, toFeet.magnitude, shaftRadius * power);
        motes.transform.position = feet;
    }
}
