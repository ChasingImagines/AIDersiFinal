using System.Linq;
using UnityEngine;

// Oda 3'ün çıkışı: bütün kaçaklar yakalanınca kapının kilidi açılır (SwitchDoor ile aynı kalıp).
// Oda sıfırlanınca kaçaklar geri gelir (RunawayCatch), koşul bozulduğu için kapı da yeniden kilitlenip kapanır.
public class RunawayDoor : MonoBehaviour
{
    public RunawayCatch[] runaways;
    public Door exitDoor;

    public bool AllCaught => runaways.All(r => r.IsCaught);

    void Start() => Lock();

    void Update()
    {
        if (AllCaught) exitDoor.locked = false;
        else if (!exitDoor.locked) Lock();
    }

    void Lock()
    {
        exitDoor.locked = true;
        exitDoor.SetOpen(false);
    }
}
