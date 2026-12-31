using UnityEngine;

// Bekçi durumları (Hafta 7 State deseni). Her durum Enter / Execute / Exit yazar.
// Geçişler: Devriye -ses-> Şüphelen, her durum -görür-> Kovala (Global), Kovala -kaybeder-> Ara, Ara/Şüphelen -bitti-> Devriye.

// Global durum: her karede, mevcut durumdan önce çalışır. Oyuncu görüldüyse her durumdan Kovala'ya geçer.
// Oyuncu bekçinin odasından çıktıysa (başka odaya geçtiyse) bekçi belleği siler ve devriyesine döner.
public class GuardGlobal : State<Guard>
{
    public override void Execute(Guard g)
    {
        if (!g.TargetInRoom())
        {
            if (!g.FSM.IsIn(g.patrol))
            {
                g.Vision.Forget();
                g.FSM.ChangeState(g.patrol);
            }
            return;
        }
        if (g.Vision.CanSeeTarget) g.FSM.ChangeState(g.chase);
    }
}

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
        // Ses her durumda tüketilir; ama yalnızca oyuncu bu odadaysa şüphelenir
        if (g.Hearing.TryConsumeSound(out Vector3 pos) && g.TargetInRoom()) { g.Suspect(pos); return; }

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
        g.LookAround();
        timer += Time.deltaTime;
        if (timer >= g.lookAroundTime) g.FSM.ChangeState(g.patrol);
    }

    void GoToSound(Guard g)
    {
        arrived = false;
        g.Agent.SetDestination(g.suspectPosition);
    }
}

// Kovala: oyuncunun gideceği yere koşar (Pursuit) ve gördüğü sürece ateş eder. Yakalama mesafesine girerse oda başarısız olur.
public class GuardChase : State<Guard>
{
    public override string Name => "Kovala";

    public override void Enter(Guard g)
    {
        g.Say(Name, Color.red);
        g.Agent.speed = g.chaseSpeed;
        g.Agent.isStopped = false;
        g.weapon.StartAiming();
    }

    public override void Execute(Guard g)
    {
        if (g.CaughtTarget()) { CheckpointManager.Instance.FailRoom(); return; }

        // loseTime süre boyunca görmezse Ara'ya geçer
        if (Time.time - g.Vision.LastSeenTime > g.loseTime) { g.FSM.ChangeState(g.search); return; }
        g.Agent.SetDestination(g.PursuitPoint());
        if (g.Vision.CanSeeTarget) g.Shoot();
    }
}

// Ara: oyuncuyu en son gördüğü yere gider (duyusal bellek), etrafına bakar. Bellek unutulunca devriyeye döner.
public class GuardSearch : State<Guard>
{
    bool arrived;
    float timer;

    public override string Name => "Ara";

    public override void Enter(Guard g)
    {
        g.Say(Name, new Color(1f, 0.6f, 0f));
        g.Agent.speed = g.investigateSpeed;
        g.Agent.isStopped = false;
        arrived = false;
        g.Agent.SetDestination(g.Vision.LastSeenPosition);
    }

    public override void Execute(Guard g)
    {
        if (!g.Vision.HasMemory) { g.FSM.ChangeState(g.patrol); return; }      // bellek unutuldu

        if (!arrived)
        {
            if (!g.Arrived()) return;
            arrived = true;                             // son görülen yere vardı: dur ve etrafına bak
            timer = 0f;
            g.Agent.ResetPath();
            return;
        }
        g.LookAround();
        timer += Time.deltaTime;
        if (timer >= g.lookAroundTime) g.FSM.ChangeState(g.patrol);
    }
}
