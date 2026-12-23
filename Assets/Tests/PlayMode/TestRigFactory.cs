using EchoShift.Interaction;
using EchoShift.Player;
using EchoShift.PlayerInput;
using EchoShift.TimeSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoShift.Tests
{
    /// <summary>
    /// Builds minimal player/switch rigs for PlayMode tests. Field wiring uses
    /// SerializedObject, so the runtime classes keep their private fields.
    /// </summary>
    public static class TestRigFactory
    {

        private const string ConfigPath = "Assets/_Project/Config/PlayerConfig.asset";
        private const string EchoConfigPath = "Assets/_Project/Config/EchoConfig.asset";

        public static (GameObject floor, GameObject player, FakeInputSource input) CreatePlayerRig()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "TestFloor";
            floor.transform.localScale = new Vector3(30f, 1f, 30f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);

            var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null, "PlayerConfig asset missing (run project setup first)");

            var player = new GameObject("TestPlayer");
            player.transform.position = new Vector3(0f, 1.5f, 0f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = config.StandHeight;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, config.StandHeight * 0.5f, 0f);
            cc.stepOffset = 0.35f;

            var input = player.AddComponent<FakeInputSource>();

            var controller = player.AddComponent<PlayerController>();
            SetField(controller, "input", input);
            SetField(controller, "config", config);

            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, config.EyeHeightStand, 0f);
            SetField(controller, "cameraPivot", pivot.transform);

            var cameraGo = new GameObject("TestCamera");
            cameraGo.transform.SetParent(pivot.transform, false);
            var camera = cameraGo.AddComponent<Camera>();

            var interactor = cameraGo.AddComponent<PlayerInteractor>();
            SetField(interactor, "input", input);
            SetField(interactor, "viewCamera", camera);
            SetField(interactor, "range", config.InteractionRange);

            return (floor, player, input);
        }

        public static (GameObject go, SwitchObject sw) CreateSwitchInFrontOf(GameObject player)
        {
            var go = new GameObject("TestSwitch");
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.6f, 0.6f, 0.2f);
            var sw = go.AddComponent<SwitchObject>();

            // Place the switch on the camera's forward ray, within interaction range.
            Camera cam = player.GetComponentInChildren<Camera>();
            go.transform.position = cam.transform.position + cam.transform.forward * 2f;
            Physics.SyncTransforms();
            return (go, sw);
        }

        /// <summary>
        /// Adds the temporal rig (recorder, rewind controller, Echo manager)
        /// to an existing player rig. The EchoConfig asset is loaded from the
        /// project, so tests use the same tunables as the built scene.
        /// </summary>
        public static (TimeRecorder recorder, TimeController controller, EchoManager echoManager)
            CreateTimeRig(GameObject player, FakeInputSource input)
        {
            var echoConfig = AssetDatabase.LoadAssetAtPath<EchoConfig>(EchoConfigPath);
            Assert.That(echoConfig, Is.Not.Null, "EchoConfig asset missing (run project setup first)");

            var playerController = player.GetComponent<PlayerController>();
            var interactor = player.GetComponentInChildren<PlayerInteractor>();
            var playerCamera = player.GetComponentInChildren<PlayerCamera>();

            var recorder = player.AddComponent<TimeRecorder>();
            SetField(recorder, "config", echoConfig);
            SetField(recorder, "interactor", interactor);
            SetField(recorder, "playerController", playerController);

            var echoManagerGo = new GameObject("TestEchoManager");
            var echoManager = echoManagerGo.AddComponent<EchoManager>();
            SetField(echoManager, "config", echoConfig);

            var controller = player.AddComponent<TimeController>();
            SetField(controller, "input", input);
            SetField(controller, "recorder", recorder);
            SetField(controller, "playerController", playerController);
            SetField(controller, "playerCamera", playerCamera);
            SetField(controller, "echoManager", echoManager);
            SetField(controller, "config", echoConfig);

            return (recorder, controller, echoManager);
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
#if UNITY_EDITOR
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            Assert.That(prop, Is.Not.Null, $"Field '{fieldName}' missing on {target.GetType().Name}");
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
#endif
        }

        private static void SetField(Object target, string fieldName, float value)
        {
#if UNITY_EDITOR
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            Assert.That(prop, Is.Not.Null, $"Field '{fieldName}' missing on {target.GetType().Name}");
            prop.floatValue = value;
            so.ApplyModifiedProperties();
#endif
        }
    }
}