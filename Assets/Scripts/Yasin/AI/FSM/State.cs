// Karar katmanı: State deseni (Hafta 7). T, durumun sahibi olan sınıftır (bekçi için Guard).
public abstract class State<T>
{
    public virtual string Name => GetType().Name;
    public virtual void Enter(T owner) { }          // duruma girerken bir kez
    public abstract void Execute(T owner);          // durumdayken her karede
    public virtual void Exit(T owner) { }           // durumdan çıkarken bir kez
}
