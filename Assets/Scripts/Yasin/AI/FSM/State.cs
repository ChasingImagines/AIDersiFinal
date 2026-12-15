namespace AIDersiFinal.AI.FSM
{
    /// <summary>State deseni: her durumun Enter / Execute / Exit metodu vardır.</summary>
    public abstract class State<T>
    {
        public virtual string Name => GetType().Name;
        public virtual void Enter(T owner) { }
        public abstract void Execute(T owner);
        public virtual void Exit(T owner) { }
    }
}
