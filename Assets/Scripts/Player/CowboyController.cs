using UnityEngine;
using Mirror;

namespace CowboySaloon.Player
{
    /// <summary>
    /// Third-person cowboy movement and interaction controller.
    ///
    /// Only the local owner drives input; position/rotation are synced
    /// via NetworkTransformReliable (add that component alongside this one).
    ///
    /// Requires:
    ///   - CharacterController component
    ///   - Animator component (see AnimatorParams below)
    ///   - NetworkTransformReliable component (Mirror)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    public class CowboyController : NetworkBehaviour
    {
        // ──────────────────────────────────────────────
        // Inspector fields
        // ──────────────────────────────────────────────

        [Header("Movement")]
        [SerializeField] private float walkSpeed   = 3.5f;
        [SerializeField] private float runSpeed    = 7.0f;
        [SerializeField] private float turnSpeed   = 720f;   // degrees/sec
        [SerializeField] private float gravity     = -18f;

        [Header("Camera")]
        [SerializeField] private Transform cameraArm;        // CinemachineVirtualCamera or plain follow arm
        [SerializeField] private float mouseSensitivity = 2f;

        [Header("Interaction")]
        [SerializeField] private float interactRange = 2.0f;
        [SerializeField] private LayerMask interactLayerMask;

        [Header("Cosmetics")]
        [SerializeField] private Renderer hatRenderer;
        [SerializeField] private int hatMaterialIndex = 0;

        // ──────────────────────────────────────────────
        // Animator parameter names
        // ──────────────────────────────────────────────

        private static readonly int AnimSpeed    = Animator.StringToHash("Speed");
        private static readonly int AnimIsSeated = Animator.StringToHash("IsSeated");
        private static readonly int AnimDraw     = Animator.StringToHash("Draw");

        // ──────────────────────────────────────────────
        // Private runtime state
        // ──────────────────────────────────────────────

        private CharacterController _cc;
        private Animator            _animator;
        private Vector3             _velocity;
        private float               _cameraPitch;
        private bool                _isSeated;

        // ──────────────────────────────────────────────
        // NetworkBehaviour lifecycle
        // ──────────────────────────────────────────────

        public override void OnStartLocalPlayer()
        {
            // Enable the follow camera only for the local player.
            if (cameraArm != null)
                cameraArm.gameObject.SetActive(true);

            // Lock cursor for mouselook.
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void Awake()
        {
            _cc       = GetComponent<CharacterController>();
            _animator = GetComponent<Animator>();

            // Disable camera for remote players right away (before OnStartLocalPlayer).
            if (cameraArm != null)
                cameraArm.gameObject.SetActive(false);
        }

        // ──────────────────────────────────────────────
        // Update
        // ──────────────────────────────────────────────

        private void Update()
        {
            if (!isLocalPlayer || _isSeated) return;

            HandleMovement();
            HandleMouseLook();
            HandleInteract();
            HandleChat();
        }

        // ──────────────────────────────────────────────
        // Movement
        // ──────────────────────────────────────────────

        private void HandleMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            bool  running = Input.GetKey(KeyCode.LeftShift);
            float speed   = running ? runSpeed : walkSpeed;

            Vector3 input = new Vector3(h, 0f, v).normalized;

            if (input.magnitude > 0.1f)
            {
                // Rotate toward movement direction relative to camera.
                float targetAngle = Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg
                                  + Camera.main.transform.eulerAngles.y;
                float smoothAngle = Mathf.MoveTowardsAngle(
                    transform.eulerAngles.y, targetAngle, turnSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);

                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                _cc.Move(moveDir * speed * Time.deltaTime);
            }

            // Gravity
            if (_cc.isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;

            _velocity.y += gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);

            // Animator
            float animSpeed = input.magnitude * (running ? 1f : 0.5f);
            _animator.SetFloat(AnimSpeed, animSpeed, 0.1f, Time.deltaTime);
        }

        // ──────────────────────────────────────────────
        // Mouse look
        // ──────────────────────────────────────────────

        private void HandleMouseLook()
        {
            if (cameraArm == null) return;

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            _cameraPitch = Mathf.Clamp(_cameraPitch - mouseY, -30f, 60f);
            cameraArm.localEulerAngles = new Vector3(_cameraPitch, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // ──────────────────────────────────────────────
        // Interaction
        // ──────────────────────────────────────────────

        private void HandleInteract()
        {
            if (!Input.GetKeyDown(KeyCode.E)) return;

            if (Physics.SphereCast(transform.position + Vector3.up * 0.8f, 0.3f,
                                   transform.forward, out RaycastHit hit,
                                   interactRange, interactLayerMask))
            {
                var interactable = hit.collider.GetComponentInParent<Saloon.InteractableBase>();
                interactable?.Interact(this);
            }
        }

        // ──────────────────────────────────────────────
        // Chat shortcut  (opens chat box)
        // ──────────────────────────────────────────────

        private void HandleChat()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.T))
                UI.HUDManager.Instance?.FocusChatInput();
        }

        // ──────────────────────────────────────────────
        // Public API
        // ──────────────────────────────────────────────

        /// <summary>Called by BarSeat / furniture to sit the player down.</summary>
        public void Sit(Vector3 position, Quaternion rotation)
        {
            _isSeated = true;
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _animator.SetBool(AnimIsSeated, true);

            Cursor.lockState = CursorLockMode.None;
        }

        /// <summary>Stand up from a seated position.</summary>
        public void StandUp()
        {
            _isSeated = false;
            _cc.enabled = true;
            _animator.SetBool(AnimIsSeated, false);

            Cursor.lockState = CursorLockMode.Locked;
        }

        /// <summary>Trigger the gun-draw animation (used in duel system).</summary>
        public void TriggerDraw() => _animator.SetTrigger(AnimDraw);

        /// <summary>Tint the hat to the given colour (cosmetic sync handled by SaloonNetworkPlayer).</summary>
        public void SetHatColor(Color color)
        {
            if (hatRenderer == null) return;
            Material[] mats = hatRenderer.materials;
            mats[hatMaterialIndex].color = color;
            hatRenderer.materials = mats;
        }
    }
}
