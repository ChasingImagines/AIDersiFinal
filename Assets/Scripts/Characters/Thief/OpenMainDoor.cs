using UnityEngine;

// Ana Kapıyı Aç: kartVar → kasaAcik. Kasa kapısının (target üzerindeki Door) kilidini kartla açar ve kapıyı açar.
// Kart okuyucuda kalır (kartVar → false): oyuncu kapıyı sonra kapatırsa hırsız bu yoldan bir daha giremez.
// Kapı açılınca NavMeshObstacle kapanır, kasanın içine yol açılır.
public class OpenMainDoor : GoapAction
{
    Door door;

    protected override void Awake()
    {
        base.Awake();
        door = target.GetComponent<Door>();
    }

    protected override void Define()
    {
        Preconditions.Set("kartVar", true);
        Effects.Set("kasaAcik", true);
        Effects.Set("kartVar", false);
    }

    public override void Perform(GameObject agent)
    {
        door.locked = false;
        door.SetOpen(true);
    }

    // Kasa kapısı kapalı ve kilitli başlar
    public override void ResetAction()
    {
        door.SetOpen(false);
        door.locked = true;
    }
}
