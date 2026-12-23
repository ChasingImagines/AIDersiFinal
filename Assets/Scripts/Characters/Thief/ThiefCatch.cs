using UnityEngine;

// Oda 5'in ikinci kazanma yolu: oyuncu, çekirdeği taşıyan hırsızı E ile yakalar; çekirdek yerine döner.
// Hırsız çekirdeği almadan yakalanamaz (yoksa oda, hırsızın planı görülmeden biterdi).
[RequireComponent(typeof(Thief))]
public class ThiefCatch : MonoBehaviour, IInteractable
{
    Thief thief;

    void Awake() => thief = GetComponent<Thief>();

    public bool CanInteract => thief.HasCore && !thief.GoalReached;
    public void Interact(GameObject who) => thief.GetCaught();
}
