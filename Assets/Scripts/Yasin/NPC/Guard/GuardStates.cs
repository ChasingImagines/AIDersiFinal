using UnityEngine;

// Bekçi durumları (Hafta 7 State deseni). Chase ve Search sonra eklenecek.

// Devriye: noktadan noktaya gider, her noktada biraz bekler. Ses duyarsa Şüphelen'e geçer.
public class GuardPatrol : State<Guard>
{
    bool waiting;
    float timer;

    public override string Name => "Devriye";

    public override void Enter(Guard g)
    {
        g.Say(Name, Color.white);
        g.Agent.speed = g.patrolSpeed;
        g.Agent.isStopped = false;
        waiting = false;
        g.Agent.SetDestination(g.route.Current);
    }

    public override void Execute(Guard g)
    {
        if (g.Hearing.TryConsumeSound(out Vector3 pos)) { g.Suspect(pos); return; }

        if (!waiting)
        {
            if (g.Arrived()) { waiting = true; timer = 0f; }      // noktaya vardı: beklemeye başla
            return;
        }
        timer += Time.deltaTime;
        if (timer < g.waypointWait) return;
        waiting = false;
        g.route.Next();
        g.Agent.SetDestination(g.route.Current);
    }
}

// Şüphelen: duyduğu sesin yerine gider, etrafına bakar, sonra devriyeye döner.
public class GuardSuspicious : State<Guard>
{
    bool arrived;
    float timer;

    public override string Name => "Şüphelen";

    public override void Enter(Guard g)
    {
        g.Say(Name, Color.yellow);
        g.Agent.speed = g.investigateSpeed;
        g.Agent.isStopped = false;
        GoToSound(g);
    }

    public override void Execute(Guard g)
    {
        // Yeni bir ses duyulursa hedef güncellenir
        if (g.Hearing.TryConsumeSound(out Vector3 pos))
        {
            g.suspectPosition = pos;
            GoToSound(g);
            return;
        }

        if (!arrived)
        {
            if (!g.Arrived()) return;
            arrived = true;                             // sesin yerine vardı: dur ve etrafına bak
            timer = 0f;
            g.Agent.ResetPath();
            return;
        }
        timer += Time.deltaTime;
        if (timer >= g.lookAroundTime) g.FSM.ChangeState(g.patrol);
    }

    void GoToSound(Guard g)
    {
        arrived = false;
        g.Agent.SetDestination(g.suspectPosition);
    }
}
