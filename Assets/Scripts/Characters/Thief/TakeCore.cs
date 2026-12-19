// Çekirdeği Al: kasaAcik → cekirdekVar. Enerji çekirdeği (target) kasadan alınır.
// Çekirdek yerinde değilse ya da konsoldan kilitlendiyse yapılamaz.
public class TakeCore : GoapAction
{
    public CoreConsole console;                 // kilitleme konsolu

    protected override void Define()
    {
        Preconditions.Set("kasaAcik", true);
        Effects.Set("cekirdekVar", true);
    }

    public override bool IsAvailable => target.gameObject.activeSelf && (console == null || !console.Locked);

    public override void Perform(UnityEngine.GameObject agent) => target.gameObject.SetActive(false);

    public override void ResetAction() => target.gameObject.SetActive(true);
}
