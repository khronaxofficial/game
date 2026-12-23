using System.Collections;
using EchoShift.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoShift.Tests
{
    public class PlayerInteractionTests
    {
        private GameObject floor;
        private GameObject player;
        private FakeInputSource input;
        private GameObject switchGo;
        private SwitchObject switchObject;

        [SetUp]
        public void SetUp()
        {
            (floor, player, input) = TestRigFactory.CreatePlayerRig();
            (switchGo, switchObject) = TestRigFactory.CreateSwitchInFrontOf(player);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(player);
            Object.Destroy(floor);
            Object.Destroy(switchGo);
        }

        [UnityTest]
        public IEnumerator Interact_TogglesSwitch_WhenInRange()
        {
            // Aim straight ahead; the switch is placed on the camera ray.
            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;

            Assert.That(switchObject.IsOn, Is.True, "Switch should be on after interacting");
        }

        [UnityTest]
        public IEnumerator Interact_DoesNothing_WhenOutOfRange()
        {
            switchGo.transform.position += Vector3.forward * 20f;
            Physics.SyncTransforms(); // collider pose must update before the raycast
            yield return null;

            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;

            Assert.That(switchObject.IsOn, Is.False, "Switch should not toggle when out of range");
        }

        [UnityTest]
        public IEnumerator Interact_DoesNothing_WhenSwitchDisabled()
        {
            switchObject.SetEnabled(false);
            yield return null;

            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;

            Assert.That(switchObject.IsOn, Is.False, "Disabled switch must not activate");
        }

        [UnityTest]
        public IEnumerator Interact_Twice_TogglesBack()
        {
            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;
            yield return null;

            input.interactPressed = true;
            yield return null;
            input.interactPressed = false;

            Assert.That(switchObject.IsOn, Is.False, "Second interaction should switch back off");
        }
    }
}