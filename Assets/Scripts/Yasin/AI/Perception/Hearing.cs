using System.Collections.Generic;
using UnityEngine;

namespace AIDersiFinal.AI.Perception
{
    /// <summary>Ses çıkaran her şey (oyuncu adımları vb.) bunu uygular.</summary>
    public interface ISoundSource
    {
        Vector3 Position { get; }
        float Radius { get; }
    }

    /// <summary>Etkin ses kaynaklarının listesi. Hearing bileşenleri buradan okur.</summary>
    public static class NoiseRegistry
    {
        static readonly List<ISoundSource> sources = new List<ISoundSource>();
        public static IReadOnlyList<ISoundSource> Sources => sources;
        public static void Register(ISoundSource s) { if (!sources.Contains(s)) sources.Add(s); }
        public static void Unregister(ISoundSource s) => sources.Remove(s);
    }

    /// <summary>
    /// İşitme algısı: ses kaynağı, kaynağın yarıçapı içindeyse duyulur.
    /// Bekçi ve hırsız aynı bileşeni kullanır. Karar katmanı TryConsumeSound ile okur.
    /// Kontrol her karede değil checkInterval aralığıyla yapılır (performans).
    /// </summary>
    public class Hearing : MonoBehaviour
    {
        [SerializeField] float checkInterval = 0.1f;
        [Tooltip("Ses yarıçapı çarpanı: 1 normal, 0.5 sağır, 2 çok hassas")]
        [SerializeField] float sensitivity = 1f;

        public Vector3 LastHeardPosition { get; private set; }
        public float LastHeardTime { get; private set; } = float.NegativeInfinity;

        bool pending;
        Vector3 pendingPos;
        float timer;

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < checkInterval) return;
            timer = 0f;

            var list = NoiseRegistry.Sources;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                float r = s.Radius * sensitivity;
                if (r <= 0f) continue;
                Vector3 d = s.Position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= r * r)
                {
                    pending = true;
                    pendingPos = s.Position;
                    LastHeardPosition = pendingPos;
                    LastHeardTime = Time.time;
                }
            }
        }

        /// <summary>Yeni bir ses duyulduysa konumunu verir ve bayrağı temizler.</summary>
        public bool TryConsumeSound(out Vector3 position)
        {
            position = pendingPos;
            bool r = pending;
            pending = false;
            return r;
        }
    }
}
