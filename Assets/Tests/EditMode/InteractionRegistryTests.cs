using EchoShift.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoShift.Tests
{
    /// <summary>
    /// EditMode tests never run OnEnable/OnDisable, so registration is
    /// driven manually here (the registry is static; ClearAll in
    /// SetUp/TearDown keeps tests independent).
    /// </summary>
    public class InteractionRegistryTests
    {
        private GameObject go;

        [SetUp]
        public void SetUp()
        {
            InteractionRegistry.ClearAll();
            go = new GameObject("interactable");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
            InteractionRegistry.ClearAll();
        }

        private static SwitchObject AddSwitchWithId(GameObject target, string id)
        {
            var sw = target.AddComponent<SwitchObject>();
            var so = new SerializedObject(sw);
            so.FindProperty("stableId").stringValue = id;
            so.ApplyModifiedProperties();
            return sw;
        }

        [Test]
        public void Register_And_TryResolve_RoundTrip()
        {
            var sw = go.AddComponent<SwitchObject>();
            InteractionRegistry.Register(sw);

            Assert.That(InteractionRegistry.TryResolve(sw.StableId, out IInteractable resolved), Is.True);
            Assert.That(resolved, Is.SameAs(sw));
        }

        [Test]
        public void TryResolve_UnknownOrEmptyId_Fails()
        {
            Assert.That(InteractionRegistry.TryResolve("no.such.id", out _), Is.False);
            Assert.That(InteractionRegistry.TryResolve("", out _), Is.False);
            Assert.That(InteractionRegistry.TryResolve(null, out _), Is.False);
        }

        [Test]
        public void Unregister_RemovesEntry()
        {
            var sw = go.AddComponent<SwitchObject>();
            InteractionRegistry.Register(sw);
            InteractionRegistry.Unregister(sw);

            Assert.That(InteractionRegistry.TryResolve(sw.StableId, out _), Is.False);
        }

        [Test]
        public void Unregister_DifferentObjectWithSameId_IsNoOp()
        {
            var a = AddSwitchWithId(go, "shared.id");
            InteractionRegistry.Register(a);

            var otherGo = new GameObject("other");
            var b = AddSwitchWithId(otherGo, "shared.id");
            InteractionRegistry.Unregister(b); // not the registrant -> must not remove

            Assert.That(InteractionRegistry.TryResolve("shared.id", out IInteractable resolved), Is.True);
            Assert.That(resolved, Is.SameAs(a));

            Object.DestroyImmediate(otherGo);
        }

        [Test]
        public void Register_DuplicateId_KeepsFirstRegistrant()
        {
            var a = AddSwitchWithId(go, "shared.id");
            InteractionRegistry.Register(a);

            var otherGo = new GameObject("other");
            var b = AddSwitchWithId(otherGo, "shared.id");
            InteractionRegistry.Register(b); // duplicate -> ignored with a warning

            Assert.That(InteractionRegistry.Count, Is.EqualTo(1));
            Assert.That(InteractionRegistry.TryResolve("shared.id", out IInteractable resolved), Is.True);
            Assert.That(resolved, Is.SameAs(a));

            Object.DestroyImmediate(otherGo);
        }

        [Test]
        public void TryResolve_DestroyedObject_IsPrunedLazily()
        {
            var tempGo = new GameObject("temp");
            var sw = tempGo.AddComponent<SwitchObject>();
            InteractionRegistry.Register(sw);
            string id = sw.StableId;
            Object.DestroyImmediate(tempGo);

            Assert.That(InteractionRegistry.TryResolve(id, out _), Is.False,
                "A destroyed target must not resolve");
        }
    }
}