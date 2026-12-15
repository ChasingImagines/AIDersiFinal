using UnityEngine;

// Oyuncunun ürettiği ses yarıçapı. Bekçilerin işitme algısı (Hearing) bunu okur (Görev 2).
// Koşarken büyük, yürürken küçük; sessiz yürürken ve dururken sıfırdır.
[RequireComponent(typeof(PlayerController))]
public class PlayerNoise : MonoBehaviour
{
    public float sprintRadius = 10f;
    public float walkRadius = 3f;
    public float sneakRadius = 0f;

    PlayerController pc;
    void Awake() => pc = GetComponent<PlayerController>();

    public float CurrentRadius => pc.Mode switch
    {
        PlayerController.MoveMode.Sprint => sprintRadius,
        PlayerController.MoveMode.Walk => walkRadius,
        PlayerController.MoveMode.Sneak => sneakRadius,
        _ => 0f
    };
}
