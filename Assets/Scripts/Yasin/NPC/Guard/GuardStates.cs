using UnityEngine;
using AIDersiFinal.AI.FSM;

namespace AIDersiFinal.NPC.Guard
{
    /// <summary>Devriye: noktadan noktaya gider, her noktada biraz bekler. Ses duyarsa Suspicious'a geçer.</summary>
    public class PatrolState : State<GuardBrain>
    {
        bool waiting;
        float timer;

        public override void Enter(GuardBrain g)
        {
            g.Agent.speed = g.patrolSpeed;
            g.Agent.isStopped = false;
            waiting = false;
            g.Agent.SetDestination(g.route.Current);
        }

        public override void Execute(GuardBrain g)
        {
            if (g.Hearing.TryConsumeSound(out var pos)) { g.Suspect(pos); return; }

            if (!waiting)
            {
                if (Arrived(g)) { waiting = true; timer = 0f; }   // noktaya vardı, beklemeye başla
                return;
            }
            timer += Time.deltaTime;
            if (timer < g.waypointWait) return;
            waiting = false;
            g.route.Next();
            g.Agent.SetDestination(g.route.Current);
        }

        public static bool Arrived(GuardBrain g) =>
            !g.Agent.pathPending && g.Agent.remainingDistance <= g.arriveDistance;
    }

    /// <summary>Şüphelen: duyduğu sesin yerine gider, etrafına bakar, sonra devriyeye döner.</summary>
    public class SuspiciousState : State<GuardBrain>
    {
        bool arrived;
        float timer;

        public override void Enter(GuardBrain g)
        {
            g.Agent.speed = g.investigateSpeed;
            g.Agent.isStopped = false;
            GoToSound(g);
        }

        void GoToSound(GuardBrain g)
        {
            arrived = false;
            g.Agent.SetDestination(g.suspectPosition);
        }

        public override void Execute(GuardBrain g)
        {
            // Yeni bir ses duyulursa hedef güncellenir
            if (g.Hearing.TryConsumeSound(out var pos))
            {
                g.suspectPosition = pos;
                GoToSound(g);
                return;
            }

            if (!arrived)
            {
                if (!PatrolState.Arrived(g)) return;
                arrived = true;                // sesin yerine vardı: dur ve etrafına bak
                timer = 0f;
                g.Agent.ResetPath();
                return;
            }
            timer += Time.deltaTime;
            if (timer >= g.lookAroundTime) g.GoPatrol();
        }
    }
}
