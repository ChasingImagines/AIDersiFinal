using System;
using UnityEngine;

// Dronun can basması. Ne zaman ve ne hızla basacağını bulanık mantığın "yardım ihtiyacı" (HelpNeed) belirler:
// ihtiyaç startNeed'i geçince başlar, can healUntil'e gelince ya da batarya bitince durur; ihtiyaç büyükse hızlı basar.
// Oyuncunun durması ya da saklanması gerekmez. Batarya sınırlıdır: dron destek olur ama oyuncuyu ölümsüz yapmaz.
[Serializable]
public class DroneHealer
{
    [Range(0f, 1f)] public float healUntil = 0.7f;  // canı en çok bu orana kadar doldurur
    public float startNeed = 25f;                   // yardım ihtiyacı (0–100) bunu geçince başlar
    public float minRate = 4f;                      // ihtiyaç 0 iken saniyede basılan can
    public float maxRate = 10f;                     // ihtiyaç 100 iken
    public float battery = 80f;                     // oda başına basabileceği toplam can

    public float Charge { get; private set; }       // kalan ilk yardım (can)
    public bool Active { get; private set; }

    float pending;                                  // birikmiş, henüz verilmemiş küsurat

    public void Recharge()
    {
        Charge = battery;
        Active = false;
        pending = 0f;
    }

    public void Tick(PlayerHealth health, HelpNeed need, float dt)
    {
        bool possible = Charge > 0f && health.Normalized < healUntil;
        Active = possible && (Active || need.Value >= startNeed);
        if (!Active) return;

        pending += Mathf.Lerp(minRate, maxRate, need.Value / 100f) * dt;
        int amount = Mathf.FloorToInt(Mathf.Min(pending, Charge));
        if (amount == 0 && Charge >= 1f) return;    // tam 1 can birikmedi
        health.Heal(amount);
        pending -= amount;
        Charge = Charge - amount < 1f ? 0f : Charge - amount;
    }
}
