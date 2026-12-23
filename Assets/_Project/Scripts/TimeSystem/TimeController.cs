using System;
using EchoShift.Player;
using EchoShift.PlayerInput;
using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Drives the time mechanic: Record starts a take; holding Rewind scrubs
    /// the player backward through the take; releasing (or scrubbing all the
    /// way to the take start) materializes an Echo that replays the
    /// remainder. Normal player systems are frozen while scrubbing.
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        public enum RewindState { Idle, Rewinding }

        [SerializeField] private PlayerInputSource input;
        [SerializeField] private TimeRecorder recorder;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerCamera playerCamera;
        [SerializeField] private EchoManager echoManager;
        [SerializeField] private EchoConfig config;

        public RewindState State { get; private set; }
        public bool IsRewinding => State == RewindState.Rewinding;

        /// <summary>Raised when a rewind scrub begins.</summary>
        public event Action RewindStarted;

        /// <summary>Raised with the confirmed rewind point when a rewind ends.</summary>
        public event Action<float> RewindEnded;

        /// <summary>Raised after an Echo has been spawned from the consumed take.</summary>
        public event Action<EchoPlayback> EchoSpawned;

        private float cursor;

        private void Update()
        {
            if (input == null || recorder == null || config == null)
                return;

            if (State == RewindState.Rewinding)
            {
                UpdateRewind();
                return;
            }

            if (input.RecordPressedThisFrame)
                recorder.StartTake();

            if (input.RewindHeld && recorder.HasTake)
                BeginRewind();
        }

        private void BeginRewind()
        {
            cursor = recorder.TakeDuration;
            State = RewindState.Rewinding;

            // Freeze normal player systems while time scrubs backward.
            if (playerController != null)
                playerController.enabled = false;
            if (playerCamera != null)
                playerCamera.enabled = false;
            recorder.enabled = false;

            RewindStarted?.Invoke();
        }

        private void UpdateRewind()
        {
            if (!input.RewindHeld || cursor <= 0f || recorder.Take == null)
            {
                EndRewind();
                return;
            }

            cursor -= config.RewindSpeed * Time.deltaTime;
            if (cursor <= 0f)
                cursor = 0f;

            TimelineSample sample = recorder.Take.SampleAt(cursor);
            transform.SetPositionAndRotation(sample.position, Quaternion.Euler(0f, sample.yaw, 0f));
        }

        private void EndRewind()
        {
            TimelineSample final = HasTakeSample();

            State = RewindState.Idle;
            RecordingData echoTake = recorder.CopyTakeFrom(cursor);

            if (playerController != null)
            {
                playerController.TeleportTo(final.position, final.yaw);
                playerController.enabled = true;
            }
            if (playerCamera != null)
                playerCamera.enabled = true;
            recorder.enabled = true;

            RewindEnded?.Invoke(cursor);

            if (echoTake != null && echoManager != null)
            {
                EchoPlayback echo = echoManager.SpawnEcho(echoTake);
                if (echo != null)
                    EchoSpawned?.Invoke(echo);
            }
        }

        private TimelineSample HasTakeSample() =>
            recorder.Take != null ? recorder.Take.SampleAt(cursor) : default;
    }
}