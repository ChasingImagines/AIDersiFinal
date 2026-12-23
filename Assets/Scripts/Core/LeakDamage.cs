using UnityEngine;

// Sızıntı zemini oyuncunun canını azaltır (Oda 1). Oyuncunun zeminde olup olmadığını MudZone söyler.
// Kısa yol böylece gerçekten tehlikeli olur ve dronun bulanık mantığına can girdisi üretir.
[RequireComponent(typeof(MudZone))]
public class LeakDamage : MonoBehaviour
{
    public PlayerHealth health;
    public int damage = 4;                      // her vuruşta giden can
    public float interval = 0.5f;               // vuruşlar arası süre (sn)

    MudZone mud;
    float timer;

    void Awake() => mud = GetComponent<MudZone>();

    void Update()
    {
        if (!mud.PlayerInside) { timer = 0f; return; }
        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;
        health.Damage(damage);
    }
}
