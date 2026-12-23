using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoShift.Tests
{
    public class InputAssetTests
    {
        private const string AssetPath = "Assets/_Project/Input/EchoShiftInput.inputactions";

        [Test]
        public void Asset_Exists_And_HasPlayerMap()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null, "EchoShiftInput asset missing");
            Assert.That(asset.FindActionMap("Player"), Is.Not.Null, "Player map missing");
        }

        [Test]
        public void PlayerMap_ContainsAllGameplayActions()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            var map = asset.FindActionMap("Player");
            string[] expected =
            {
                "Move", "Look", "Jump", "Sprint", "Crouch",
                "Interact", "Record", "Rewind", "Pause"
            };
            foreach (string name in expected)
                Assert.That(map.FindAction(name), Is.Not.Null, $"Action '{name}' missing");
        }

        [Test]
        public void EveryAction_HasAtLeastOneBinding()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            foreach (InputAction action in asset.FindActionMap("Player").actions)
                Assert.That(action.bindings.Count, Is.GreaterThan(0), $"{action.name} has no bindings");
        }

        [Test]
        public void MoveComposite_HasAllFourKeyboardParts()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            var move = asset.FindActionMap("Player").FindAction("Move");
            int compositeParts = 0;
            foreach (InputBinding binding in move.bindings)
                if (binding.isPartOfComposite)
                    compositeParts++;
            Assert.That(compositeParts, Is.EqualTo(4), "WASD composite should have 4 parts");
        }
    }
}