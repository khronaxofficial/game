using EchoShift.PlayerInput;
using UnityEngine;

namespace EchoShift.Tests
{
    /// <summary>
    /// Test double for <see cref="PlayerInputSource"/>: tests drive the player
    /// rig without real devices. Set fields before yielding frames.
    /// </summary>
    public class FakeInputSource : PlayerInputSource
    {
        public Vector2 move;
        public Vector2 look;
        public bool jumpPressed;
        public bool sprintHeld;
        public bool crouchHeld;
        public bool interactPressed;
        public bool recordPressed;
        public bool rewindPressed;
        public bool rewindHeld;
        public bool pausePressed;

        public override Vector2 Move => move;
        public override Vector2 Look => look;
        public override bool JumpPressedThisFrame => jumpPressed;
        public override bool SprintHeld => sprintHeld;
        public override bool CrouchHeld => crouchHeld;
        public override bool InteractPressedThisFrame => interactPressed;
        public override bool RecordPressedThisFrame => recordPressed;
        public override bool RewindPressedThisFrame => rewindPressed;
        public override bool RewindHeld => rewindHeld;
        public override bool PausePressedThisFrame => pausePressed;
    }
}