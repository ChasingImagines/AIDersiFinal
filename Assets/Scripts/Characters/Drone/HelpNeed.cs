using UnityEngine;

// Dronun bulanık modülü: oyuncunun yardım ihtiyacını 0–100 arası hesaplar (şartname 3.2).
// Üç girdi iki aşamada birleşir, böylece 3×3×3 = 27 yerine 9 + 9 = 18 kural yeter:
//   1. aşama: can × tehdide uzaklık          → anlık ihtiyaç
//   2. aşama: anlık ihtiyaç × ilerlemesiz süre → yardım ihtiyacı (Value)
// Davranış ağacı Level'a bakar: Orta → Uyarı, Çok → Müdahale.
public class HelpNeed : MonoBehaviour
{
    [Header("Girdiler")]
    public FuzzyVariable health = new FuzzyVariable("Can", 0f, 1f,
        new FuzzySet("Düşük", 0f, 0f, 0.25f, 0.5f),
        new FuzzySet("Orta", 0.25f, 0.5f, 0.5f, 0.75f),
        new FuzzySet("Yüksek", 0.5f, 0.75f, 1f, 1f));
    public FuzzyVariable threat = new FuzzyVariable("Tehdide uzaklık (m)", 0f, 20f,
        new FuzzySet("Yakın", 0f, 0f, 8f, 12f),
        new FuzzySet("Orta", 8f, 12f, 12f, 16f),
        new FuzzySet("Uzak", 12f, 16f, 20f, 20f));
    public FuzzyVariable stuck = new FuzzyVariable("İlerlemesiz süre (sn)", 0f, 60f,
        new FuzzySet("Kısa", 0f, 0f, 10f, 20f),
        new FuzzySet("Orta", 10f, 20f, 20f, 35f),
        new FuzzySet("Uzun", 20f, 35f, 60f, 60f));

    [Header("Çıktı (iki aşamada da aynı kümeler)")]
    public FuzzyVariable need = new FuzzyVariable("Yardım ihtiyacı", 0f, 100f,
        new FuzzySet("Az", 0f, 0f, 20f, 45f),
        new FuzzySet("Orta", 20f, 50f, 50f, 80f),
        new FuzzySet("Çok", 55f, 80f, 100f, 100f));

    [Header("Kurallar (satır: ilk girdi, sütun: ikinci girdi)")]
    public FuzzyLevel[] threatRules =            // sütunlar: Yakın, Orta, Uzak
    {
        FuzzyLevel.Cok, FuzzyLevel.Cok,  FuzzyLevel.Orta,      // can Düşük
        FuzzyLevel.Cok, FuzzyLevel.Orta, FuzzyLevel.Az,        // can Orta
        FuzzyLevel.Cok, FuzzyLevel.Az,   FuzzyLevel.Az,        // can Yüksek
    };
    public FuzzyLevel[] stuckRules =             // sütunlar: Kısa, Orta, Uzun
    {
        FuzzyLevel.Az,   FuzzyLevel.Orta, FuzzyLevel.Cok,      // anlık ihtiyaç Az
        FuzzyLevel.Orta, FuzzyLevel.Orta, FuzzyLevel.Cok,      // anlık ihtiyaç Orta
        FuzzyLevel.Cok,  FuzzyLevel.Cok,  FuzzyLevel.Cok,      // anlık ihtiyaç Çok
    };

    [Header("Eşikler (0–100)")]
    public float warnThreshold = 40f;           // bundan büyükse Orta: Uyarı dalı
    public float interveneThreshold = 65f;      // bundan büyükse Çok: Müdahale dalı
    public float exitMargin = 5f;               // geri düşmek için eşiğin bu kadar altına inmeli (titreme payı)

    [Header("Hesap")]
    public int samples = 50;                    // ağırlık merkezi için örnek sayısı
    public float changeSpeed = 100f;            // değer saniyede en çok bu kadar değişir (ani sıçramaları yumuşatır)
    public float progressMargin = 1f;           // en iyi ilerleme bu kadar geçilirse süre sıfırlanır

    public float Health { get; private set; }
    public float Threat { get; private set; }
    public float Immediate { get; private set; }    // 1. aşamanın çıktısı
    public float Value { get; private set; }        // yardım ihtiyacı
    public FuzzyLevel Level { get; private set; }
    public ProgressTimer Timer { get; } = new ProgressTimer();      // ilerlemesiz geçen süre

    public void Evaluate(float healthRatio, float threatDistance, float dt)
    {
        Health = healthRatio;
        Threat = threatDistance;
        Immediate = FuzzyModule.Evaluate(health, Health, threat, Threat, need, threatRules, samples);
        float result = FuzzyModule.Evaluate(need, Immediate, stuck, Timer.Seconds, need, stuckRules, samples);
        Value = Mathf.MoveTowards(Value, result, changeSpeed * dt);
        Level = LevelOf(Value);
    }

    // "Yakın" kümesinin bittiği uzaklık: tehdit bundan uzaksa hiç yakın sayılmaz (m)
    public float NearLimit => threat.sets[0].right;

    // Eşikler; bulunduğu düzeyden düşmek için exitMargin kadar fazladan inmesi gerekir
    FuzzyLevel LevelOf(float value)
    {
        if (value >= interveneThreshold - (Level == FuzzyLevel.Cok ? exitMargin : 0f)) return FuzzyLevel.Cok;
        if (value >= warnThreshold - (Level != FuzzyLevel.Az ? exitMargin : 0f)) return FuzzyLevel.Orta;
        return FuzzyLevel.Az;
    }

    // Yeni oda ya da yeniden başlama: önceki odanın ihtiyacı taşınmaz
    public void ResetNeed()
    {
        Value = 0f;
        Level = FuzzyLevel.Az;
        Timer.Reset();
    }
}
