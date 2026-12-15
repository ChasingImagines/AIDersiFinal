namespace AIDersiFinal.AI.FSM
{
    public class StateMachine<T>
    {
        readonly T owner;
        public State<T> Current { get; private set; }
        public State<T> Previous { get; private set; }

        public StateMachine(T owner) => this.owner = owner;

        public void ChangeState(State<T> next)
        {
            if (next == null) return;
            Current?.Exit(owner);
            Previous = Current;
            Current = next;
            Current.Enter(owner);
        }

        public void Update() => Current?.Execute(owner);
    }
}
