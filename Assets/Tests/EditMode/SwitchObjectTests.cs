using EchoShift.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace EchoShift.Tests
{
    public class SwitchObjectTests
    {
        private GameObject go;

        [SetUp]
        public void SetUp() => go = new GameObject("switch");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void Interact_TogglesState_AndFiresEvents()
        {
            var sw = go.AddComponent<SwitchObject>();
            int interacted = 0, stateChanged = 0;
            bool lastState = false;
            sw.Interacted += _ => interacted++;
            sw.StateChanged += on => { stateChanged++; lastState = on; };

            Assert.That(sw.IsOn, Is.False);
            Assert.That(sw.CanInteract(go), Is.True);

            sw.Interact(go);
            Assert.That(sw.IsOn, Is.True);
            Assert.That(interacted, Is.EqualTo(1));
            Assert.That(stateChanged, Is.EqualTo(1));
            Assert.That(lastState, Is.True);

            sw.Interact(go);
            Assert.That(sw.IsOn, Is.False);
            Assert.That(interacted, Is.EqualTo(2));
            Assert.That(stateChanged, Is.EqualTo(2));
            Assert.That(lastState, Is.False);
        }

        [Test]
        public void SetState_DoesNotFire_WhenStateUnchanged()
        {
            var sw = go.AddComponent<SwitchObject>();
            int stateChanged = 0;
            sw.StateChanged += _ => stateChanged++;

            sw.SetState(false);
            Assert.That(stateChanged, Is.EqualTo(0), "SetState to the same value should not raise StateChanged");
        }

        [Test]
        public void DisabledSwitch_CannotBeInteractedWith()
        {
            var sw = go.AddComponent<SwitchObject>();
            sw.SetEnabled(false);
            Assert.That(sw.CanInteract(go), Is.False);

            sw.SetEnabled(true);
            Assert.That(sw.CanInteract(go), Is.True);
        }

        [Test]
        public void InactiveGameObject_CannotBeInteractedWith()
        {
            var sw = go.AddComponent<SwitchObject>();
            go.SetActive(false);
            Assert.That(sw.CanInteract(go), Is.False);
        }

        [Test]
        public void Prompt_IsNeverEmpty()
        {
            var sw = go.AddComponent<SwitchObject>();
            Assert.That(string.IsNullOrEmpty(sw.Prompt), Is.False);
        }
    }
}