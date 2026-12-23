using System.Collections;
using EchoShift.Interaction;
using EchoShift.Player;
using EchoShift.TimeSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoShift.Tests
{
    public class TimeRecorderTests
    {
        private GameObject floor;
        private GameObject player;
        private FakeInputSource input;
        private TimeRecorder recorder;
        private EchoManager echoManager;

        [SetUp]
        public void SetUp()
        {
            (floor, player, input) = TestRigFactory.CreatePlayerRig();
            (recorder, _, echoManager) = TestRigFactory.CreateTimeRig(player, input);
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
        public IEnumerator StartTake_CapturesSamplesAtConfiguredRate()
        {
            recorder.StartTake();
            yield return new WaitForSeconds(1.05f);

            // 20 Hz -> ~21 samples in 1.05 s (frame-rate tolerant bounds).
            Assert.That(recorder.HasTake, Is.True);
            Assert.That(recorder.Take.SampleCount, Is.GreaterThanOrEqualTo(18));
            Assert.That(recorder.Take.SampleCount, Is.LessThanOrEqualTo(26));
            Assert.That(recorder.TakeDuration, Is.GreaterThan(0.9f));
        }

        [UnityTest]
        public IEnumerator Take_RecordsPlayerMovement()
        {
            recorder.StartTake();
            input.move = Vector2.up; // forward
            yield return new WaitForSeconds(0.8f);
            input.move = Vector2.zero;

            Vector3 start = recorder.Take.SampleAt(0f).position;
            Vector3 end = recorder.Take.SampleAt(recorder.TakeDuration).position;

            Assert.That(end.z - start.z, Is.GreaterThan(1f),
                "The take must capture the player's forward movement");
        }

        [UnityTest]
        public IEnumerator Interactions_AreCapturedAsEvents()
        {
            (GameObject switchGo, SwitchObject sw) = TestRigFactory.CreateSwitchInFrontOf(player);

            // The rig spawns the player above the floor: settle, then re-place
            // the switch on the settled camera ray so the crosshair hits it.
            var body = player.GetComponent<PlayerController>();
            float timeout = Time.time + 3f;
            while (!body.IsGrounded && Time.time < timeout)
                yield return null;
            Camera cam = player.GetComponentInChildren<Camera>();
            switchGo.transform.position = cam.transform.position + cam.transform.forward * 2f;
            Physics.SyncTransforms();
            yield return null; // let TimeRecorder.Start subscribe to the interactor

            recorder.StartTake();
            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;

            Assert.That(sw.IsOn, Is.True);
            Assert.That(recorder.Take.EventCount, Is.EqualTo(1));
            Assert.That(recorder.Take.Events[0].targetId, Is.EqualTo(sw.StableId));
            Assert.That(recorder.Take.Events[0].boolState, Is.True,
                "The event records the resulting switch state");

            Object.Destroy(switchGo);
        }

        [UnityTest]
        public IEnumerator StartTake_DiscardsPreviousTake()
        {
            recorder.StartTake();
            yield return new WaitForSeconds(0.1f);
            int firstCount = recorder.Take.SampleCount;
            Assert.That(firstCount, Is.GreaterThan(1));

            recorder.StartTake();
            yield return null;

            Assert.That(recorder.Take.SampleCount, Is.LessThan(firstCount),
                "Starting a new take clears the previous one");
            Assert.That(recorder.Take.FirstTime, Is.EqualTo(0f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator ClearTake_ResetsRecorder()
        {
            recorder.StartTake();
            yield return new WaitForSeconds(0.1f);
            recorder.ClearTake();

            Assert.That(recorder.HasTake, Is.False);
            Assert.That(recorder.IsRecording, Is.False);
        }
    }
}