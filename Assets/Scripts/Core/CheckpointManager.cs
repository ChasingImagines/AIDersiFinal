using System;
using UnityEngine;

// Oda bazlı kayıt noktası. Oyuncu yakalanınca yalnızca mevcut odanın başına dönülür.
// Odadaki NPC'ler RoomRestarted olayına abone olup kendini sıfırlar (örnek: Guard).
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    public PlayerController player;
    public PlayerHealth health;
    public Transform[] roomSpawns;          // her odanın başlangıç noktası

    public int CurrentRoom { get; private set; }
    public int CaughtCount { get; private set; }
    public event Action<int> RoomChanged;
    public event Action<int> RoomRestarted;

    void Awake()
    {
        Instance = this;
        health.Died += FailRoom;
    }

    void Start() => EnterRoom(0);

    public void EnterRoom(int index)
    {
        CurrentRoom = index;
        Respawn();
        RoomChanged?.Invoke(index);
    }

    // Oyuncu yeni bir odaya girdi: kayıt noktası o odaya ilerler (ışınlama yok)
    public void ReachRoom(int index)
    {
        if (index == CurrentRoom) return;
        CurrentRoom = index;
        RoomChanged?.Invoke(index);
    }

    // Oyuncu yakalandı ya da canı bitti
    public void FailRoom()
    {
        CaughtCount++;
        Respawn();
        RoomRestarted?.Invoke(CurrentRoom);
    }

    void Respawn()
    {
        Transform spawn = roomSpawns[CurrentRoom];
        player.TeleportTo(spawn.position, spawn.rotation);
        health.ResetHealth();
    }
}
