// Kartı Al: önkoşul yok → kartVar. Kart (target) sahneden alınır.
// Kart yerinde değilse yapılamaz; oyuncu kartın yanındaysa (blockRadius) engellenir.
public class TakeKeyCard : GoapAction
{
    protected override void Define()
    {
        Effects.Set("kartVar", true);
    }

    public override bool IsAvailable => target.gameObject.activeSelf;

    public override void Perform(UnityEngine.GameObject agent) => target.gameObject.SetActive(false);

    public override void ResetAction() => target.gameObject.SetActive(true);
}
