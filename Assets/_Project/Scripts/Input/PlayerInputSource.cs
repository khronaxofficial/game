using UnityEngine;

namespace EchoShift.PlayerInput
{
    /// <summary>
    /// Abstraction over player input so gameplay code never reads devices directly.
    /// <see cref="GameInput"/> implements this with the Unity Input System; automated
    /// tests substitute a fake source, and future Echo playback drives the same
    /// movement contract through its own path.
    /// </summary>
    public abstract class PlayerInputSource : MonoBehaviour
    {
        /// <summary>Movement intent (x = right, y = forward), unnormalized device input.</summary>
        public abstract Vector2 Move { get; }

        /// <summary>Look delta for this frame (mouse pixels / stick units).</summary>
        public abstract Vector2 Look { get; }

        public abstract bool JumpPressedThisFrame { get; }
        public abstract bool SprintHeld { get; }
        public abstract bool CrouchHeld { get; }
        public abstract bool InteractPressedThisFrame { get; }
        public abstract bool RecordPressedThisFrame { get; }
        public abstract bool RewindPressedThisFrame { get; }
        public abstract bool RewindHeld { get; }
        public abstract bool PausePressedThisFrame { get; }
    }
}