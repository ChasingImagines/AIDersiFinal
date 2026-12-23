using System;
using UnityEngine;

// Bulanık değişken (ör. "Tehdide uzaklık"): değer aralığı ve dilsel terimleri (Yakın, Orta, Uzak).
[Serializable]
public class FuzzyVariable
{
    public string name;
    public float min, max;
    public FuzzySet[] sets;

    public FuzzyVariable(string name, float min, float max, params FuzzySet[] sets)
    {
        this.name = name;
        this.min = min;
        this.max = max;
        this.sets = sets;
    }

    // Bulanıklaştırma: değerin i. kümeye üyeliği. Aralık dışındaki değer (ör. sonsuz uzaklık) kenara çekilir.
    public float Membership(int i, float x) => sets[i].Membership(Mathf.Clamp(x, min, max));
}
