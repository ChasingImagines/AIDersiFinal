using System;
using UnityEngine;
using AIDersiFinal.Player;

namespace AIDersiFinal.Core
{
    /// <summary>
    /// Oda bazlı kayıt noktası. Yakalanınca yalnızca mevcut odanın başına dönülür;
    /// odadaki NPC'ler IRoomResettable ile başlangıç durumuna döner.
    /// </summary>
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        [SerializeField] PlayerController player;
        [SerializeField] PlayerHealth health;
        [SerializeField] Transform[] roomSpawns = new Transform[5];

        public int CurrentRoom { get; private set; }
        public int CaughtCount { get; private set; }
        public event Action<int> RoomChanged;
        public event Action<int> RoomRestarted;

        void Awake()
        {
            Instance = this;
            if (health != null) health.Died += OnPlayerDied;
        }

        void Start() => EnterRoom(0);

        public void EnterRoom(int index)
        {
            CurrentRoom = Mathf.Clamp(index, 0, roomSpawns.Length - 1);
            Respawn();
            RoomChanged?.Invoke(CurrentRoom);
        }

        /// <summary>Oyuncu yakalandı / canı bitti / görev başarısız.</summary>
        public void FailRoom()
        {
            CaughtCount++;
            Respawn();
            RoomRestarted?.Invoke(CurrentRoom);
            foreach (var r in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (r is IRoomResettable rr && rr.RoomIndex == CurrentRoom) rr.ResetToRoomStart();
        }

        void OnPlayerDied() => FailRoom();

        void Respawn()
        {
            var s = roomSpawns[CurrentRoom];
            if (s != null && player != null) player.TeleportTo(s.position, s.rotation);
            if (health != null) health.ResetHealth();
        }
    }

    public interface IRoomResettable
    {
        int RoomIndex { get; }
        void ResetToRoomStart();
    }
}
