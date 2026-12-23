using EchoShift.PlayerInput;
using UnityEngine;

namespace EchoShift.Player
{
    /// <summary>
    /// First-person CharacterController movement: walk, sprint, crouch, jump and
    /// gravity. Reads intent from a <see cref="PlayerInputSource"/>; the Echo
    /// playback system (later milestone) will reuse this motor contract.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerInputSource input;
        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform cameraPivot;

        [Tooltip("Layers considered ground by the raycast ground check.")]
        [SerializeField] private LayerMask groundMask = ~0;

        [Tooltip("Raycast tolerance below the capsule bottom; keeps grounding stable at very high frame rates.")]
        [SerializeField] private float groundCheckDistance = 0.1f;

        private CharacterController controller;
        private Vector3 planarVelocity;
        private Vector3 planarSmoothing;
        private float verticalVelocity;
        private float currentHeight;

        /// <summary>True when the capsule reports ground contact this frame.</summary>
        public bool IsGrounded { get; private set; }

        public bool IsCrouching { get; private set; }

        public Vector3 Velocity { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            currentHeight = config != null ? config.StandHeight : controller.height;
            controller.height = currentHeight;
            controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);
        }

        private void Update()
        {
            if (input == null || config == null)
                return;

            bool grounded = CheckGrounded();

            UpdateCrouch(Time.deltaTime);

            Vector3 target = ComputeTargetPlanarVelocity();
            planarVelocity = Vector3.SmoothDamp(
                planarVelocity, target, ref planarSmoothing, config.MoveSmoothing);

            ApplyGravityAndJump(grounded);

            Vector3 motion = (planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            controller.Move(motion);

            IsGrounded = CheckGrounded();
            Velocity = controller.velocity;
        }

        /// <summary>
        /// Teleports the capsule to a recorded pose and clears all motion
        /// state. Used by the rewind system; also the future
        /// checkpoint-restart hook.
        /// </summary>
        public void TeleportTo(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            planarVelocity = Vector3.zero;
            planarSmoothing = Vector3.zero;
            verticalVelocity = 0f;
            controller.enabled = true;
        }

        private Vector3 ComputeTargetPlanarVelocity()
        {
            Vector2 move = input.Move;
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            float speed = input.CrouchHeld ? config.CrouchSpeed
                : input.SprintHeld ? config.SprintSpeed
                : config.WalkSpeed;

            Vector3 wish = transform.right * move.x + transform.forward * move.y;
            if (wish.sqrMagnitude > 1f)
                wish.Normalize();
            return wish * speed;
        }

        /// <summary>
        /// Ground contact is the controller's own report OR a short raycast
        /// below the capsule. The raycast keeps IsGrounded stable at very high
        /// frame rates, where per-frame Move displacements are too small for
        /// PhysX to register contacts and cc.isGrounded flickers. While the
        /// capsule is ascending the raycast is skipped so a fresh jump is never
        /// re-grounded and cancelled by the ground stick force.
        /// </summary>
        private bool CheckGrounded()
        {
            if (controller.isGrounded)
                return true;
            if (verticalVelocity > 0f)
                return false;

            Vector3 bottom = transform.position + controller.center;
            bottom.y -= controller.height * 0.5f;
            return Physics.Raycast(bottom, Vector3.down, groundCheckDistance, groundMask,
                QueryTriggerInteraction.Ignore);
        }

        private void ApplyGravityAndJump(bool grounded)
        {
            if (grounded)
            {
                if (input.JumpPressedThisFrame && !input.CrouchHeld)
                {
                    verticalVelocity = Mathf.Sqrt(2f * -config.Gravity * config.JumpHeight);
                }
                else
                {
                    // Small downward force keeps the capsule glued to slopes and steps.
                    verticalVelocity = -config.GroundStickForce;
                }
            }
            else
            {
                verticalVelocity += config.Gravity * Time.deltaTime;
            }
        }

        private void UpdateCrouch(float deltaTime)
        {
            IsCrouching = input.CrouchHeld;

            // NOTE(M1): standing up under a low ceiling is not blocked yet; the
            // test scene has no low ceilings. Add a capsule overlap check with
            // the level design milestone.
            float targetHeight = IsCrouching ? config.CrouchHeight : config.StandHeight;
            currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, config.HeightChangeSpeed * deltaTime);
            controller.height = currentHeight;
            controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);

            if (cameraPivot != null)
            {
                float eye = IsCrouching ? config.EyeHeightCrouch : config.EyeHeightStand;
                Vector3 local = cameraPivot.localPosition;
                local.y = Mathf.MoveTowards(local.y, eye, config.HeightChangeSpeed * deltaTime);
                cameraPivot.localPosition = local;
            }
        }
    }
}