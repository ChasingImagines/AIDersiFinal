using UnityEngine;

// Odanın içine yerleşen tetikleyici alan: oyuncu girince checkpoint yöneticisine "bu odadayım" der.
[RequireComponent(typeof(Collider))]
public class RoomTrigger : MonoBehaviour
{
    public int roomIndex;

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() != null) CheckpointManager.Instance.ReachRoom(roomIndex);
    }
}
