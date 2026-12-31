using UnityEngine;

// Oyuncu bir şeyle etkileşebilecek kadar yakınsa ne yapacağını yazar: "E  Kapıyı aç".
[RequireComponent(typeof(Interactor))]
public class InteractHud : MonoBehaviour
{
    public float bottom = 880f;             // yazının alt kenarı (dron yazısının üstünde kalır)

    Interactor interactor;

    void Awake() => interactor = GetComponent<Interactor>();

    void OnGUI()
    {
        IInteractable target = interactor.Target;
        if (Ui.Covered || target == null) return;
        Ui.Begin();
        string key = target is IHoldInteractable ? "E (basılı tut)" : "E";
        Ui.TextPanel(new Vector2(Ui.Width / 2f, bottom), new Vector2(0.5f, 1f),
                     $"<color=#59D9FF><b>{key}</b></color>   {target.Prompt}", 24, Color.white);
    }
}
