using UnityEngine;
using UnityEngine.InputSystem;

// Oyuncu hareketi: Move, Sprint (Shift) ve Crouch (sessiz yürüme) eylemlerini Input System'den okur (Hafta 3).
// Mode, gerçekte ölçülen hıza göre belirlenir: duvara itmek ya da durmak "Idle"dır ve ses çıkarmaz.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public enum MoveMode { Idle, Walk, Sprint, Sneak }

    public InputActionAsset actions;
    [Header("Hız (m/sn)")]
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float sneakSpeed = 2f;
    public float minMoveSpeed = 0.3f;       // bu hızın altı "duruyor" sayılır
    [Header("Diğer")]
    public float turnSpeed = 720f;          // derece/sn
    public float gravity = -20f;
    public float crouchHeight = 1.2f;       // sessiz yürürken gövde yüksekliği
    public float crouchTransitionSpeed = 6f;

    public MoveMode Mode { get; private set; }
    [HideInInspector] public float speedMultiplier = 1f;   // zemin etkisi (ör. çamurda MudZone düşürür)

    CharacterController cc;
    InputAction move, sprint, crouch;
    MoveMode intent;                        // tuşların istediği mod
    float standHeight, verticalVelocity;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        standHeight = cc.height;
        InputActionMap map = actions.FindActionMap("Player", true);
        move = map.FindAction("Move", true);
        sprint = map.FindAction("Sprint", true);
        crouch = map.FindAction("Crouch", true);
    }

    void OnEnable() => actions.FindActionMap("Player").Enable();
    void OnDisable() => actions.FindActionMap("Player").Disable();

    void Update()
    {
        Vector3 direction = CameraRelative(move.ReadValue<Vector2>());
        bool moving = direction.sqrMagnitude > 0.01f;

        if (!moving) intent = MoveMode.Idle;
        else if (crouch.IsPressed()) intent = MoveMode.Sneak;
        else if (sprint.IsPressed()) intent = MoveMode.Sprint;
        else intent = MoveMode.Walk;

        float speed = intent switch
        {
            MoveMode.Sprint => sprintSpeed,
            MoveMode.Sneak => sneakSpeed,
            MoveMode.Walk => walkSpeed,
            _ => 0f
        };

        // Sessiz yürürken gövde alçalır; ayaklar yerde kalır
        float targetHeight = intent == MoveMode.Sneak ? crouchHeight : standHeight;
        cc.height = Mathf.MoveTowards(cc.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        cc.center = new Vector3(0f, -(standHeight - cc.height) * 0.5f, 0f);

        verticalVelocity = cc.isGrounded ? -1f : verticalVelocity + gravity * Time.deltaTime;
        speed *= speedMultiplier;
        cc.Move((direction * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

        // Gerçekten hareket edilmediyse ses çıkmaz
        Vector3 actual = cc.velocity;
        actual.y = 0f;
        Mode = actual.magnitude < minMoveSpeed ? MoveMode.Idle : intent;

        if (moving)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }
    }

    // Girdiyi kameranın baktığı yöne göre dünya yönüne çevirir (Hafta 3, §4.2)
    Vector3 CameraRelative(Vector2 input)
    {
        Transform cam = Camera.main.transform;
        Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
    }

    // Checkpoint'te CharacterController'ı bozmadan ışınlar
    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        cc.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        cc.enabled = true;
        verticalVelocity = 0f;
    }
}
