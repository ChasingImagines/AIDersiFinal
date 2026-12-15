using System;
using UnityEngine;

namespace AIDersiFinal.Player
{
    /// <summary>Oyuncu canı. Yardımcının bulanık mantığı ve arayüz bu değeri okur.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] int maxHealth = 3;
        public int Current { get; private set; }
        public int Max => maxHealth;
        public float Normalized => (float)Current / maxHealth;
        public event Action Died;
        public event Action<int> Changed;

        void Awake() => Current = maxHealth;

        public void Damage(int amount)
        {
            if (Current <= 0) return;
            Current = Mathf.Max(0, Current - amount);
            Changed?.Invoke(Current);
            if (Current == 0) Died?.Invoke();
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            Changed?.Invoke(Current);
        }
    }
}
