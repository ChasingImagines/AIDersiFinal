using System;
using UnityEngine;

// Bekçi robotun silahı: nişan alır, sonra aralıklarla mermi atar. Ne zaman ateş edileceğine Kovala durumu karar verir.
// Mermi, oyuncunun mermi varana kadar olacağı yere gider (Pursuit ile aynı tahmin): düz kaçan vurulur, yön değiştiren kurtulur.
[Serializable]
public class GuardWeapon
{
    public float range = 9f;                // bundan uzağa ateş etmez (m)
    public float aimTime = 0.5f;            // görünce ilk atıştan önceki nişan süresi (sn): oyuncunun kaçma payı
    public float fireInterval = 1f;         // atışlar arası süre (sn)
    public int damage = 20;                 // merminin götürdüğü can
    public float bulletSpeed = 18f;         // m/sn
    public float muzzleHeight = 1f;         // merminin çıktığı yükseklik (m)

    public float LastShotTime { get; private set; } = float.NegativeInfinity;   // GuardVisual tepme için okur

    float timer;

    // Yeni hedef: önce nişan al
    public void StartAiming() => timer = aimTime;

    // Oyuncu görünürken her karede çağrılır; süresi gelince ateş eder
    public void Tick(Transform shooter, Transform target, Vector3 targetVelocity)
    {
        timer -= Time.deltaTime;
        float distance = SteeringBehaviors.Flat(target.position - shooter.position).magnitude;
        if (timer > 0f || distance > range) return;
        timer = fireInterval;
        LastShotTime = Time.time;
        Vector3 muzzle = shooter.position;
        muzzle.y = muzzleHeight;
        Vector3 aim = target.position + SteeringBehaviors.Flat(targetVelocity) * (distance / bulletSpeed);
        Effects.Play("MuzzleFlash", muzzle, aim - muzzle);
        Bullet.Fire(shooter, muzzle, aim, bulletSpeed, damage);
    }
}
