using UnityEngine;
using UnityEngine.AI;
using AIDersiFinal.AI.FSM;
using AIDersiFinal.AI.Perception;
using AIDersiFinal.Core;
using AIDersiFinal.UI.Debug;

namespace AIDersiFinal.NPC.Guard
{
    /// <summary>
    /// Bekçinin beyni: algı (Hearing), hareket (NavMeshAgent) ve karar (StateMachine) burada bağlanır.
    /// Durumlar GuardStates.cs'te. Ayarlar Inspector'dan değişir.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Hearing))]
    public class GuardBrain : MonoBehaviour, IRoomResettable
    {
        public int roomIndex = 1;
        public PatrolRoute route;
        public StateLabel label;

        [Header("Hız")]
        public float patrolSpeed = 2f;
        public float investigateSpeed = 3.5f;
        [Header("Zamanlama (sn) ve mesafe")]
        public float waypointWait = 1f;
        public float lookAroundTime = 3f;
        public float arriveDistance = 0.8f;

        [HideInInspector] public Vector3 suspectPosition;   // en son duyulan sesin yeri
        public NavMeshAgent Agent { get; private set; }
        public Hearing Hearing { get; private set; }
        public int RoomIndex => roomIndex;

        public readonly PatrolState patrol = new PatrolState();
        public readonly SuspiciousState suspicious = new SuspiciousState();
        StateMachine<GuardBrain> fsm;
        Vector3 startPos;

        void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Hearing = GetComponent<Hearing>();
            fsm = new StateMachine<GuardBrain>(this);
            startPos = transform.position;
        }

        void Start() => fsm.ChangeState(patrol);

        void Update()
        {
            fsm.Update();
            label.Show(fsm.Current.Name, fsm.Current == suspicious ? Color.yellow : Color.white);
        }

        /// <summary>Bir ses duyuldu: şüphelenme durumuna geç (zaten şüpheliyse sadece hedef güncellenir).</summary>
        public void Suspect(Vector3 where)
        {
            suspectPosition = where;
            if (fsm.Current != suspicious) fsm.ChangeState(suspicious);
        }

        public void GoPatrol() => fsm.ChangeState(patrol);

        public void ResetToRoomStart()
        {
            Agent.Warp(startPos);
            route.Reset();
            fsm.ChangeState(patrol);
        }
    }
}
