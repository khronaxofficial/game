using EchoShift.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoShift.Tests
{
    public class PlayerConfigTests
    {
        private const string ConfigPath = "Assets/_Project/Config/PlayerConfig.asset";

        [Test]
        public void ConfigAsset_Exists_WithSaneDefaults()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null, "PlayerConfig asset missing (run project setup)");

            Assert.That(config.WalkSpeed, Is.InRange(1f, 10f));
            Assert.That(config.SprintSpeed, Is.GreaterThan(config.WalkSpeed));
            Assert.That(config.CrouchSpeed, Is.LessThan(config.WalkSpeed));
            Assert.That(config.Gravity, Is.Negative);
            Assert.That(config.JumpHeight, Is.InRange(0.1f, 3f));
            Assert.That(config.CrouchHeight, Is.LessThan(config.StandHeight));
            Assert.That(config.EyeHeightCrouch, Is.LessThan(config.EyeHeightStand));
            Assert.That(config.EyeHeightStand, Is.LessThan(config.StandHeight));
            Assert.That(config.LookSensitivity, Is.InRange(0.01f, 1f));
            Assert.That(config.InteractionRange, Is.InRange(0.5f, 8f));
        }
    }
}