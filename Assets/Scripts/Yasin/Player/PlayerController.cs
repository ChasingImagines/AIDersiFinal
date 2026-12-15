using UnityEngine;
using UnityEngine.InputSystem;

namespace AIDersiFinal.Player
{
    /// <summary>
    /// Move / Sprint / Crouch / Interact girdilerini Input System'den okur ve oyuncuyu hareket ettirir.
    /// Ses üretimi PlayerNoise'a, etkileşim Interactor'a bırakılmıştır.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public enum MoveMode { Idle, Walk, Sprint, Sneak }

        [SerializeField] InputActionAsset actions;
        [Header("Hız")]
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float sprintSpeed = 7f;
        [SerializeField] float sneakSpeed = 2f;
        [SerializeField] float turnSpeed = 720f;
        [SerializeField] float gravity = -20f;
        [Header("Eğilme")]
        [SerializeField] float crouchHeight = 1.2f;
        [SerializeField] float crouchTransitionSpeed = 6f;

        public MoveMode Mode { get; private set; }
        public Vector3 Velocity { get; private set; }

        CharacterController cc;
        InputAction move, sprint, crouch;
        float verticalVelocity;
        float standHeight;
        Transform cam;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            standHeight = cc.height;
            var map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            sprint = map.FindAction("Sprint", true);
            crouch = map.FindAction("Crouch", true);
            cam = Camera.main != null ? Camera.main.transform : null;
        }

        void OnEnable() => actions.FindActionMap("Player").Enable();
        void OnDisable() => actions.FindActionMap("Player").Disable();

        void Update()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;

            Vector2 input = move.ReadValue<Vector2>();
            Vector3 dir = CameraRelative(input);
            bool moving = dir.sqrMagnitude > 0.01f;

            // Ctrl sessiz yürüme, Shift koşma (sessiz yürüme öncelikli)
            if (!moving) Mode = MoveMode.Idle;
            else if (crouch.IsPressed()) Mode = MoveMode.Sneak;
            else if (sprint.IsPressed()) Mode = MoveMode.Sprint;
            else Mode = MoveMode.Walk;

            float speed = Mode switch
            {
                MoveMode.Sprint => sprintSpeed,
                MoveMode.Sneak => sneakSpeed,
                MoveMode.Walk => walkSpeed,
                _ => 0f
            };

            // Sessiz yürürken gövde alçalır; ayaklar yerde kalır
            float targetH = Mode == MoveMode.Sneak ? crouchHeight : standHeight;
            cc.height = Mathf.MoveTowards(cc.height, targetH, crouchTransitionSpeed * Time.deltaTime);
            cc.center = new Vector3(0f, -(standHeight - cc.height) * 0.5f, 0f);

            verticalVelocity = cc.isGrounded ? -1f : verticalVelocity + gravity * Time.deltaTime;
            Vector3 horizontal = dir * speed;
            cc.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
            Velocity = horizontal;

            if (moving)
            {
                var target = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }
        }

        Vector3 CameraRelative(Vector2 input)
        {
            Vector3 f = cam ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 r = cam ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : Vector3.right;
            return Vector3.ClampMagnitude(f * input.y + r * input.x, 1f);
        }

        /// <summary>Checkpoint'ten dönerken CharacterController'ı bozmadan ışınlar.</summary>
        public void TeleportTo(Vector3 pos, Quaternion rot)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            cc.enabled = true;
            verticalVelocity = 0f;
        }
    }
}
