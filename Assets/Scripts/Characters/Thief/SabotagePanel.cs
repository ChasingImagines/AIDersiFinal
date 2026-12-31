using UnityEngine;

// Panoyu Boz: önkoşul yok → konsolBozuk. Elektrik panosunu (panel) bozar, oyuncunun konsolu çalışmaz.
// Sonrasında çekirdek alarmsız ve hızlı sökülür (TakeCore, needsBrokenConsole).
public class SabotagePanel : GoapAction
{
    public FusePanel panel;

    protected override void Define() => Effects.Set("konsolBozuk", true);

    public override bool IsAvailable => panel.CanBeBroken;

    public override void Perform(GameObject agent) => panel.Break();
}
