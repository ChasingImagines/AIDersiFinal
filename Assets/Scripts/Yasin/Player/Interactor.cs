using UnityEngine;
using UnityEngine.InputSystem;

// E (Interact) ile etkileşilebilen nesneler bunu uygular (kapı, şalter, konsol...).
public interface IInteractable
{
    bool CanInteract { get; }
    void Interact(GameObject who);
}

// E tuşuna basınca menzildeki en yakın IInteractable'ı çalıştırır.
public class Interactor : MonoBehaviour
{
    public InputActionAsset actions;
    public float range = 2f;

    InputAction interact;
    readonly Collider[] hits = new Collider[16];

    void Awake() => interact = actions.FindActionMap("Player", true).FindAction("Interact", true);

    void Update()
    {
        if (!interact.WasPressedThisFrame()) return;
        IInteractable target = FindNearest();
        if (target != null) target.Interact(gameObject);
    }

    IInteractable FindNearest()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, range, hits);
        IInteractable best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            IInteractable candidate = hits[i].GetComponentInParent<IInteractable>();
            if (candidate == null || !candidate.CanInteract) continue;
            float d = (hits[i].transform.position - transform.position).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = candidate; }
        }
        return best;
    }
}
