// Çıkışa Kaç: cekirdekVar → kacti. Hırsız çıkış noktasına (target) varınca hedefine ulaşır.
// Kaybetme / bitiş ekranı sonraki adımlarda bağlanacak.
public class EscapeToExit : GoapAction
{
    protected override void Define()
    {
        Preconditions.Set("cekirdekVar", true);
        Effects.Set("kacti", true);
    }

    public override void Perform(UnityEngine.GameObject agent) { }
}
