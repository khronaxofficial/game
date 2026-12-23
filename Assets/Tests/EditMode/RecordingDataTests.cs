using EchoShift.TimeSystem;
using NUnit.Framework;
using UnityEngine;

namespace EchoShift.Tests
{
    public class RecordingDataTests
    {
        private static TimelineSample S(float t, float x = 0f, float yaw = 0f, bool crouch = false) =>
            new TimelineSample(t, new Vector3(x, 0f, 0f), yaw, crouch);

        [Test]
        public void NewRecording_IsEmpty()
        {
            var data = new RecordingData(60f);

            Assert.That(data.IsEmpty, Is.True);
            Assert.That(data.SampleCount, Is.EqualTo(0));
            Assert.That(data.EventCount, Is.EqualTo(0));
            Assert.That(data.SampleAt(5f).position, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void AddSample_OutOfOrder_IsIgnored()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(1f, 1f));
            data.AddSample(S(0.5f, 99f)); // older than the newest -> ignored
            data.AddSample(S(1f, 99f));    // same time as the newest -> ignored

            Assert.That(data.SampleCount, Is.EqualTo(1));
            Assert.That(data.LastTime, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(data.SampleAt(1f).position.x, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void SampleAt_InterpolatesPositionAndYaw()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(0f, 0f, yaw: 0f));
            data.AddSample(S(1f, 10f, yaw: 90f));

            TimelineSample mid = data.SampleAt(0.5f);

            Assert.That(mid.position.x, Is.EqualTo(5f).Within(0.001f));
            Assert.That(mid.yaw, Is.EqualTo(45f).Within(0.001f));
            Assert.That(mid.time, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void SampleAt_YawWrapsThroughZero()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(0f, yaw: 350f));
            data.AddSample(S(1f, yaw: 10f));

            // The shortest path from 350 to 10 crosses 0 (mod 360), not 180.
            // LerpAngle may express that crossing as 360 rather than 0.
            float midYaw = data.SampleAt(0.5f).yaw;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, midYaw)), Is.LessThan(0.001f));
        }

        [Test]
        public void SampleAt_ClampsOutsideRecordedRange()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(1f, 1f));
            data.AddSample(S(2f, 2f));

            Assert.That(data.SampleAt(0f).position.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(data.SampleAt(5f).position.x, Is.EqualTo(2f).Within(0.0001f));
        }

        [Test]
        public void AddSample_TrimsSamplesOutsideWindow()
        {
            var data = new RecordingData(2f); // 2 s window
            for (int i = 0; i <= 20; i++)
                data.AddSample(S(i * 0.25f, i)); // 0 .. 5 s in exact 0.25 s steps

            Assert.That(data.LastTime, Is.EqualTo(5f).Within(0.0001f));
            Assert.That(data.FirstTime, Is.EqualTo(3f).Within(0.0001f), "Samples older than the window are trimmed");
            Assert.That(data.SampleCount, Is.EqualTo(9), "Only the newest 2 s (plus the boundary sample) remain");
        }

        [Test]
        public void AddSample_TrimDropsUnreachableEvents()
        {
            var data = new RecordingData(2f);
            for (int i = 0; i <= 20; i++)
                data.AddSample(S(i * 0.25f, i));
            data.AddEvent(new TimelineEvent(0.5f, "old", true));
            data.AddEvent(new TimelineEvent(4.5f, "new", false));

            data.AddSample(S(5.25f, 21)); // triggers a trim past the old event

            Assert.That(data.EventCount, Is.EqualTo(1), "Events that no rewind can reach are dropped");
            Assert.That(data.Events[0].targetId, Is.EqualTo("new"));
        }

        [Test]
        public void CopyFrom_ReBasesSamplesAndKeepsLaterEvents()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(0f, 0f));
            data.AddSample(S(1f, 1f));
            data.AddSample(S(2f, 2f));
            data.AddSample(S(3f, 3f));
            data.AddEvent(new TimelineEvent(0.5f, "early", true));
            data.AddEvent(new TimelineEvent(2.5f, "late", false));

            RecordingData copy = data.CopyFrom(2f);

            Assert.That(copy, Is.Not.Null);
            Assert.That(copy.FirstTime, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(copy.LastTime, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(copy.SampleAt(0f).position.x, Is.EqualTo(2f).Within(0.001f));
            Assert.That(copy.EventCount, Is.EqualTo(1), "Events before the cut point are dropped");
            Assert.That(copy.Events[0].targetId, Is.EqualTo("late"));
            Assert.That(copy.Events[0].time, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(copy.Events[0].boolState, Is.False);
        }

        [Test]
        public void CopyFrom_BeforeFirstSample_KeepsEverything()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(1f, 1f));
            data.AddSample(S(2f, 2f));

            RecordingData copy = data.CopyFrom(0f);

            Assert.That(copy.SampleCount, Is.EqualTo(2));
            Assert.That(copy.LastTime, Is.EqualTo(2f).Within(0.0001f));
        }

        [Test]
        public void CopyFrom_AtOrAfterLastSample_ReturnsNull()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(0f, 0f));
            data.AddSample(S(1f, 1f));

            Assert.That(data.CopyFrom(1f), Is.Null);
            Assert.That(data.CopyFrom(5f), Is.Null);
        }

        [Test]
        public void CopyFrom_EmptyRecording_ReturnsNull()
        {
            var data = new RecordingData(60f);
            Assert.That(data.CopyFrom(0f), Is.Null);
        }

        [Test]
        public void Clear_EmptiesRecording()
        {
            var data = new RecordingData(60f);
            data.AddSample(S(0f, 0f));
            data.AddEvent(new TimelineEvent(0f, "id", true));
            data.Clear();

            Assert.That(data.IsEmpty, Is.True);
            Assert.That(data.EventCount, Is.EqualTo(0));
        }
    }
}