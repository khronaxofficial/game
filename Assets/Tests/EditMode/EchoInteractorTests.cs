using EchoShift.Interaction;
using EchoShift.TimeSystem;
using NUnit.Framework;
using UnityEngine;

namespace EchoShift.Tests
{
    public class EchoInteractorTests
    {
        private GameObject go;
        private SwitchObject sw;

        [SetUp]
        public void SetUp()
        {
            InteractionRegistry.ClearAll();
            go = new GameObject("switch");
            sw = go.AddComponent<SwitchObject>();
            InteractionRegistry.Register(sw);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
            InteractionRegistry.ClearAll();
        }

        [Test]
        public void TryExecute_RegisteredSwitch_AppliesRecordedState()
        {
            var evt = new TimelineEvent(1f, sw.StableId, true);

            Assert.That(EchoInteractor.TryExecute(evt, go, null), Is.True);
            Assert.That(sw.IsOn, Is.True);
        }

        [Test]
        public void TryExecute_RestoresRecordedOffState_NotBlindToggle()
        {
            sw.SetState(true); // switch is ON now
            var evt = new TimelineEvent(1f, sw.StableId, false); // recorded outcome: OFF

            Assert.That(EchoInteractor.TryExecute(evt, go, null), Is.True);
            Assert.That(sw.IsOn, Is.False, "Replay must restore the recorded outcome, not toggle");
        }

        [Test]
        public void TryExecute_UnknownTarget_IsSkipped()
        {
            int skipped = 0;
            var evt = new TimelineEvent(1f, "missing.id", true);

            Assert.That(EchoInteractor.TryExecute(evt, go, e => skipped++), Is.False);
            Assert.That(skipped, Is.EqualTo(1));
            Assert.That(sw.IsOn, Is.False);
        }

        [Test]
        public void TryExecute_DisabledTarget_IsSkipped()
        {
            sw.SetEnabled(false);
            int skipped = 0;
            var evt = new TimelineEvent(1f, sw.StableId, true);

            Assert.That(EchoInteractor.TryExecute(evt, go, e => skipped++), Is.False);
            Assert.That(skipped, Is.EqualTo(1));
            Assert.That(sw.IsOn, Is.False);
        }

        [Test]
        public void TryExecute_InactiveTarget_IsSkipped()
        {
            go.SetActive(false);
            int skipped = 0;
            var evt = new TimelineEvent(1f, sw.StableId, true);

            Assert.That(EchoInteractor.TryExecute(evt, go, e => skipped++), Is.False);
            Assert.That(skipped, Is.EqualTo(1));
        }
    }
}