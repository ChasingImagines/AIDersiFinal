using UnityEngine;

// Durum makinesi (Hafta 7). MonoBehaviour değildir; sahibi onu oluşturur ve her karede Update'ini çağırır.
public class StateMachine<T>
{
    readonly T owner;
    public State<T> Current { get; private set; }
    public State<T> Previous { get; private set; }
    public State<T> Global { get; set; }            // her karede, mevcut durumdan önce çalışır

    public StateMachine(T owner) => this.owner = owner;

    public void Update()
    {
        Global?.Execute(owner);
        Current?.Execute(owner);
    }

    public void ChangeState(State<T> next)
    {
        if (next == null || next == Current) return;
        Debug.Log($"[{Time.time:0.0} sn] {owner}: {Current?.Name ?? "-"} → {next.Name}");   // geçiş günlüğü
        Previous = Current;                         // 1. eskiyi sakla
        Current?.Exit(owner);                       // 2. eskiden çık
        Current = next;                             // 3. yeniyi geçerli yap
        Current.Enter(owner);                       // 4. yeniye gir
    }

    public void RevertToPreviousState() => ChangeState(Previous);
    public bool IsIn(State<T> state) => Current == state;
}
