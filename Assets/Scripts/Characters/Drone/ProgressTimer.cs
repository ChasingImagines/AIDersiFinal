// Oyuncunun ne kadar süredir ilerlemediğini sayar (bulanık modülün üçüncü girdisi).
// progress büyüdükçe oyuncu hedefe yakındır; yeni bir en iyi değere ulaşınca süre sıfırlanır.
public class ProgressTimer
{
    public float Seconds { get; private set; }

    float best = float.NegativeInfinity;

    // margin: en iyi değer bu kadar geçilmezse ilerleme sayılmaz (küçük kıpırdanmalar süreyi sıfırlamasın)
    public void Track(float progress, float margin, float dt)
    {
        Seconds += dt;
        if (progress <= best + margin) return;
        best = progress;
        Seconds = 0f;
    }

    public void Reset()
    {
        best = float.NegativeInfinity;
        Seconds = 0f;
    }
}
