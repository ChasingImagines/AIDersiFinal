using UnityEngine;

// Çekirdeği Al: kasaAcik → cekirdekVar. Hırsızda bu eylemden iki tane vardır, planlayıcı ucuz olanı seçer:
// needsBrokenConsole işaretliyse konsol bozuk olmalıdır (hızlı ve ucuz); değilse konsol çalışırken söker (yavaş ve pahalı).
// Çekirdek yerinde değilse ya da konsoldan kapatıldıysa yapılamaz.
public class TakeCore : GoapAction
{
    public CoreConsole console;
    public bool needsBrokenConsole;

    public override string ActionName => needsBrokenConsole ? "TakeCore" : "TakeCoreRisky";

    protected override void Define()
    {
        Preconditions.Set("kasaAcik", true);
        if (needsBrokenConsole) Preconditions.Set("konsolBozuk", true);
        Effects.Set("cekirdekVar", true);
    }

    public override bool IsAvailable => target.gameObject.activeSelf && !console.Locked;

    public override void Perform(GameObject agent) => target.gameObject.SetActive(false);

    public override void ResetAction() => target.gameObject.SetActive(true);
}
