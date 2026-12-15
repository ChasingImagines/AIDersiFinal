using UnityEngine;

namespace AIDersiFinal.Player
{
    /// <summary>
    /// Oyuncunun ürettiği ses yarıçapı. Bekçilerin işitme algısı bu değeri okur (Görev 2).
    /// Koşarken büyük, yürürken küçük, sessiz yürürken ve dururken sıfırdır.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerNoise : MonoBehaviour
    {
        [SerializeField] float sprintRadius = 10f;
        [SerializeField] float walkRadius = 3f;
        [SerializeField] float sneakRadius = 0f;

        PlayerController pc;
        void Awake() => pc = GetComponent<PlayerController>();

        public float CurrentRadius => pc.Mode switch
        {
            PlayerController.MoveMode.Sprint => sprintRadius,
            PlayerController.MoveMode.Walk => walkRadius,
            PlayerController.MoveMode.Sneak => sneakRadius,
            _ => 0f
        };

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, sprintRadius);
        }
    }
}
