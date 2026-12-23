using EchoShift.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace EchoShift.Tests
{
    public class PlayerInteractorTests
    {
        private GameObject cameraGo;
        private GameObject switchGo;

        [SetUp]
        public void SetUp()
        {
            cameraGo = new GameObject("camera");
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<PlayerInteractor>();

            switchGo = new GameObject("switch");
            switchGo.AddComponent<BoxCollider>();
            switchGo.AddComponent<SwitchObject>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(cameraGo);
            Object.DestroyImmediate(switchGo);
        }

        [Test]
        public void TryGetTarget_FindsSwitch_InRange()
        {
            // Camera at origin faces +Z by default; place the switch 2 m ahead.
            switchGo.transform.position = cameraGo.transform.position + Vector3.forward * 2f;
            Physics.SyncTransforms();

            var interactor = cameraGo.GetComponent<PlayerInteractor>();
            bool found = interactor.TryGetTarget(out IInteractable target);

            Assert.That(found, Is.True);
            Assert.That(target, Is.SameAs(switchGo.GetComponent<SwitchObject>()));
        }

        [Test]
        public void TryGetTarget_ReturnsNothing_OutOfRange()
        {
            switchGo.transform.position = cameraGo.transform.position + Vector3.forward * 10f;
            Physics.SyncTransforms();

            var interactor = cameraGo.GetComponent<PlayerInteractor>();
            Assert.That(interactor.TryGetTarget(out _), Is.False);
        }

        [Test]
        public void TryGetTarget_ReturnsNothing_WhenBlockedByWall()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.localScale = new Vector3(4f, 4f, 0.1f);
            wall.transform.position = cameraGo.transform.position + Vector3.forward * 1f;
            switchGo.transform.position = cameraGo.transform.position + Vector3.forward * 2f;
            Physics.SyncTransforms();

            try
            {
                var interactor = cameraGo.GetComponent<PlayerInteractor>();
                Assert.That(interactor.TryGetTarget(out _), Is.False, "Wall should block the interaction ray");
            }
            finally
            {
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void TryGetTarget_ReturnsNothing_WhenTargetDisabled()
        {
            switchGo.transform.position = cameraGo.transform.position + Vector3.forward * 2f;
            switchGo.GetComponent<SwitchObject>().SetEnabled(false);
            Physics.SyncTransforms();

            var interactor = cameraGo.GetComponent<PlayerInteractor>();
            Assert.That(interactor.TryGetTarget(out _), Is.False);
        }
    }
}