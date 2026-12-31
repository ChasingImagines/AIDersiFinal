using UnityEngine;
using UnityEngine.InputSystem;

// E (Interact) ile etkileşilebilen nesneler bunu uygular (kapı, şalter, konsol...).
public interface IInteractable
{
    bool CanInteract { get; }
    string Prompt { get; }                      // ekranda E'nin yanında yazar ("Kapıyı aç")
    void Interact(GameObject who);
}

// E'ye basılı tutularak yapılan işler (konsol, elektrik panosu): basılı kaldıkça Hold çağrılır.
public interface IHoldInteractable : IInteractable
{
    void Hold(float dt);
}

// E tuşuna basınca menzildeki en yakın IInteractable'ı çalıştırır; basılı tutulan işi bırakılana ya da uzaklaşılana kadar sürdürür.
public class Interactor : MonoBehaviour
{
    public InputActionAsset actions;
    public float range = 2f;

    public IInteractable Target { get; private set; }   // şu an E ile kullanılabilecek nesne (yoksa null)

    InputAction interact;
    IHoldInteractable held;                     // E basılıyken sürdürülen iş
    readonly Collider[] hits = new Collider[16];

    void Awake() => interact = actions.FindActionMap("Player", true).FindAction("Interact", true);

    void Update()
    {
        Target = FindNearest();
        if (interact.WasPressedThisFrame())
        {
            held = Target as IHoldInteractable;
            if (Target != null) Target.Interact(gameObject);
        }
        if (held == null) return;
        if (interact.IsPressed() && held.CanInteract && InRange(held)) held.Hold(Time.deltaTime);
        else held = null;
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

    bool InRange(IInteractable target)
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, range, hits);
        for (int i = 0; i < count; i++)
            if (hits[i].GetComponentInParent<IInteractable>() == target) return true;
        return false;
    }
}
