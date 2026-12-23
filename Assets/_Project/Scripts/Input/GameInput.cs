using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoShift.PlayerInput
{
    /// <summary>
    /// <see cref="PlayerInputSource"/> implementation backed by the Unity Input System.
    /// Reads the "Player" map of the EchoShiftInput asset. Keyboard + mouse and
    /// gamepad bindings live in the asset, not in code.
    /// </summary>
    public class GameInput : PlayerInputSource
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private InputAction interactAction;
        private InputAction recordAction;
        private InputAction rewindAction;
        private InputAction pauseAction;

        public override Vector2 Move => moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public override Vector2 Look => lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        public override bool JumpPressedThisFrame => jumpAction != null && jumpAction.WasPressedThisFrame();
        public override bool SprintHeld => sprintAction != null && sprintAction.IsPressed();
        public override bool CrouchHeld => crouchAction != null && crouchAction.IsPressed();
        public override bool InteractPressedThisFrame => interactAction != null && interactAction.WasPressedThisFrame();
        public override bool RecordPressedThisFrame => recordAction != null && recordAction.WasPressedThisFrame();
        public override bool RewindPressedThisFrame => rewindAction != null && rewindAction.WasPressedThisFrame();
        public override bool RewindHeld => rewindAction != null && rewindAction.IsPressed();
        public override bool PausePressedThisFrame => pauseAction != null && pauseAction.WasPressedThisFrame();

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogError("[GameInput] No InputActionAsset assigned.", this);
                enabled = false;
                return;
            }

            playerMap = actions.FindActionMap("Player");
            if (playerMap == null)
            {
                Debug.LogError("[GameInput] Input asset has no 'Player' action map.", this);
                enabled = false;
                return;
            }

            moveAction = playerMap.FindAction("Move");
            lookAction = playerMap.FindAction("Look");
            jumpAction = playerMap.FindAction("Jump");
            sprintAction = playerMap.FindAction("Sprint");
            crouchAction = playerMap.FindAction("Crouch");
            interactAction = playerMap.FindAction("Interact");
            recordAction = playerMap.FindAction("Record");
            rewindAction = playerMap.FindAction("Rewind");
            pauseAction = playerMap.FindAction("Pause");

            if (moveAction == null || lookAction == null || jumpAction == null || sprintAction == null
                || crouchAction == null || interactAction == null || recordAction == null
                || rewindAction == null || pauseAction == null)
            {
                Debug.LogError("[GameInput] The 'Player' map is missing one or more expected actions.", this);
                enabled = false;
            }
        }

        private void OnEnable() => playerMap?.Enable();

        private void OnDisable() => playerMap?.Disable();

        /// <summary>Enable or disable the gameplay map (used later by the pause menu).</summary>
        public void SetPlayerMapEnabled(bool enabled)
        {
            if (playerMap == null)
                return;
            if (enabled)
                playerMap.Enable();
            else
                playerMap.Disable();
        }
    }
}