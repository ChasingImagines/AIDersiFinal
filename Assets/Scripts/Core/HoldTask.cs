using System;
using UnityEngine;

// E'ye basılı tutarak yapılan iş: basılı tutuldukça dolar, bırakılınca yavaşça boşalır (konsol, elektrik panosu).
[Serializable]
public class HoldTask
{
    public float duration = 5f;                 // dolması için gereken süre (sn)
    public float decaySpeed = 0.5f;             // bırakılınca boşalma hızı (dolma hızına oranı)

    const float ReleaseDelay = 0.1f;            // bu kadar süredir basılmıyorsa bırakılmış sayılır (sn)

    public float Progress { get; private set; } // 0–1
    public bool Done => Progress >= 1f;

    float lastFill = float.NegativeInfinity;

    public void Fill(float dt)
    {
        lastFill = Time.time;
        Progress = Mathf.Min(1f, Progress + dt / duration);
    }

    public void Decay(float dt)
    {
        if (Done || Time.time - lastFill < ReleaseDelay) return;
        Progress = Mathf.Max(0f, Progress - dt * decaySpeed / duration);
    }

    public void Reset() => Progress = 0f;
}
