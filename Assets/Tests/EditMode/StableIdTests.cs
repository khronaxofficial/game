using EchoShift.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace EchoShift.Tests
{
    public class StableIdTests
    {
        [Test]
        public void StableId_AutoGenerates_IsStablePerObject_AndDistinctAcrossObjects()
        {
            var goA = new GameObject("a");
            var swA = goA.AddComponent<SwitchObject>();

            Assert.That(string.IsNullOrEmpty(swA.StableId), Is.False,
                "Runtime-created interactables must always have an id");

            string first = swA.StableId;
            Assert.That(swA.StableId, Is.EqualTo(first), "Repeated reads must return the same id");

            var goB = new GameObject("b");
            var swB = goB.AddComponent<SwitchObject>();
            Assert.That(swB.StableId, Is.Not.EqualTo(first),
                "Different objects must get different ids");

            Object.DestroyImmediate(goA);
            Object.DestroyImmediate(goB);
        }
    }
}