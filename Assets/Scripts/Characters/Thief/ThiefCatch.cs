using UnityEngine;

// Oyuncu hırsıza yaklaşıp E'ye basınca: çekirdek ondaysa yakalanır ve oda kazanılır;
// değilse sersemler, kartı düşürür ve oyuncuya zaman kazandırır (Thief.Stun).
[RequireComponent(typeof(Thief))]
public class ThiefCatch : MonoBehaviour, IInteractable
{
    Thief thief;

    void Awake() => thief = GetComponent<Thief>();

    public bool CanInteract => thief.HasCore ? !thief.GoalReached : thief.CanBeStunned;
    public string Prompt => thief.HasCore ? "Hırsızı yakala" : "Hırsızı sersemlet";

    public void Interact(GameObject who)
    {
        if (thief.HasCore) thief.GetCaught();
        else thief.Stun();
    }
}
