using System.Collections;
using EchoShift.Player;
using EchoShift.PlayerInput;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoShift.Tests
{
    /// <summary>
    /// Movement tests wait on GAME time (WaitForSeconds / accumulated
    /// Time.deltaTime), never on frame counts: batch mode runs with an uncapped
    /// frame rate, so N frames can elapse in a fraction of a game second.
    /// </summary>
    public class PlayerMovementTests
    {
        private GameObject floor;
        private GameObject player;
        private FakeInputSource input;

        [SetUp]
        public void SetUp() => (floor, player, input) = TestRigFactory.CreatePlayerRig();

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(player);
            Object.Destroy(floor);
        }

        [UnityTest]
        public IEnumerator Player_MovesForward_WithMoveInput()
        {
            float startZ = player.transform.position.z;
            input.move = Vector2.up; // forward
            yield return new WaitForSeconds(1.5f);

            Assert.That(player.transform.position.z, Is.GreaterThan(startZ + 2f),
                "Player should have moved forward several metres");
        }

        [UnityTest]
        public IEnumerator Player_StaysGrounded_WithNoInput()
        {
            var controller = player.GetComponent<PlayerController>();
            var cc = player.GetComponent<CharacterController>();
            yield return WaitUntilGrounded(controller, 2f);
            Assert.That(controller.IsGrounded, Is.True,
                $"Never grounded: y={player.transform.position.y:F3} raw={cc.isGrounded} vel={controller.Velocity}");

            // Let the capsule settle, then measure stability relative to the
            // rest height (one skin width above the floor).
            yield return new WaitForSeconds(0.3f);
            float restY = player.transform.position.y;

            // Sample over time: the player must STAY grounded, not touch-and-flicker.
            int ungroundedFrames = 0;
            float maxDrift = 0f;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                if (!controller.IsGrounded)
                    ungroundedFrames++;
                maxDrift = Mathf.Max(maxDrift, Mathf.Abs(player.transform.position.y - restY));
                yield return null;
            }

            Assert.That(ungroundedFrames, Is.EqualTo(0),
                $"Player left the ground {ungroundedFrames} times while idle " +
                $"(y={player.transform.position.y:F3} raw={cc.isGrounded})");
            Assert.That(maxDrift, Is.LessThan(0.05f),
                $"Player height drifted {maxDrift:F3}m while idle (rest y={restY:F3})");
        }

        [UnityTest]
        public IEnumerator Player_Jump_RisesThenLands()
        {
            var controller = player.GetComponent<PlayerController>();
            yield return WaitUntilGrounded(controller, 2f);
            yield return new WaitForSeconds(0.3f); // settle to rest height before measuring
            Assert.That(controller.IsGrounded, Is.True, "Player should start grounded");

            float restY = player.transform.position.y;
            input.jumpPressed = true;
            yield return null;
            input.jumpPressed = false;

            float peakY = restY;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                peakY = Mathf.Max(peakY, player.transform.position.y);
                yield return null;
            }

            Assert.That(peakY, Is.GreaterThan(restY + 0.5f), "Jump should gain height");
            Assert.That(player.transform.position.y, Is.EqualTo(restY).Within(0.1f),
                "Player should land back on the floor");
        }

        [UnityTest]
        public IEnumerator Player_Crouch_LowersCapsule()
        {
            var cc = player.GetComponent<CharacterController>();
            float standHeight = cc.height;
            input.crouchHeld = true;
            yield return new WaitForSeconds(1f);

            Assert.That(cc.height, Is.LessThan(standHeight - 0.3f), "Capsule should shrink while crouching");

            input.crouchHeld = false;
            yield return new WaitForSeconds(1f);
            Assert.That(cc.height, Is.EqualTo(standHeight).Within(0.01f), "Capsule should restore on standing");
        }

        [UnityTest]
        public IEnumerator Player_Sprint_IsFaster_ThanWalk()
        {
            // Warm up to steady state, then measure one second of walking.
            input.move = Vector2.up;
            yield return new WaitForSeconds(1f);

            float walkStart = player.transform.position.z;
            yield return new WaitForSeconds(1f);
            float walkDelta = player.transform.position.z - walkStart;

            // Same measurement window while sprinting.
            input.sprintHeld = true;
            float sprintStart = player.transform.position.z;
            yield return new WaitForSeconds(1f);
            float sprintDelta = player.transform.position.z - sprintStart;

            Assert.That(walkDelta, Is.GreaterThan(2f), "Walk window should show real movement");
            Assert.That(sprintDelta, Is.GreaterThan(walkDelta * 1.2f),
                "Sprint should cover noticeably more distance than walking");
        }

        private static IEnumerator WaitUntilGrounded(PlayerController controller, float timeout)
        {
            for (float t = 0f; t < timeout && !controller.IsGrounded; t += Time.deltaTime)
                yield return null;
        }
    }
}