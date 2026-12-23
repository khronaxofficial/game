using System.Collections;
using EchoShift.Player;
using EchoShift.TimeSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoShift.Tests
{
    public class RewindTests
    {
        private GameObject floor;
        private GameObject player;
        private FakeInputSource input;
        private TimeRecorder recorder;
        private TimeController controller;
        private EchoManager echoManager;

        [SetUp]
        public void SetUp()
        {
            (floor, player, input) = TestRigFactory.CreatePlayerRig();
            (recorder, controller, echoManager) = TestRigFactory.CreateTimeRig(player, input);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = echoManager.Active.Count - 1; i >= 0; i--)
            {
                EchoPlayback echo = echoManager.Active[i];
                if (echo != null)
                    Object.Destroy(echo.gameObject);
            }
            Object.Destroy(echoManager.gameObject);
            Object.Destroy(player);
            Object.Destroy(floor);
        }

        [UnityTest]
        public IEnumerator RewindHeld_ScrubsPlayerBackward_AndSpawnsEchoOnRelease()
        {
            recorder.StartTake();
            input.move = Vector2.up; // forward
            yield return new WaitForSeconds(1f);
            input.move = Vector2.zero;
            Vector3 endPos = player.transform.position;
            Assert.That(endPos.z, Is.GreaterThan(1f), "Player moved forward during the take");

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.2f); // rewindSpeed 3 -> ~0.6 timeline s back

            Assert.That(controller.IsRewinding, Is.True, "Still scrubbing (take is longer than the scrubbed span)");
            Assert.That(player.transform.position.z, Is.LessThan(endPos.z - 0.5f),
                "The player scrubs backward along the recorded path");
            Assert.That(player.GetComponent<PlayerController>().enabled, Is.False,
                "Normal player systems are frozen during a rewind");

            Vector3 atRelease = player.transform.position;
            input.rewindHeld = false;
            yield return null;

            Assert.That(controller.IsRewinding, Is.False);
            Assert.That(echoManager.ActiveCount, Is.EqualTo(1),
                "Releasing the rewind spawns an Echo from the consumed take");
            Assert.That(player.transform.position.z, Is.EqualTo(atRelease.z).Within(0.15f),
                "The player stays at the rewound position after release");
        }

        [UnityTest]
        public IEnumerator RewindHeld_WithNoTake_IsNoOp()
        {
            input.rewindHeld = true;
            yield return new WaitForSeconds(0.1f);
            input.rewindHeld = false;
            yield return null;

            Assert.That(controller.IsRewinding, Is.False);
            Assert.That(echoManager.ActiveCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Rewind_ToTakeStart_AutoCompletes_AndSpawnsEcho()
        {
            recorder.StartTake();
            input.move = Vector2.up;
            yield return new WaitForSeconds(0.4f);
            input.move = Vector2.zero;

            input.rewindHeld = true;
            // Take ~0.4 s at rewindSpeed 3 -> fully scrubbed in ~0.14 s; hold longer.
            yield return new WaitForSeconds(0.5f);

            Assert.That(controller.IsRewinding, Is.False,
                "Scrubbing all the way to the take start ends the rewind automatically");
            Assert.That(echoManager.ActiveCount, Is.EqualTo(1));
            input.rewindHeld = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecordPressed_ThroughController_StartsTake()
        {
            input.recordPressed = true;
            yield return null;
            input.recordPressed = false;
            yield return new WaitForSeconds(0.1f);

            Assert.That(recorder.HasTake, Is.True);
        }

        [UnityTest]
        public IEnumerator Rewind_ConsumesTake_AndStopsRecording()
        {
            recorder.StartTake();
            input.move = Vector2.up;
            yield return new WaitForSeconds(0.3f);
            input.move = Vector2.zero;

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.1f);
            input.rewindHeld = false;
            yield return null;

            Assert.That(recorder.IsRecording, Is.False, "The take is consumed by the rewind");
            Assert.That(recorder.HasTake, Is.False);
        }
    }
}