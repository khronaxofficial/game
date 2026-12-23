using EchoShift.Interaction;
using EchoShift.Player;
using EchoShift.PlayerInput;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoShift.EditorTools
{
    /// <summary>
    /// Builds the Milestone 1 test scene: a room with lights, a jumpable platform,
    /// a wall switch with an indicator light, and the full player rig
    /// (CharacterController + camera + input + interactor + prompt UI).
    /// All placeholder geometry is created from primitives with honest
    /// placeholder materials.
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/TestScene.unity";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";

        [MenuItem("Echo Shift/Build Test Scene")]
        public static void Build()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ProjectSetup.ConfigPath);
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ProjectSetup.InputAssetPath);
            if (config == null || inputAsset == null)
            {
                Debug.LogError("[EchoShift] Missing PlayerConfig or EchoShiftInput asset; run 'Echo Shift > Generate Project Assets' first.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floorMat = LoadOrCreateMaterial("ES_Floor", new Color(0.20f, 0.22f, 0.26f));
            Material wallMat = LoadOrCreateMaterial("ES_Wall", new Color(0.16f, 0.18f, 0.22f));
            Material platformMat = LoadOrCreateMaterial("ES_Platform", new Color(0.28f, 0.30f, 0.34f));
            Material switchOff = LoadOrCreateMaterial("ES_SwitchOff", new Color(0.10f, 0.10f, 0.12f));
            Material switchOn = LoadOrCreateMaterial("ES_SwitchOn", new Color(0.55f, 0.28f, 0.06f), new Color(1f, 0.55f, 0.15f) * 2.5f);
            Material lampOff = LoadOrCreateMaterial("ES_LampOff", new Color(0.08f, 0.10f, 0.12f));
            Material lampOn = LoadOrCreateMaterial("ES_LampOn", new Color(0.15f, 0.45f, 0.75f), new Color(0.2f, 0.75f, 1f) * 2.5f);

            BuildRoom(floorMat, wallMat, platformMat);
            BuildLighting();
            BuildPlayerRig(config, inputAsset);
            BuildSwitch(switchOff, switchOn, lampOff, lampOn, config);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[EchoShift] Test scene saved to {ScenePath}");
        }

        private static Material LoadOrCreateMaterial(string name, Color albedo, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            var material = new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = albedo;
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildRoom(Material floorMat, Material wallMat, Material platformMat)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(24f, 1f, 24f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Four walls around a 24x24 room, 4 m tall.
            CreateWall("Wall_North", new Vector3(0f, 2f, 12f), new Vector3(24f, 4f, 0.5f), wallMat);
            CreateWall("Wall_South", new Vector3(0f, 2f, -12f), new Vector3(24f, 4f, 0.5f), wallMat);
            CreateWall("Wall_East", new Vector3(12f, 2f, 0f), new Vector3(0.5f, 4f, 24f), wallMat);
            CreateWall("Wall_West", new Vector3(-12f, 2f, 0f), new Vector3(0.5f, 4f, 24f), wallMat);

            // Jumpable platform (1 m high) and a too-tall block (2.5 m) for contrast.
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "Platform_Jumpable";
            platform.transform.localScale = new Vector3(3f, 1f, 3f);
            platform.transform.position = new Vector3(5f, 0.5f, 5f);
            platform.GetComponent<Renderer>().sharedMaterial = platformMat;

            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Block_TooTall";
            block.transform.localScale = new Vector3(2f, 2.5f, 2f);
            block.transform.position = new Vector3(-5f, 1.25f, 5f);
            block.GetComponent<Renderer>().sharedMaterial = platformMat;
        }

        private static void CreateWall(string name, Vector3 position, Vector3 scale, Material material)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = position;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void BuildLighting()
        {
            var sun = new GameObject("Sun");
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.55f, 0.65f, 0.85f);
            light.intensity = 0.9f;

            // Orange accent light near the switch on the north wall.
            var accent = new GameObject("AccentLight_Orange");
            accent.transform.position = new Vector3(0f, 3.2f, 10.5f);
            var accentLight = accent.AddComponent<Light>();
            accentLight.type = LightType.Point;
            accentLight.color = new Color(1f, 0.55f, 0.2f);
            accentLight.intensity = 2.5f;
            accentLight.range = 8f;
        }

        private static void BuildPlayerRig(PlayerConfig config, InputActionAsset inputAsset)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.5f, -6f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = config.StandHeight;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, config.StandHeight * 0.5f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.35f;

            var gameInput = player.AddComponent<GameInput>();
            SerializedField.Set(gameInput, "actions", inputAsset);

            var playerController = player.AddComponent<PlayerController>();
            SerializedField.Set(playerController, "input", gameInput);
            SerializedField.Set(playerController, "config", config);

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, config.EyeHeightStand, 0f);
            SerializedField.Set(playerController, "cameraPivot", pivot.transform);

            var cameraGo = new GameObject("MainCamera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(pivot.transform, false);
            var camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = 70f;
            camera.nearClipPlane = 0.1f;

            var playerCamera = cameraGo.AddComponent<PlayerCamera>();
            SerializedField.Set(playerCamera, "input", gameInput);
            SerializedField.Set(playerCamera, "config", config);
            SerializedField.Set(playerCamera, "body", player.transform);

            var interactor = cameraGo.AddComponent<PlayerInteractor>();
            SerializedField.Set(interactor, "input", gameInput);
            SerializedField.Set(interactor, "viewCamera", camera);
            SerializedField.Set(interactor, "range", config.InteractionRange);
        }

        private static void BuildSwitch(Material offMat, Material onMat, Material lampOff, Material lampOn, PlayerConfig config)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "TestSwitch";
            panel.transform.localScale = new Vector3(0.4f, 0.4f, 0.12f);
            panel.transform.position = new Vector3(0f, 1.4f, 11.69f);
            panel.GetComponent<Renderer>().sharedMaterial = offMat;

            var sw = panel.AddComponent<SwitchObject>();
            SerializedField.Set(sw, "prompt", "Press E to flip switch");
            SerializedField.Set(sw, "visualRenderer", panel.GetComponent<Renderer>());
            SerializedField.Set(sw, "offMaterial", offMat);
            SerializedField.Set(sw, "onMaterial", onMat);

            var indicator = new GameObject("IndicatorLight");
            indicator.transform.SetParent(panel.transform, false);
            indicator.transform.localPosition = new Vector3(0f, 0f, -0.35f);
            var indicatorLight = indicator.AddComponent<Light>();
            indicatorLight.type = LightType.Point;
            indicatorLight.color = new Color(1f, 0.55f, 0.15f);
            indicatorLight.intensity = 1.6f;
            indicatorLight.range = 6f;
            indicatorLight.enabled = false;
            SerializedField.Set(sw, "indicatorLight", indicatorLight);

            // Ceiling lamp that mirrors the switch state (visual feedback only).
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = "CeilingLamp";
            lamp.transform.localScale = new Vector3(0.8f, 0.1f, 0.8f);
            lamp.transform.position = new Vector3(0f, 3.95f, 9f);
            lamp.GetComponent<Renderer>().sharedMaterial = lampOff;
            var lampSwitch = lamp.AddComponent<SwitchObject>();
            SerializedField.Set(lampSwitch, "prompt", "Lamp (mirrors test switch)");
            SerializedField.Set(lampSwitch, "visualRenderer", lamp.GetComponent<Renderer>());
            SerializedField.Set(lampSwitch, "offMaterial", lampOff);
            SerializedField.Set(lampSwitch, "onMaterial", lampOn);

            // Prompt UI root stays active; the TextMesh child toggles visibility.
            var promptRoot = new GameObject("InteractionPromptUI");
            var promptText = new GameObject("PromptText");
            promptText.transform.SetParent(promptRoot.transform, false);
            var textMesh = promptText.AddComponent<TextMesh>();
            textMesh.text = "Press E";
            textMesh.fontSize = 48;
            textMesh.characterSize = 0.045f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.color = new Color(0.75f, 0.95f, 1f);
            promptText.SetActive(false);

            var promptUI = promptRoot.AddComponent<InteractionPromptUI>();
            var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            SerializedField.Set(promptUI, "interactor", interactor);
            SerializedField.Set(promptUI, "textMesh", textMesh);
        }
    }
}