using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Fixed-window recording: time-ordered samples plus sparse interaction
    /// events. Samples older than <c>windowSeconds</c> (measured from the
    /// newest) are trimmed, so a take never grows beyond the configured
    /// window. Querying is allocation-free; <see cref="CopyFrom"/> allocates
    /// once per rewind.
    /// </summary>
    [Serializable]
    public class RecordingData
    {
        private const float EventTimeEpsilon = 0.0001f;

        private readonly List<TimelineSample> samples = new List<TimelineSample>();
        private readonly List<TimelineEvent> events = new List<TimelineEvent>();
        private readonly float windowSeconds;

        public RecordingData(float windowSeconds)
        {
            this.windowSeconds = Mathf.Max(0.1f, windowSeconds);
        }

        public int SampleCount => samples.Count;
        public int EventCount => events.Count;
        public bool IsEmpty => samples.Count == 0;

        /// <summary>Time of the oldest retained sample (0 unless trimmed).</summary>
        public float FirstTime => samples.Count > 0 ? samples[0].time : 0f;

        /// <summary>Time of the newest sample.</summary>
        public float LastTime => samples.Count > 0 ? samples[samples.Count - 1].time : 0f;

        /// <summary>Span between the oldest and newest retained sample.</summary>
        public float Duration => LastTime - FirstTime;

        public IReadOnlyList<TimelineEvent> Events => events;

        /// <summary>
        /// Appends a sample. Out-of-order writes (older than the newest) are
        /// ignored, guaranteeing a strictly time-ordered buffer.
        /// </summary>
        public void AddSample(TimelineSample sample)
        {
            if (samples.Count > 0 && sample.time <= samples[samples.Count - 1].time)
                return;
            samples.Add(sample);
            Trim();
        }

        public void AddEvent(TimelineEvent evt) => events.Add(evt);

        /// <summary>
        /// Interpolated player state at time <paramref name="t"/> (clamped to
        /// the retained window). Position lerps between neighbours, yaw wraps
        /// via LerpAngle, crouch comes from the earlier sample.
        /// </summary>
        public TimelineSample SampleAt(float t)
        {
            if (samples.Count == 0)
                return default;
            if (samples.Count == 1 || t <= samples[0].time)
                return samples[0];
            if (t >= samples[samples.Count - 1].time)
                return samples[samples.Count - 1];

            int index = FindSampleIndex(t);
            TimelineSample a = samples[index];
            TimelineSample b = samples[index + 1];
            float span = b.time - a.time;
            float alpha = span > 0f ? (t - a.time) / span : 0f;
            return new TimelineSample(
                t,
                Vector3.Lerp(a.position, b.position, alpha),
                Mathf.LerpAngle(a.yaw, b.yaw, alpha),
                a.crouching);
        }

        /// <summary>
        /// Copy of the recording from <paramref name="startTime"/> onward,
        /// re-based so the first retained sample is t = 0. Returns null when
        /// nothing remains after the cut point.
        /// </summary>
        public RecordingData CopyFrom(float startTime)
        {
            if (samples.Count == 0 || startTime >= LastTime)
                return null;

            var copy = new RecordingData(windowSeconds);

            if (startTime <= samples[0].time)
            {
                for (int i = 0; i < samples.Count; i++)
                    copy.samples.Add(ReBase(samples[i], startTime));
            }
            else
            {
                TimelineSample boundary = SampleAt(startTime);
                copy.samples.Add(new TimelineSample(0f, boundary.position, boundary.yaw, boundary.crouching));
                for (int i = 0; i < samples.Count; i++)
                {
                    if (samples[i].time > startTime)
                        copy.samples.Add(ReBase(samples[i], startTime));
                }
            }

            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].time >= startTime - EventTimeEpsilon)
                    copy.events.Add(new TimelineEvent(
                        events[i].time - startTime, events[i].targetId, events[i].boolState));
            }

            return copy;
        }

        public void Clear()
        {
            samples.Clear();
            events.Clear();
        }

        private static TimelineSample ReBase(TimelineSample s, float offset) =>
            new TimelineSample(s.time - offset, s.position, s.yaw, s.crouching);

        /// <summary>Index of the last sample with time &lt;= t (binary search).</summary>
        private int FindSampleIndex(float t)
        {
            int low = 0, high = samples.Count - 1;
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                if (samples[mid].time <= t)
                    low = mid;
                else
                    high = mid - 1;
            }
            return low;
        }

        /// <summary>
        /// Drops samples older than the window (always keeping the newest)
        /// and any events that can no longer be reached by a rewind.
        /// </summary>
        private void Trim()
        {
            float cutoff = LastTime - windowSeconds;
            while (samples.Count > 1 && samples[0].time < cutoff)
                samples.RemoveAt(0);
            float oldestKept = samples[0].time;
            events.RemoveAll(e => e.time < oldestKept - EventTimeEpsilon);
        }
    }
}