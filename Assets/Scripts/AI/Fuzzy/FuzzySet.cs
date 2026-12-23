using System;

// Bulanık küme (ör. "Yakın"): bir değerin kümeye ne kadar ait olduğunu 0–1 arası verir.
// Şekli yamuktur: left'ten peakLeft'e yükselir, peakRight'a kadar 1'dir, right'ta 0'a iner.
// peakLeft = peakRight ise üçgen olur; left = peakLeft ise sol kenar dik başlar (omuz).
[Serializable]
public class FuzzySet
{
    public string name;
    public float left, peakLeft, peakRight, right;

    public FuzzySet(string name, float left, float peakLeft, float peakRight, float right)
    {
        this.name = name;
        this.left = left;
        this.peakLeft = peakLeft;
        this.peakRight = peakRight;
        this.right = right;
    }

    public float Membership(float x)
    {
        if (x >= peakLeft && x <= peakRight) return 1f;
        if (x <= left || x >= right) return 0f;
        return x < peakLeft ? (x - left) / (peakLeft - left) : (right - x) / (right - peakRight);
    }
}
