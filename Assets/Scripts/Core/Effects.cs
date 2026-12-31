using UnityEngine;

// Bir kez oynayıp biten efektler (namlu ateşi, mermi çarpması, pres tozu). Prefab'lar Resources/Effects klasöründedir;
// Stop Action = Destroy olduğu için işi biten kendini siler. Yalnızca görüntüdür, oyun kuralı içermez.
public static class Effects
{
    public static void Play(string name, Vector3 position) => Play(name, position, Vector3.up);

    // direction: efektin baktığı yön (parçacıklar oraya saçılır)
    public static void Play(string name, Vector3 position, Vector3 direction)
    {
        var prefab = Resources.Load<GameObject>("Effects/" + name);
        Object.Instantiate(prefab, position, Quaternion.LookRotation(direction));
    }
}
