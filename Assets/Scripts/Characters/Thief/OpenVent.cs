using Unity.AI.Navigation;
using UnityEngine;

// Yan Kapağı Aç (yan plan): önkoşul yok → kasaAcik. Menfez kapağını (cover) söker ve menfezin NavMeshLink'ini açar;
// hırsız menfez kanalından sürünerek kasaya girer. Maliyeti ana plandan yüksektir: planlayıcı bu yolu
// ancak kart ya da ana kapı engellenince seçer.
public class OpenVent : GoapAction
{
    public GameObject cover;                    // menfez kapağı (VentCover)
    public NavMeshLink link;                    // menfez geçişi; kapak sökülene kadar kapalı

    protected override void Define()
    {
        Effects.Set("kasaAcik", true);
    }

    public override void Perform(GameObject agent)
    {
        cover.SetActive(false);
        link.enabled = true;
    }

    // Kapak yerinde, geçiş kapalı başlar
    public override void ResetAction()
    {
        cover.SetActive(true);
        link.enabled = false;
    }
}
