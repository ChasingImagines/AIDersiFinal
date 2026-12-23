using System;
using UnityEngine;

// Oyuncu canı. Yardımcının bulanık mantığı ve arayüz bu değeri okur.
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int Current { get; private set; }
    public float Normalized => (float)Current / maxHealth;     // 0-1 arası
    public event Action Died;

    void Awake() => Current = maxHealth;

    public void Damage(int amount)
    {
        if (Current <= 0) return;
        Current = Mathf.Max(0, Current - amount);
        if (Current == 0) Died?.Invoke();
    }

    public void ResetHealth() => Current = maxHealth;
}
