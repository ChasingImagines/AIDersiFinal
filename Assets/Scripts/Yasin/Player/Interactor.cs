using UnityEngine;
using UnityEngine.InputSystem;

namespace AIDersiFinal.Player
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(GameObject who);
    }

    /// <summary>E (Interact) tuşuna basınca menzildeki en yakın IInteractable'ı çalıştırır.</summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] float range = 2f;
        [SerializeField] LayerMask mask = ~0;

        public IInteractable Current { get; private set; }

        InputAction interact;
        readonly Collider[] hits = new Collider[16];

        void Awake() => interact = actions.FindActionMap("Player", true).FindAction("Interact", true);

        void Update()
        {
            Current = FindNearest();
            if (Current != null && interact.WasPressedThisFrame()) Current.Interact(gameObject);
        }

        IInteractable FindNearest()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position, range, hits, mask, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var it = hits[i].GetComponentInParent<IInteractable>();
                if (it == null || !it.CanInteract) continue;
                float d = (hits[i].transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = it; }
            }
            return best;
        }
    }
}
