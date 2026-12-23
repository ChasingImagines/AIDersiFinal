using UnityEngine;

// Kural tablosunda çıktı kümesinin adı (sıra, çıktı değişkenindeki küme sırasıyla aynıdır)
public enum FuzzyLevel { Az, Orta, Cok }

// Bulanık çıkarım (Mamdani): iki girdi + kural tablosu → tek sayı.
// 1. Bulanıklaştır: her girdinin her kümeye üyeliği.
// 2. Kurallar: "A = i VE B = j ise çıktı = rules[i, j]". VE = min; aynı çıktıyı veren kurallar max ile birleşir.
// 3. Durulaştır: kırpılmış çıktı kümelerinin birleşiminin ağırlık merkezi.
public static class FuzzyModule
{
    // rules satır satır yazılır: rules[i * (b'nin küme sayısı) + j] = çıktı kümesinin sırası
    public static float Evaluate(FuzzyVariable a, float x, FuzzyVariable b, float y,
                                 FuzzyVariable output, FuzzyLevel[] rules, int samples)
    {
        var strength = new float[output.sets.Length];           // her çıktı kümesinin ateşlenme gücü
        for (int i = 0; i < a.sets.Length; i++)
            for (int j = 0; j < b.sets.Length; j++)
            {
                int result = (int)rules[i * b.sets.Length + j];
                float fire = Mathf.Min(a.Membership(i, x), b.Membership(j, y));
                strength[result] = Mathf.Max(strength[result], fire);
            }
        return Centroid(output, strength, samples);
    }

    // Ağırlık merkezi = Σ(x · üyelik) / Σ(üyelik); çıktı aralığı eşit aralıklı noktalarla örneklenir
    static float Centroid(FuzzyVariable output, float[] strength, int samples)
    {
        float weighted = 0f, total = 0f;
        for (int s = 0; s <= samples; s++)
        {
            float x = Mathf.Lerp(output.min, output.max, s / (float)samples);
            float membership = 0f;
            for (int k = 0; k < strength.Length; k++)
                membership = Mathf.Max(membership, Mathf.Min(strength[k], output.Membership(k, x)));
            weighted += x * membership;
            total += membership;
        }
        return total > 0f ? weighted / total : output.min;
    }
}
