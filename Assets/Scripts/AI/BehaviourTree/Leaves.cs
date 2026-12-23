using System;

// Koşul yaprağı: bir soru sorar; evet → Success, hayır → Failure. Running dönmez.
public class ConditionNode : Node
{
    readonly Func<bool> test;

    public ConditionNode(string name, Func<bool> test) : base(name) => this.test = test;

    public override NodeState Tick() => test() ? NodeState.Success : NodeState.Failure;
}

// Eylem yaprağı: bir iş yapar; üç sonuçtan herhangi birini dönebilir.
public class ActionNode : Node
{
    readonly Func<NodeState> action;

    public ActionNode(string name, Func<NodeState> action) : base(name) => this.action = action;

    public override NodeState Tick() => action();
}
