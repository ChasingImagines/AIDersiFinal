using UnityEngine;

// GOAP eylemi: önkoşullar, etkiler ve maliyet. Ajan eylemin yerine (target) gider,
// duration kadar uğraşır, sonra Perform ile sahnede eylemi yapar ve etkiler dünya durumuna yazılır.
// Önkoşul ve etkiler alt sınıfın Define metodunda kodla yazılır; maliyet, süre ve yer Inspector'dan ayarlanır.
public abstract class GoapAction : MonoBehaviour
{
    public Transform target;                    // eylemin yapılacağı yer
    public float cost = 1f;                     // planlayıcı en ucuz eylem dizisini seçer
    public float duration = 1f;                 // vardıktan sonra eylemin süresi (sn)
    public float reachDistance = 1f;            // hedefe bu kadar yaklaşınca varmış sayılır (m)
    public float blockRadius = 0f;              // >0 ise: oyuncu eylemin yerine bu kadar yakınken eylem engellenmiş sayılır (m)

    public WorldState Preconditions { get; } = new WorldState();
    public WorldState Effects { get; } = new WorldState();
    public virtual string ActionName => GetType().Name;

    public string WorkText = "";               // yapılırken barda yazan yazı
    public float ExtraCost { get; set; }        // ajanın o anki duruma göre eklediği maliyet (ör. oyuncu yakında)
    public float TotalCost => cost + ExtraCost;

    // Sahneye bağlı ek koşul (kart yerinde mi, çekirdek kilitli mi...). Yapılamayan eylem plana alınmaz.
    public virtual bool IsAvailable => true;

    protected virtual void Awake() => Define();

    // Önkoşulları ve etkileri doldurur
    protected abstract void Define();

    // Vardıktan ve süre dolduktan sonra sahnede yapılan iş (kartı almak, kapıyı açmak...)
    public abstract void Perform(GameObject agent);

    // Oda sıfırlanınca eylemin sahnede değiştirdiği şeyi geri koyar
    public virtual void ResetAction() { }
}
