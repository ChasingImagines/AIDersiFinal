using UnityEngine;
using UnityEngine.AI;
using AIDersiFinal.Player;

namespace AIDersiFinal.Core
{
    /// <summary>
    /// E ile açılıp kapanan kapı. Kapalıyken NavMeshObstacle yolu oyar, böylece
    /// NavMesh rotayı yeniden hesaplar (Görev 1).
    /// </summary>
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform leaf;
        [SerializeField] NavMeshObstacle obstacle;
        [SerializeField] Collider blocker;
        [SerializeField] bool locked;
        [SerializeField] bool startOpen;
        [SerializeField] float openAngle = 90f;
        [SerializeField] float openSpeed = 4f;

        public bool IsOpen { get; private set; }
        public string Prompt => locked ? "Kilitli" : IsOpen ? "Kapat (E)" : "Aç (E)";
        public bool CanInteract => !locked;

        Quaternion closedRot, openRot;

        void Awake()
        {
            if (leaf == null) leaf = transform;
            closedRot = leaf.localRotation;
            openRot = closedRot * Quaternion.Euler(0, openAngle, 0);
            SetOpen(startOpen, true);
        }

        void Update()
        {
            var target = IsOpen ? openRot : closedRot;
            leaf.localRotation = Quaternion.Slerp(leaf.localRotation, target, openSpeed * Time.deltaTime);
        }

        public void Interact(GameObject who) => SetOpen(!IsOpen);
        public void Unlock() => locked = false;
        public void Lock() => locked = true;

        public void SetOpen(bool open, bool instant = false)
        {
            IsOpen = open;
            if (obstacle) obstacle.enabled = !open;
            if (blocker) blocker.enabled = !open;
            if (instant && leaf) leaf.localRotation = open ? openRot : closedRot;
        }
    }
}
