using UnityEngine;

namespace EchoShift.Player
{
    /// <summary>
    /// Designer-tunable player parameters, shared by the controller and the camera.
    /// Stored as a ScriptableObject asset so values can be adjusted without
    /// touching scenes, and later swapped per-difficulty or per-level.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Echo Shift/Player Config")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField, Range(1f, 10f)] private float walkSpeed = 4.5f;
        [SerializeField, Range(2f, 15f)] private float sprintSpeed = 7.5f;
        [SerializeField, Range(0.5f, 5f)] private float crouchSpeed = 2.2f;
        [SerializeField, Range(0.1f, 3f)] private float jumpHeight = 1.1f;
        [SerializeField, Range(-50f, -1f)] private float gravity = -19.62f;
        [SerializeField, Range(0f, 10f)] private float groundStickForce = 2f;
        [SerializeField, Range(0.01f, 0.5f)] private float moveSmoothing = 0.08f;

        [Header("Look")]
        [SerializeField, Range(0.01f, 1f)] private float lookSensitivity = 0.15f;
        [SerializeField, Range(10f, 89f)] private float maxPitch = 89f;

        [Header("Crouch")]
        [SerializeField, Range(0.5f, 2f)] private float standHeight = 1.8f;
        [SerializeField, Range(0.5f, 1.5f)] private float crouchHeight = 1.15f;
        [SerializeField, Range(0.1f, 2f)] private float eyeHeightStand = 1.66f;
        [SerializeField, Range(0.1f, 1.5f)] private float eyeHeightCrouch = 1.0f;
        [SerializeField, Range(1f, 20f)] private float heightChangeSpeed = 8f;

        [Header("Interaction")]
        [SerializeField, Range(0.5f, 8f)] private float interactionRange = 3f;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float CrouchSpeed => crouchSpeed;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float GroundStickForce => groundStickForce;
        public float MoveSmoothing => moveSmoothing;
        public float LookSensitivity => lookSensitivity;
        public float MaxPitch => maxPitch;
        public float StandHeight => standHeight;
        public float CrouchHeight => crouchHeight;
        public float EyeHeightStand => eyeHeightStand;
        public float EyeHeightCrouch => eyeHeightCrouch;
        public float HeightChangeSpeed => heightChangeSpeed;
        public float InteractionRange => interactionRange;
    }
}