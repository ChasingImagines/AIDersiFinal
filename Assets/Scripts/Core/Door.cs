using UnityEngine;
using UnityEngine.AI;

// E ile açılıp kapanan kapı (Hafta 6). Kapalıyken NavMeshObstacle yolu oyar, böylece NavMesh rotayı yeniden hesaplar.
public class Door : MonoBehaviour, IInteractable
{
    public Transform leaf;                  // dönen kanat
    public NavMeshObstacle obstacle;
    public Collider blocker;                // kapalıyken oyuncuyu durdurur
    public bool locked;
    public bool startOpen;
    public float openAngle = 90f;
    public float openSpeed = 4f;

    public bool IsOpen { get; private set; }
    public bool CanInteract => !locked;
    public string Prompt => IsOpen ? "Kapıyı kapat" : "Kapıyı aç";

    Quaternion closedRotation, openRotation;

    void Awake()
    {
        closedRotation = leaf.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        SetOpen(startOpen);
        leaf.localRotation = IsOpen ? openRotation : closedRotation;
    }

    void Update()
    {
        float t = 1f - Mathf.Exp(-openSpeed * Time.deltaTime);      // kare hızından bağımsız yumuşatma
        leaf.localRotation = Quaternion.Slerp(leaf.localRotation, IsOpen ? openRotation : closedRotation, t);
    }

    public void Interact(GameObject who) => SetOpen(!IsOpen);

    public void SetOpen(bool open)
    {
        IsOpen = open;
        obstacle.enabled = !open;           // kapalıyken NavMesh'te delik açar
        blocker.enabled = !open;
    }
}
