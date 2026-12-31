using System;
using UnityEngine;

// Oyuncu canı. Yardımcının bulanık mantığı ve arayüz bu değeri okur.
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int Current { get; private set; }
    public float Normalized => (float)Current / maxHealth;     // 0-1 arası
    public float LastHitTime { get; private set; } = float.NegativeInfinity;     // PlayerHud kızarma için okur
    public event Action Died;

    void Awake() => Current = maxHealth;

    public void Damage(int amount)
    {
        if (Current <= 0) return;
        LastHitTime = Time.time;
        Current = Mathf.Max(0, Current - amount);
        if (Current == 0) Died?.Invoke();
    }

    public void Heal(int amount) => Current = Mathf.Min(maxHealth, Current + amount);

    public void ResetHealth() => Current = maxHealth;
}
