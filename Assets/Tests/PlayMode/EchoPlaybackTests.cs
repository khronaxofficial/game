using System.Collections;
using EchoShift.Environment;
using EchoShift.Interaction;
using EchoShift.Player;
using EchoShift.TimeSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoShift.Tests
{
    public class EchoPlaybackTests
    {
        private GameObject floor;
        private GameObject player;
        private FakeInputSource input;
        private TimeRecorder recorder;
        private TimeController controller;
        private EchoManager echoManager;
        private GameObject switchGo;
        private SwitchObject switchObject;
        private GameObject doorGo;

        [SetUp]
        public void SetUp()
        {
            (floor, player, input) = TestRigFactory.CreatePlayerRig();
            (recorder, controller, echoManager) = TestRigFactory.CreateTimeRig(player, input);
            (switchGo, switchObject) = TestRigFactory.CreateSwitchInFrontOf(player);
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
            Object.Destroy(switchGo);
            if (doorGo != null)
                Object.Destroy(doorGo);
        }

        /// <summary>
        /// Records: 1 s idle -> flip the switch -> 0.3 s idle. The rig spawns
        /// the player 1.5 m above the floor, so we settle first and re-place
        /// the switch on the settled camera ray (otherwise the crosshair
        /// misses it after landing).
        /// </summary>
        private IEnumerator RecordSwitchOnTake()
        {
            yield return WaitForGrounded();
            Camera cam = player.GetComponentInChildren<Camera>();
            switchGo.transform.position = cam.transform.position + cam.transform.forward * 2f;
            Physics.SyncTransforms();
            yield return null; // let TimeRecorder.Start subscribe to the interactor

            recorder.StartTake();
            yield return new WaitForSeconds(1f);
            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;
            yield return new WaitForSeconds(0.3f);
            Assert.That(switchObject.IsOn, Is.True);
        }

        private IEnumerator WaitForGrounded()
        {
            var body = player.GetComponent<PlayerController>();
            float timeout = Time.time + 3f;
            while (!body.IsGrounded && Time.time < timeout)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Echo_ReplaysRecordedPath()
        {
            recorder.StartTake();
            input.move = Vector2.right; // strafe away from the switch
            yield return new WaitForSeconds(0.8f);
            input.move = Vector2.zero;

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.15f); // cursor ~0.35 s back
            input.rewindHeld = false;
            yield return null;

            Assert.That(echoManager.ActiveCount, Is.EqualTo(1));
            EchoPlayback echo = echoManager.Active[0];
            float startX = echo.transform.position.x;

            yield return new WaitForSeconds(0.5f);

            Assert.That(echo.transform.position.x - startX, Is.GreaterThan(0.5f),
                "The Echo travels along the recorded strafe path");
        }

        [UnityTest]
        public IEnumerator Echo_Replay_KeepsSwitchOn_WhenAlreadyOn()
        {
            yield return RecordSwitchOnTake();

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.2f); // cursor ~0.7 s, before the ~1.05 s event
            Assert.That(controller.IsRewinding, Is.True);
            input.rewindHeld = false;
            yield return null; // rewind ends, Echo spawns

            // The switch is still ON (state persists across rewind). The Echo
            // replays "set ON"; a blind toggle would wrongly flip it OFF.
            yield return new WaitForSeconds(0.7f);

            Assert.That(switchObject.IsOn, Is.True,
                "Echo replay must restore the recorded outcome, not toggle an already-ON switch off");
        }

        [UnityTest]
        public IEnumerator Echo_Replay_RestoresSwitchOn_WhenResetOff()
        {
            yield return RecordSwitchOnTake();

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.2f);
            switchObject.SetState(false); // simulate the puzzle resetting
            Assert.That(switchObject.IsOn, Is.False);
            input.rewindHeld = false;
            yield return null;

            yield return new WaitForSeconds(0.7f);

            Assert.That(switchObject.IsOn, Is.True,
                "The Echo must turn the switch back ON, restoring the recorded state");
        }

        [UnityTest]
        public IEnumerator Echo_SwitchReplay_OpensWiredSlidingDoor()
        {
            // Wire a door to the switch (position first: Awake caches the closed pose).
            doorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorGo.name = "TestDoor";
            doorGo.transform.localScale = new Vector3(2f, 3f, 0.2f);
            doorGo.transform.position = new Vector3(0f, 1.5f, -4f);
            var door = doorGo.AddComponent<SlidingDoor>();
            var so = new SerializedObject(door);
            so.FindProperty("trigger").objectReferenceValue = switchObject;
            so.FindProperty("openOffset").vector3Value = new Vector3(0f, -3f, 0f);
            so.ApplyModifiedProperties();

            yield return RecordSwitchOnTake();

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.2f);
            switchObject.SetState(false); // door closes with the switch
            Assert.That(door.IsOpen, Is.False);
            input.rewindHeld = false;
            yield return null;

            yield return new WaitForSeconds(0.7f);
            Assert.That(switchObject.IsOn, Is.True, "Echo replay restored the switch");
            Assert.That(door.IsOpen, Is.True, "The door follows the switch the Echo flipped");

            // Door travel: 3 m at the default 2.5 m/s.
            yield return new WaitForSeconds(1.4f);
            Assert.That(door.OpenFraction, Is.GreaterThan(0.95f), "Door fully open after the Echo replay");
            Assert.That(doorGo.transform.position.y, Is.LessThan(-1f), "Door sank into the floor");
        }

        [UnityTest]
        public IEnumerator Echo_Despawns_AfterCompletionAndLinger()
        {
            yield return WaitForGrounded();
            recorder.StartTake();
            yield return new WaitForSeconds(0.3f);

            input.rewindHeld = true;
            yield return new WaitForSeconds(0.2f); // short take -> scrub hits the start
            input.rewindHeld = false;
            yield return null;

            Assert.That(echoManager.ActiveCount, Is.EqualTo(1));
            EchoPlayback echo = echoManager.Active[0];

            // Replay ~0.3 s + linger 0.75 s + margin.
            yield return new WaitForSeconds(1.5f);

            Assert.That(echo == null, Is.True, "Echo destroyed after replay + linger");
            Assert.That(echoManager.ActiveCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator EchoManager_RecyclesOldest_WhenMaxExceeded()
        {
            for (int i = 0; i < 4; i++)
            {
                var data = new RecordingData(60f);
                data.AddSample(new TimelineSample(0f, new Vector3(i, 1.5f, 0f), 0f, false));
                data.AddSample(new TimelineSample(1f, new Vector3(i, 1.5f, 1f), 0f, false));
                echoManager.SpawnEcho(data);
                yield return null;
            }

            Assert.That(echoManager.ActiveCount, Is.EqualTo(3),
                "Spawning past the configured maximum recycles the oldest Echo (FIFO)");
        }

        [Test]
        public void SpawnEcho_RejectsNullAndEmptyData()
        {
            Assert.That(echoManager.SpawnEcho(null), Is.Null);
            Assert.That(echoManager.SpawnEcho(new RecordingData(60f)), Is.Null);
        }
    }
}