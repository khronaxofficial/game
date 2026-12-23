using System;
using EchoShift.Interaction;
using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Replays a recording as a translucent hologram: interpolated movement,
    /// crouch scaling, and once-per-event interaction replay through the
    /// validated interaction contract. Kinematic — an Echo never blocks or
    /// pushes anything.
    /// </summary>
    public class EchoPlayback : MonoBehaviour
    {
        private const float BodyDiameter = 0.7f;

        private RecordingData data;
        private EchoConfig config;
        private float playhead;
        private int eventCursor;
        private bool playing;

        /// <summary>Raised once when the recording has fully replayed.</summary>
        public event Action<EchoPlayback> Completed;

        /// <summary>Raised when a recorded action could not be reproduced.</summary>
        public event Action<TimelineEvent> ActionSkipped;

        public bool IsPlaying => playing;
        public float Playhead => playhead;

        public void Begin(RecordingData recording, EchoConfig echoConfig)
        {
            data = recording;
            config = echoConfig;
            playhead = 0f;
            eventCursor = 0;
            playing = data != null && !data.IsEmpty;

            if (!playing)
                return;

            TimelineSample first = data.SampleAt(0f);
            ApplyPose(first);
        }

        private void Update()
        {
            if (!playing || data == null)
                return;

            playhead += Time.deltaTime;
            TimelineSample sample = data.SampleAt(playhead);
            ApplyPose(sample);
            FireEventsUpTo(playhead);

            if (playhead >= data.Duration)
            {
                // Events recorded slightly past the last sample still fire.
                FireRemainingEvents();
                playing = false;
                Completed?.Invoke(this);
            }
        }

        private void ApplyPose(TimelineSample sample)
        {
            float height = config != null
                ? (sample.crouching ? config.EchoCrouchHeight : config.EchoHeight)
                : 1.8f;

            // The player transform sits at the capsule FEET; the capsule
            // primitive pivots at its centre.
            transform.SetPositionAndRotation(
                sample.position + Vector3.up * (height * 0.5f),
                Quaternion.Euler(0f, sample.yaw, 0f));
            transform.localScale = new Vector3(BodyDiameter, height * 0.5f, BodyDiameter);
        }

        private void FireEventsUpTo(float time)
        {
            var events = data.Events;
            while (eventCursor < events.Count && events[eventCursor].time <= time)
            {
                EchoInteractor.TryExecute(events[eventCursor], gameObject, ActionSkipped);
                eventCursor++;
            }
        }

        private void FireRemainingEvents()
        {
            var events = data.Events;
            while (eventCursor < events.Count)
            {
                EchoInteractor.TryExecute(events[eventCursor], gameObject, ActionSkipped);
                eventCursor++;
            }
        }
    }
}