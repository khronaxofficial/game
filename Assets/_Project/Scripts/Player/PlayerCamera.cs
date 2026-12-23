using EchoShift.PlayerInput;
using UnityEngine;

namespace EchoShift.Player
{
    /// <summary>
    /// First-person look: yaw rotates the player body, pitch tilts the camera
    /// pivot, clamped to the configured range. Sensitivity comes from the
    /// shared <see cref="PlayerConfig"/>.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        [SerializeField] private PlayerInputSource input;
        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform body; // yaw target, usually the player root

        private float pitch;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (input == null || config == null)
                return;

            Vector2 look = input.Look * config.LookSensitivity;
            if (body != null)
                body.Rotate(0f, look.x, 0f);

            pitch = Mathf.Clamp(pitch + look.y, -config.MaxPitch, config.MaxPitch);
            transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}