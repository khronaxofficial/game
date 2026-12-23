using System.Collections.Generic;
using EchoShift.Environment;
using EchoShift.Interaction;
using EchoShift.Player;
using EchoShift.PlayerInput;
using EchoShift.TimeSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EchoShift.EditorTools
{
    /// <summary>
    /// Builds the test scene: a 24 x 24 m sci-fi station room with realistic
    /// PBR surfaces — tiled metal-plate floor, riveted wall plates, a darker
    /// plate ceiling and a corrugated-metal Echo chamber — dressed with
    /// emissive light strips, moody practical lighting, light fog and a
    /// cinematic post-processing volume, plus the full player rig
    /// (CharacterController + camera + input + interactor + prompt UI + the
    /// temporal rig) and the north-west Echo chamber sandbox.
    ///
    /// Layering strategy: the structural cubes (floor, outer walls, ceiling,
    /// chamber partitions) are visible and carry their own box colliders.
    /// Kenney kit pieces are kept only as props and the chamber door,
    /// re-skinned with plain PBR metal materials (their atlas UVs break
    /// tiling textures). Kit pieces are measured from their real renderer
    /// bounds at build time, so the layout adapts to the FBX files' units
    /// and pivot conventions.
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/TestScene.unity";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string KitDir = "Assets/_Project/Art/Models/SpaceStationKit/Models/FBX format";

        private const float RoomHalf = 12f;        // 24 x 24 m room
        private const float WallHeight = 4f;
        private const float WallThickness = 0.3f;
        private const float DoorCenterX = -8.4f;   // chamber doorway position
        private const float DoorWidth = 1.2f;
        private const float DoorHeight = 2.1f;

        private const string LightmappedCubePath = "Assets/_Project/Art/Models/ES_LightmappedCube.asset";

        /// <summary>Flat cool ambient; the bake folds it into lightmaps for
        /// static geometry (URP Lit skips SH when LIGHTMAP_ON), while dynamic
        /// objects keep getting it via spherical harmonics.</summary>
        private static readonly Color AmbientColor = new Color(0.42f, 0.50f, 0.62f);

        /// <summary>Static flags for everything that never moves: contribute
        /// to baked GI, batch, occlusion and baked reflection probes.</summary>
        private const StaticEditorFlags StaticFlags =
            StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.ReflectionProbeStatic;

        private static Mesh lightmappedCube;

        /// <summary>Final world bounds of every placed kit prop, for the
        /// post-build overlap check (layout bugs must surface in the build
        /// log, not in screenshots).</summary>
        private static readonly List<(string name, Bounds bounds)> placedProps = new();

        [MenuItem("Echo Shift/Build Test Scene")]
        public static void Build()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ProjectSetup.ConfigPath);
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ProjectSetup.InputAssetPath);
            var echoConfig = AssetDatabase.LoadAssetAtPath<EchoConfig>(ProjectSetup.EchoConfigPath);
            if (config == null || inputAsset == null || echoConfig == null)
            {
                Debug.LogError("[EchoShift] Missing PlayerConfig, EchoConfig or EchoShiftInput asset; run 'Echo Shift > Generate Project Assets' first.");
                return;
            }

            var kit = StationKit.Load();
            if (kit == null)
            {
                Debug.LogError($"[EchoShift] Kenney Space Station Kit not found at '{KitDir}' (needs door-single.fbx). Scene left untouched.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            placedProps.Clear();

            Material switchOff = LoadMaterial("ES_SwitchOff");
            Material switchOn = LoadMaterial("ES_SwitchOn");
            Material lampOff = LoadMaterial("ES_LampOff");
            Material lampOn = LoadMaterial("ES_LampOn");
            Material echoMat = LoadMaterial("ES_Echo");

            BuildShell();
            BuildLightStrips();
            BuildLighting();
            BuildReflectionProbes();
            BuildLightProbes();
            BuildPlayerRig(config, inputAsset, echoConfig, echoMat);
            SwitchObject testSwitch = BuildSwitch(switchOff, switchOn, lampOff, lampOn);
            BuildEchoChamber(kit, testSwitch, switchOff, switchOn);
            BuildProps(kit);
            WarnOverlappingProps();

            EditorSceneManager.SaveScene(scene, ScenePath);
            BakeReflections();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[EchoShift] Test scene saved to {ScenePath}");
        }

        /// <summary>
        /// Loads Kenney kit pieces (props + chamber door) and measures their
        /// real sizes from renderer bounds, so placement adapts to the FBX
        /// files' units and pivot conventions.
        /// </summary>
        private sealed class StationKit
        {
            private readonly Material propMaterial;

            /// <summary>Native kit units -> metres. The FBX models are ~1/3
            /// real-world scale (the door panel is 0.40 x 0.70 m native), so
            /// every piece is uniformly scaled by the door's calibration or
            /// the furniture reads as doll-house sized in the 24 m room.</summary>
            public float Scale = 1f;

            public float DoorHeight;

            private StationKit(Material propMaterial) => this.propMaterial = propMaterial;

            public static StationKit Load()
            {
                var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitDir}/door-single.fbx");
                if (doorPrefab == null)
                    return null;

                var kit = new StationKit(LoadMaterial("ES_Prop"));
                Vector3 door = kit.MeasureRaw("door-single");
                kit.Scale = door.y > 0.01f ? TestSceneBuilder.DoorHeight / door.y : 1f;
                kit.DoorHeight = door.y * kit.Scale;
                Debug.Log($"[EchoShift] StationKit: door-single is {Mathf.Max(door.x, door.z):F2} x {door.y:F2} m native; uniform kit scale {kit.Scale:F2}x.");
                return kit;
            }

            /// <summary>Bounds size of a piece at kit scale (zero if missing).</summary>
            public Vector3 Measure(string piece)
            {
                var go = Instantiate(piece);
                if (go == null) return Vector3.zero;
                go.transform.localScale *= Scale;
                Vector3 size = ComputeBounds(go).size;
                Object.DestroyImmediate(go);
                return size;
            }

            /// <summary>Native (unscaled) bounds size, used to calibrate the kit scale itself.</summary>
            private Vector3 MeasureRaw(string piece)
            {
                var go = Instantiate(piece);
                if (go == null) return Vector3.zero;
                Vector3 size = ComputeBounds(go).size;
                Object.DestroyImmediate(go);
                return size;
            }

            /// <summary>
            /// Instantiates a kit piece, assigns the shared prop material,
            /// optionally fits a box collider from its bounds, rotates it
            /// (auto-orienting the long horizontal axis when requested), then
            /// aligns the combined bounds so the piece is centered at
            /// (xzCenter.x, xzCenter.z) with its bottom at bottomY.
            /// Returns null (with a warning) for missing pieces.
            /// </summary>
            public GameObject Place(string piece, Vector3 xzCenter, float bottomY, float yaw, string name,
                bool addCollider = false, bool isStatic = true, bool autoOrient = true,
                bool longAxisX = true, float pitch = 0f)
            {
                var go = Instantiate(piece);
                if (go == null) return null;
                go.name = name;
                go.transform.localScale *= Scale;
                ApplyMaterial(go);

                Bounds bounds = ComputeBounds(go);
                if (addCollider) AddBoundsCollider(go, bounds);

                if (autoOrient)
                {
                    bool longIsX = bounds.size.x >= bounds.size.z;
                    if (longIsX != longAxisX)
                        go.transform.Rotate(0f, 90f, 0f, Space.World);
                }
                if (pitch != 0f) go.transform.Rotate(pitch, 0f, 0f, Space.World);
                if (yaw != 0f) go.transform.Rotate(0f, yaw, 0f, Space.World);

                bounds = ComputeBounds(go);
                go.transform.position += new Vector3(
                    xzCenter.x - bounds.center.x,
                    bottomY - bounds.min.y,
                    xzCenter.z - bounds.center.z);

                if (isStatic)
                    GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
                var finalBounds = ComputeBounds(go);
                placedProps.Add((name, finalBounds));
                Debug.Log($"[EchoShift] Placed {name}: size {finalBounds.size.x:F2} x {finalBounds.size.y:F2} x {finalBounds.size.z:F2} m, center ({finalBounds.center.x:F2}, {finalBounds.center.y:F2}, {finalBounds.center.z:F2}).");
                return go;
            }

            private GameObject Instantiate(string piece)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{KitDir}/{piece}.fbx");
                if (prefab == null)
                {
                    Debug.LogWarning($"[EchoShift] StationKit piece '{piece}.fbx' not found; skipped.");
                    return null;
                }
                return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }

            private void ApplyMaterial(GameObject go)
            {
                foreach (var renderer in go.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = propMaterial;
            }

            private static Bounds ComputeBounds(GameObject go)
            {
                var renderers = go.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                return bounds;
            }

            /// <summary>Box collider fitted to the piece's bounds, in local space (measured before any rotation).</summary>
            private static void AddBoundsCollider(GameObject go, Bounds worldBounds)
            {
                var box = go.AddComponent<BoxCollider>();
                Vector3 scale = go.transform.lossyScale;
                box.center = go.transform.InverseTransformPoint(worldBounds.center);
                box.size = new Vector3(
                    Mathf.Abs(worldBounds.size.x / scale.x),
                    Mathf.Abs(worldBounds.size.y / scale.y),
                    Mathf.Abs(worldBounds.size.z / scale.z));
            }
        }

        /// <summary>
        /// Room shell: visible PBR cubes that are their own collision —
        /// metal-plate floor slab, four riveted-plate walls, darker plate
        /// ceiling — plus the gameplay test blocks.
        /// </summary>
        private static void BuildShell()
        {
            var floorMat = LoadMaterial("ES_Floor");
            var wallMat = LoadMaterial("ES_Wall");
            var ceilingMat = LoadMaterial("ES_Ceiling");
            var platformMat = LoadMaterial("ES_Platform");

            // Floor slab: top exactly at y = 0 (player walk height unchanged).
            CreateBox("Floor", new Vector3(0f, -WallThickness * 0.5f, 0f),
                new Vector3(RoomHalf * 2f, WallThickness, RoomHalf * 2f), floorMat);

            // Outer walls: inner faces flush with the floor edges.
            float wallCoord = RoomHalf + WallThickness * 0.5f;
            CreateBox("Wall_North", new Vector3(0f, WallHeight * 0.5f, wallCoord),
                new Vector3(RoomHalf * 2f + WallThickness * 2f, WallHeight, WallThickness), wallMat);
            CreateBox("Wall_South", new Vector3(0f, WallHeight * 0.5f, -wallCoord),
                new Vector3(RoomHalf * 2f + WallThickness * 2f, WallHeight, WallThickness), wallMat);
            CreateBox("Wall_East", new Vector3(wallCoord, WallHeight * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight, RoomHalf * 2f), wallMat);
            CreateBox("Wall_West", new Vector3(-wallCoord, WallHeight * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight, RoomHalf * 2f), wallMat);

            // Ceiling: dark plate slabs above the walls. It must not cast
            // shadows — otherwise it would block the faint cool key light
            // for the whole enclosed room.
            var ceiling = CreateBox("Ceiling", new Vector3(0f, WallHeight + WallThickness * 0.5f, 0f),
                new Vector3(RoomHalf * 2f + WallThickness * 2f, WallThickness, RoomHalf * 2f + WallThickness * 2f),
                ceilingMat, collider: false);
            ceiling.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Gameplay test blocks (unchanged heights): jumpable platform + too-tall block.
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "Platform_Jumpable";
            platform.transform.localScale = new Vector3(3f, 1f, 3f);
            platform.transform.position = new Vector3(5f, 0.5f, 5f);
            platform.GetComponent<Renderer>().sharedMaterial = platformMat;
            platform.GetComponent<MeshFilter>().sharedMesh = LightmappedCube();
            GameObjectUtility.SetStaticEditorFlags(platform, StaticFlags);

            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Block_TooTall";
            block.transform.localScale = new Vector3(2f, 2.5f, 2f);
            block.transform.position = new Vector3(-5f, 1.25f, 5f);
            block.GetComponent<Renderer>().sharedMaterial = platformMat;
            block.GetComponent<MeshFilter>().sharedMesh = LightmappedCube();
            GameObjectUtility.SetStaticEditorFlags(block, StaticFlags);
        }

        /// <summary>
        /// Visible box with a fitted collider by default (CreatePrimitive
        /// already adds one), optionally static.
        /// </summary>
        private static GameObject CreateBox(string name, Vector3 center, Vector3 size, Material material,
            bool collider = true, bool isStatic = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            // Built-in cube meshes carry no lightmap UV channel; swap in the
            // shared lightmapped cube so every structural box can receive
            // baked GI.
            go.GetComponent<MeshFilter>().sharedMesh = LightmappedCube();
            if (!collider)
            {
                var box = go.GetComponent<BoxCollider>();
                if (box != null) Object.DestroyImmediate(box);
            }
            if (isStatic)
                GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            return go;
        }

        /// <summary>
        /// Emissive light bars: warm-white around the main room, cyan inside
        /// the chamber and above its doorway. No colliders, no shadow casting —
        /// bloom makes them read as glowing fixtures.
        /// </summary>
        private static void BuildLightStrips()
        {
            var strip = LoadMaterial("ES_EmissiveStrip");
            var stripCyan = LoadMaterial("ES_EmissiveStripCyan");
            var stripRed = LoadMaterial("ES_EmissiveStripRed");

            Bar("Strip_North_A", new Vector3(-5f, 2.6f, RoomHalf - 0.07f), new Vector3(3f, 0.08f, 0.12f), strip);
            Bar("Strip_North_B", new Vector3(1f, 2.6f, RoomHalf - 0.07f), new Vector3(3f, 0.08f, 0.12f), strip);
            Bar("Strip_North_C", new Vector3(7f, 2.6f, RoomHalf - 0.07f), new Vector3(3f, 0.08f, 0.12f), strip);
            Bar("Strip_South_A", new Vector3(3f, 2.6f, -RoomHalf + 0.07f), new Vector3(3f, 0.08f, 0.12f), strip);
            Bar("Strip_East_A", new Vector3(RoomHalf - 0.07f, 2.6f, -4f), new Vector3(0.12f, 0.08f, 3f), strip);
            Bar("Strip_East_B", new Vector3(RoomHalf - 0.07f, 2.6f, 4f), new Vector3(0.12f, 0.08f, 3f), strip);
            Bar("Strip_West_A", new Vector3(-RoomHalf + 0.07f, 2.6f, -6f), new Vector3(0.12f, 0.08f, 3f), strip);
            Bar("Strip_West_B", new Vector3(-RoomHalf + 0.07f, 2.6f, 0f), new Vector3(0.12f, 0.08f, 3f), strip);

            // Ceiling light panels: their baked emission keeps the ceiling
            // plane and the floor beneath it from reading as a black void.
            Bar("CeilingPanel_A", new Vector3(-1f, WallHeight - 0.06f, 0f), new Vector3(5f, 0.1f, 0.6f), strip);
            Bar("CeilingPanel_B", new Vector3(6f, WallHeight - 0.06f, -3f), new Vector3(5f, 0.1f, 0.6f), strip);
            // Third panel over the spawn-to-center walkway: the main
            // preview (the spawn view) measured 0.121 mean luminance —
            // its open floor was the darkest large area in the frame.
            Bar("CeilingPanel_C", new Vector3(0f, WallHeight - 0.06f, -3f), new Vector3(5f, 0.1f, 0.6f), strip);
            // Complete a center row of lamps down the room's long axis
            // (z -6 / -3 / 0 / 3): reads as proper facility lighting and
            // keeps the ceiling plane itself from reading as a black lid.
            Bar("CeilingPanel_D", new Vector3(-1f, WallHeight - 0.06f, -6f), new Vector3(5f, 0.1f, 0.6f), strip);
            Bar("CeilingPanel_E", new Vector3(-1f, WallHeight - 0.06f, 3f), new Vector3(5f, 0.1f, 0.6f), strip);

            Bar("Strip_Chamber_A", new Vector3(-RoomHalf + 0.07f, 2.6f, 6f), new Vector3(0.12f, 0.08f, 2.5f), stripCyan);
            Bar("Strip_Chamber_B", new Vector3(-RoomHalf + 0.07f, 2.6f, 10f), new Vector3(0.12f, 0.08f, 2.5f), stripCyan);
            Bar("Strip_Doorway", new Vector3(DoorCenterX, DoorHeight + 0.12f, 2f - 0.25f),
                new Vector3(1.3f, 0.06f, 0.1f), stripCyan);

            // Containment-breach beacon on the chamber wall, left of the
            // doorway (pairs with the red emergency point lights).
            Bar("Strip_Alert_Red", new Vector3(DoorCenterX - 1.3f, 2.75f, 1.8f),
                new Vector3(0.45f, 0.1f, 0.08f), stripRed);
        }

        private static void Bar(string name, Vector3 center, Vector3 size, Material material)
        {
            var bar = CreateBox(name, center, size, material, collider: false);
            var renderer = bar.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>
        /// Moody practical lighting: a faint cool key light (the room is
        /// enclosed, so the practicals do the work), warm and cool point
        /// lights over each set-dressed area, a cyan chamber pool, dark cool
        /// ambient, light fog, and the global post-processing volume.
        /// </summary>
        private static void BuildLighting()
        {
            var sun = new GameObject("Sun");
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.7f, 0.8f, 1f);
            light.intensity = 0.65f;
            light.shadows = LightShadows.Soft;
            light.lightmapBakeType = LightmapBakeType.Mixed;

            // Mixed practicals: realtime direct light + shadows, baked
            // indirect bounce. Intensities calibrated against the capture
            // histograms (Logs/img_stats.py): the previous pass averaged
            // 0.056 luminance — roughly 2x too dark — so every practical is
            // about doubled and the tight ranges widened to soften the
            // falloff lines the narrow cones drew on walls and floor.
            Point("Light_Switch_Warm", new Vector3(0f, 3.2f, 10.5f), new Color(1f, 0.55f, 0.2f), 16f, 11f, shadows: true);
            Point("Light_Midroom_Blue", new Vector3(2f, 3f, 0f), new Color(0.45f, 0.6f, 1f), 14f, 26f, shadows: true);
            Point("Light_Mess_Warm", new Vector3(7.5f, 3.2f, -4f), new Color(1f, 0.7f, 0.45f), 11f, 10f, shadows: true);
            Point("Light_Holo_Cool", new Vector3(4f, 3.4f, 2f), new Color(0.5f, 0.8f, 1f), 10f, 10f, shadows: true);
            Point("Light_Bed_Warm", new Vector3(10.5f, 2.5f, 7f), new Color(1f, 0.75f, 0.5f), 6.5f, 7f, shadows: true);
            Point("Light_Cargo_Cool", new Vector3(-4f, 3.2f, -6f), new Color(0.55f, 0.75f, 1f), 10f, 11f, shadows: true);
            Point("Light_NW_Cool", new Vector3(-2f, 3.2f, 6f), new Color(0.5f, 0.7f, 1f), 9f, 11f);
            Point("Light_Chamber_Cyan", new Vector3(-9f, 3.4f, 7f), new Color(0.25f, 0.8f, 1f), 16f, 14f, shadows: true);
            Point("Light_Doorway_Cyan", new Vector3(DoorCenterX, 2.4f, 1.2f), new Color(0.3f, 0.85f, 1f), 9f, 10f);
            Point("Light_Fill_SW", new Vector3(-6f, 3.4f, -8f), new Color(0.5f, 0.65f, 1f), 4f, 16f);
            Point("Light_Fill_Chamber", new Vector3(-10.8f, 2.6f, 9.5f), new Color(0.2f, 0.5f, 0.8f), 3.5f, 9f);
            // Warm practical over the spawn-to-center walkway: with ACES
            // active the main preview's foreground floor was the darkest
            // large area in the frame (ACES crushes values that dim to
            // black), and no other fixture covers it.
            Point("Light_Walkway_Warm", new Vector3(0f, 3.2f, -5f), new Color(1f, 0.75f, 0.5f), 10f, 12f);
            // Cool wash over the chamber's exterior faces (its south wall
            // is a 10 m slab facing the main room) and the west wall —
            // previously lit by nothing, they read as black slabs in the
            // wide main view.
            Point("Light_ChamberExterior_Cool", new Vector3(-10f, 3.2f, -1f), new Color(0.5f, 0.7f, 1f), 6f, 9f);

            // Emergency red: the chamber wing sits under a containment-
            // breach alert — dim red washes at the doorway and in the far
            // corner of the chamber sell the catastrophic experiment.
            Point("Light_Alert_Doorway", new Vector3(-6.6f, 2.2f, 0.6f), new Color(1f, 0.1f, 0.06f), 3f, 6f);
            Point("Light_Alert_Chamber", new Vector3(-11.2f, 2.8f, 10.8f), new Color(1f, 0.12f, 0.07f), 2.5f, 5.5f);

            // Dark, cool ambient + light fog for depth. The bake folds this
            // ambient into the lightmaps (URP Lit skips SH when LIGHTMAP_ON).
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = AmbientColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.fogColor = new Color(0.04f, 0.06f, 0.09f);

            // Global cinematic post-processing volume.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RenderingSetup.VolumeProfilePath);
            if (profile == null)
                Debug.LogWarning($"[EchoShift] Post-process profile missing at {RenderingSetup.VolumeProfilePath}; the scene renders without post-processing.");
            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void Point(string name, Vector3 pos, Color color, float intensity, float range,
            bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Mixed;
        }

        /// <summary>
        /// Baked, box-projected reflection probes: metallic PBR surfaces are
        /// mirrors for their environment, so without probes they render as
        /// lifeless flat grey. One probe covers the main room, one the Echo
        /// chamber; the fully static scene lets them bake once.
        /// </summary>
        private static void BuildReflectionProbes()
        {
            Probe("ES_ReflectionProbe_Room", new Vector3(0f, 2f, 0f), new Vector3(24f, 4f, 24f));
            Probe("ES_ReflectionProbe_Chamber", new Vector3(-9f, 2f, 7f), new Vector3(6f, 4f, 10f));
        }

        private static void Probe(string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.boxProjection = true;
            probe.size = size;
            probe.resolution = 128;
            probe.nearClipPlane = 0.1f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
        }

        /// <summary>
        /// Light probe grid for the dynamic objects (sliding door, player,
        /// Echoes): 7 x 7 x 3 over the main room plus a denser 4 x 4 x 2 grid
        /// inside the Echo chamber, so they pick up the baked bounce.
        /// </summary>
        private static void BuildLightProbes()
        {
            var go = new GameObject("ES_LightProbes");
            var group = go.AddComponent<LightProbeGroup>();
            var probes = new List<Vector3>();
            var heights = new[] { 0.5f, 2f, 3.5f };
            for (int ix = 0; ix < 7; ix++)
                for (int iz = 0; iz < 7; iz++)
                    for (int iy = 0; iy < heights.Length; iy++)
                        probes.Add(new Vector3(
                            Mathf.Lerp(-11f, 11f, ix / 6f),
                            heights[iy],
                            Mathf.Lerp(-11f, 11f, iz / 6f)));
            for (int ix = 0; ix < 4; ix++)
                for (int iz = 0; iz < 4; iz++)
                    for (int iy = 0; iy < 2; iy++)
                        probes.Add(new Vector3(
                            Mathf.Lerp(-11.5f, -6.5f, ix / 3f),
                            iy == 0 ? 0.5f : 2.5f,
                            Mathf.Lerp(2.5f, 11.5f, iz / 3f)));
            group.probePositions = probes.ToArray();
        }

        /// <summary>
        /// Shared cube mesh with a real lightmap UV channel: the six faces
        /// are planar-projected into a 3 x 2 atlas so baked GI can map them
        /// without overlaps (the built-in cube has no second UV channel).
        /// Saved as an asset so scene references survive reloads.
        /// </summary>
        private static Mesh LightmappedCube()
        {
            if (lightmappedCube != null)
                return lightmappedCube;
            lightmappedCube = AssetDatabase.LoadAssetAtPath<Mesh>(LightmappedCubePath);
            if (lightmappedCube != null)
                return lightmappedCube;

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var source = tmp.GetComponent<MeshFilter>().sharedMesh;
            var mesh = Object.Instantiate(source);
            Object.DestroyImmediate(tmp);
            mesh.name = "ES_LightmappedCube";

            var verts = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                var n = normals[i];
                var v = verts[i];
                int slotX, slotY;
                Vector2 p;
                var an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                if (an.y >= an.x && an.y >= an.z)
                {
                    slotX = n.y > 0f ? 0 : 1; slotY = 0;
                    p = new Vector2(v.x, v.z);
                }
                else if (an.x >= an.z)
                {
                    slotX = n.x > 0f ? 2 : 0; slotY = n.x > 0f ? 0 : 1;
                    p = new Vector2(v.z, v.y);
                }
                else
                {
                    slotX = n.z > 0f ? 1 : 2; slotY = 1;
                    p = new Vector2(v.x, v.y);
                }
                uv[i] = new Vector2((slotX + 0.5f + p.x * 0.5f) / 3f, (slotY + 0.5f + p.y * 0.5f) / 2f);
            }
            mesh.SetUVs(1, new List<Vector2>(uv));
            AssetDatabase.CreateAsset(mesh, LightmappedCubePath);
            return lightmappedCube = mesh;
        }

        /// <summary>
        /// Configures baked GI — Progressive lightmapper, baked ambient
        /// occlusion, Baked Indirect mixed lighting — then bakes reflection
        /// probes, lightmaps and light probes in one synchronous pass.
        /// </summary>
        private static void BakeReflections()
        {
            var settings = new LightingSettings
            {
                bakedGI = true,
                realtimeGI = false,
                mixedBakeMode = MixedLightingMode.IndirectOnly,
                ao = true,
                aoMaxDistance = 1.5f,
                aoExponentIndirect = 2f,
                aoExponentDirect = 0f,
                // OpenImage (Intel, CPU) denoisers remove the speckle noise
                // the raw progressive samples leave on large surfaces.
                denoiserTypeDirect = LightingSettings.DenoiserType.OpenImage,
                denoiserTypeIndirect = LightingSettings.DenoiserType.OpenImage,
                denoiserTypeAO = LightingSettings.DenoiserType.OpenImage,
                // 20 texels per metre so contact shadows around props are
                // actually resolved (10 was too coarse to ground them).
                lightmapResolution = 20f,
                lightmapMaxSize = 1024,
            };
            Lightmapping.lightingSettings = settings;

            bool ok;
            try
            {
                ok = Lightmapping.Bake();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[EchoShift] Reflection bake threw: {ex.Message}");
                ok = false;
            }
            // The bake can leave the scene with the project default ambient;
            // re-assert ours so previews and play mode match.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = AmbientColor;

            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude);
            int baked = 0;
            foreach (var probe in probes)
                if (probe.bakedTexture != null)
                    baked++;
            Debug.Log($"[EchoShift] GI bake {(ok ? "completed" : "failed")}: {baked}/{probes.Length} reflection probes, {LightmapSettings.lightmaps.Length} lightmap(s).");
        }

        private static void BuildPlayerRig(PlayerConfig config, InputActionAsset inputAsset, EchoConfig echoConfig, Material echoMaterial)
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

            // Temporal rig: recorder + rewind controller on the player,
            // Echo manager beside it.
            var recorder = player.AddComponent<TimeRecorder>();
            SerializedField.Set(recorder, "config", echoConfig);
            SerializedField.Set(recorder, "interactor", interactor);
            SerializedField.Set(recorder, "playerController", playerController);

            var echoManagerGo = new GameObject("EchoManager");
            var echoManager = echoManagerGo.AddComponent<EchoManager>();
            SerializedField.Set(echoManager, "config", echoConfig);
            SerializedField.Set(echoManager, "echoMaterial", echoMaterial);

            var timeController = player.AddComponent<TimeController>();
            SerializedField.Set(timeController, "input", gameInput);
            SerializedField.Set(timeController, "recorder", recorder);
            SerializedField.Set(timeController, "playerController", playerController);
            SerializedField.Set(timeController, "playerCamera", playerCamera);
            SerializedField.Set(timeController, "echoManager", echoManager);
            SerializedField.Set(timeController, "config", echoConfig);
        }

        private static SwitchObject BuildSwitch(Material offMat, Material onMat, Material lampOff, Material lampOn)
        {
            // Switch panel mounted proud of the north wall. The wall's
            // inner face sits at z = RoomHalf; the old RoomHalf -
            // WallThickness offset left the panel floating 0.3 m off it.
            float wallFaceZ = RoomHalf;
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "TestSwitch";
            panel.transform.localScale = new Vector3(0.4f, 0.4f, 0.12f);
            panel.transform.position = new Vector3(0f, 1.4f, wallFaceZ - 0.07f);
            panel.GetComponent<Renderer>().sharedMaterial = offMat;

            var sw = panel.AddComponent<SwitchObject>();
            SerializedField.Set(sw, "prompt", "Press E to flip switch");
            SerializedField.Set(sw, "stableId", "switch.test");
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
            lamp.transform.position = new Vector3(0f, WallHeight - 0.05f, 9f);
            lamp.GetComponent<Renderer>().sharedMaterial = lampOff;
            var lampSwitch = lamp.AddComponent<SwitchObject>();
            SerializedField.Set(lampSwitch, "prompt", "Lamp (mirrors test switch)");
            SerializedField.Set(lampSwitch, "visualRenderer", lamp.GetComponent<Renderer>());
            SerializedField.Set(lampSwitch, "offMaterial", lampOff);
            SerializedField.Set(lampSwitch, "onMaterial", lampOn);
            SerializedField.Set(lampSwitch, "stableId", "lamp.test");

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
            promptText.GetComponent<MeshRenderer>().sharedMaterial = LoadOrCreatePromptFontMaterial(textMesh);
            promptText.SetActive(false);

            var promptUI = promptRoot.AddComponent<InteractionPromptUI>();
            var interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            SerializedField.Set(promptUI, "interactor", interactor);
            SerializedField.Set(promptUI, "textMesh", textMesh);

            return sw;
        }

        /// <summary>
        /// North-west chamber: corrugated-metal partition walls around a
        /// walk-through doorway, the kit's door-single panel uniformly
        /// scaled to seal it, plus a console switch inside. This is the
        /// sandbox for the Echo mechanic: record flipping the main switch,
        /// rewind, and watch an Echo open the door for you.
        /// </summary>
        private static void BuildEchoChamber(StationKit kit, SwitchObject testSwitch,
            Material switchOff, Material switchOn)
        {
            var chamberBase = LoadMaterial("ES_ChamberWall");

            // East partition wall (x = -6, z from 2 to 12).
            var east = TiledVariant("ES_ChamberWall_East", chamberBase, new Vector2(10f, WallHeight));
            CreateBox("ChamberWall_East", new Vector3(-6f, WallHeight * 0.5f, 7f),
                new Vector3(WallThickness, WallHeight, 10f), east);

            // South partition wall (z = 2) with a walk-through doorway at DoorCenterX.
            float gapMin = DoorCenterX - DoorWidth * 0.5f;
            float gapMax = DoorCenterX + DoorWidth * 0.5f;

            var left = TiledVariant("ES_ChamberWall_Left", chamberBase, new Vector2(gapMin + RoomHalf, WallHeight));
            CreateBox("ChamberWall_Left", new Vector3((-RoomHalf + gapMin) * 0.5f, WallHeight * 0.5f, 2f),
                new Vector3(gapMin + RoomHalf, WallHeight, WallThickness), left);

            var right = TiledVariant("ES_ChamberWall_Right", chamberBase, new Vector2(-6f - gapMax, WallHeight));
            CreateBox("ChamberWall_Right", new Vector3((gapMax - 6f) * 0.5f, WallHeight * 0.5f, 2f),
                new Vector3(-6f - gapMax, WallHeight, WallThickness), right);

            var header = TiledVariant("ES_ChamberWall_Header", chamberBase, new Vector2(DoorWidth, WallHeight - DoorHeight));
            CreateBox("ChamberWall_Header", new Vector3(DoorCenterX, (DoorHeight + WallHeight) * 0.5f, 2f),
                new Vector3(DoorWidth, WallHeight - DoorHeight, WallThickness), header);

            // Door frame: proud jambs and lintel give the doorway physical depth.
            var frameMat = LoadMaterial("ES_Door");
            CreateBox("DoorFrame_JambLeft", new Vector3(gapMin - 0.07f, DoorHeight * 0.5f, 2f),
                new Vector3(0.14f, DoorHeight, WallThickness + 0.2f), frameMat);
            CreateBox("DoorFrame_JambRight", new Vector3(gapMax + 0.07f, DoorHeight * 0.5f, 2f),
                new Vector3(0.14f, DoorHeight, WallThickness + 0.2f), frameMat);
            CreateBox("DoorFrame_Lintel", new Vector3(DoorCenterX, DoorHeight + 0.03f, 2f),
                new Vector3(DoorWidth + 0.42f, 0.12f, WallThickness + 0.2f), frameMat);

            // Sliding door: the kit's door-single panel uniformly scaled to
            // the gap; it sinks into the floor while the main test switch is
            // on. The pivot sits at the panel's bottom-center, so scaling
            // keeps its foot at y = 0.
            var door = kit.Place("door-single", new Vector3(DoorCenterX, 0f, 2f), 0f, 0f, "ChamberDoor",
                addCollider: true, isStatic: false);
            // Slightly narrower and thinner than the gap: at exact gap size
            // the panel's faces end up coplanar with the jambs and the wall
            // and z-fight.
            // Place() already scaled the panel to exactly fill the gap
            // (kit.DoorHeight now holds the scaled height); only the
            // anti-z-fight shrink remains, applied on top of the kit scale.
            door.transform.localScale = new Vector3(0.96f, 1f, 0.9f) * kit.Scale;
            var doorRenderer = door.GetComponentInChildren<Renderer>();
            if (doorRenderer != null)
                doorRenderer.sharedMaterial = LoadMaterial("ES_Door");
            var slidingDoor = door.AddComponent<SlidingDoor>();
            SerializedField.Set(slidingDoor, "trigger", testSwitch);
            SerializedField.Set(slidingDoor, "openOffset", new Vector3(0f, -(DoorHeight + 0.3f), 0f));

            // Console bank: a wide terminal plus a system cabinet against
            // the west wall, measured flush with the wall face. The cabinet
            // is the interactable — activating it lights the whole unit up
            // orange, so the console reads as a real machine powering on
            // instead of a glowing cube. It stays non-static so the runtime
            // material swap is safe and it samples the light-probe grid.
            var bankSize = kit.Measure("computer-wide");
            float bankX = -RoomHalf + bankSize.z * 0.5f;
            kit.Place("computer-wide", new Vector3(bankX, 0f, 5.4f), 0f, 90f, "ChamberConsoleBank",
                addCollider: true, autoOrient: false);

            var consoleSize = kit.Measure("computer-system");
            float consoleX = -RoomHalf + consoleSize.z * 0.5f;
            var consoleGo = kit.Place("computer-system", new Vector3(consoleX, 0f, 8.4f), 0f, 90f,
                "ChamberConsole", addCollider: true, autoOrient: false, isStatic: false);
            if (consoleGo != null)
            {
                foreach (var r in consoleGo.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = switchOff;
                var consoleRenderer = consoleGo.GetComponentInChildren<Renderer>();
                var consoleSwitch = consoleGo.AddComponent<SwitchObject>();
                SerializedField.Set(consoleSwitch, "prompt", "Press E to activate console");
                SerializedField.Set(consoleSwitch, "visualRenderer", consoleRenderer);
                SerializedField.Set(consoleSwitch, "offMaterial", switchOff);
                SerializedField.Set(consoleSwitch, "onMaterial", switchOn);
                SerializedField.Set(consoleSwitch, "stableId", "switch.chamber");
            }
        }

        /// <summary>
        /// Set dressing: workstations, holo table, mess corner, bunk, cargo,
        /// pipes, wall architecture and the disaster's debris — all with
        /// bounds-fitted colliders, wall pieces measured flush to the wall
        /// faces so nothing floats.
        /// </summary>
        private static void BuildProps(StationKit kit)
        {
            // Wall-adjacent pieces are placed flush: the kit measures each
            // piece, so its back sits exactly on the wall face (fixed-depth
            // guesses left consoles and pipes visibly floating off walls).
            float sysDepth = kit.Measure("computer-system").z;
            float screenDepth = kit.Measure("computer-screen").z;
            float wideDepth = kit.Measure("computer-wide").z;
            float bedWidth = Mathf.Min(kit.Measure("bed-single").x, kit.Measure("bed-single").z);
            float displayDepth = kit.Measure("display-wall").z;
            float pipeDiameter = Mathf.Min(kit.Measure("pipe").x, kit.Measure("pipe").z);

            // Workstations along the north wall, east of the main switch.
            kit.Place("computer-system", new Vector3(4f, 0f, RoomHalf - sysDepth * 0.5f), 0f, 180f, "Prop_ComputerSystem",
                addCollider: true, autoOrient: false);
            kit.Place("computer-screen", new Vector3(6.9f, 0f, RoomHalf - screenDepth * 0.5f), 0f, 180f, "Prop_ComputerScreen",
                addCollider: true, autoOrient: false);

            // Holo table east of the room center.
            kit.Place("table-display-planet", new Vector3(4f, 0f, 2f), 0f, 0f, "Prop_PlanetTable",
                addCollider: true, autoOrient: false);

            // Mess corner (south-east): table + chairs.
            kit.Place("table", new Vector3(7.5f, 0f, -4f), 0f, 90f, "Prop_Table",
                addCollider: true, autoOrient: false);
            kit.Place("chair", new Vector3(6.0f, 0f, -4f), 0f, 90f, "Prop_ChairA",
                addCollider: true, autoOrient: false);
            kit.Place("chair", new Vector3(9.0f, 0f, -4f), 0f, -90f, "Prop_ChairB",
                addCollider: true, autoOrient: false);

            // Bunk against the east wall.
            kit.Place("bed-single", new Vector3(RoomHalf - bedWidth * 0.5f, 0f, 7f), 0f, 0f, "Prop_Bed",
                addCollider: true, longAxisX: false);

            // Cargo (south-west, clear of the chamber doorway).
            kit.Place("container", new Vector3(-10f, 0f, -9f), 0f, 0f, "Prop_ContainerA",
                addCollider: true, autoOrient: false);
            // Second tall container against the west wall, between the
            // chamber and the cargo corner (its old spot interpenetrated
            // both ContainerA and the knocked-over container).
            kit.Place("container-tall", new Vector3(-10.2f, 0f, -4f), 0f, 0f, "Prop_ContainerB",
                addCollider: true, autoOrient: false);

            // Pipes running along the east wall, snug to the wall face.
            float pipeX = RoomHalf - pipeDiameter * 0.5f;
            kit.Place("pipe", new Vector3(pipeX, 0f, -6f), 0f, 0f, "Prop_PipeA",
                addCollider: true, longAxisX: false);
            kit.Place("pipe", new Vector3(pipeX, 0f, -2f), 0f, 0f, "Prop_PipeB",
                addCollider: true, longAxisX: false);
            kit.Place("pipe", new Vector3(pipeX, 0f, 2f), 0f, 0f, "Prop_PipeC",
                addCollider: true, longAxisX: false);

            // Wall display on the south wall.
            kit.Place("display-wall", new Vector3(3f, 0f, -RoomHalf + displayDepth * 0.5f), 0f, 0f, "Prop_DisplayWall",
                addCollider: true, autoOrient: false);

            // Structural greebles: vertical pipes in the room corners.
            float cornerOffset = RoomHalf - pipeDiameter * 0.5f;
            kit.Place("pipe", new Vector3(cornerOffset, 0f, cornerOffset), 0f, 0f, "Prop_Pipe_NE",
                addCollider: true, longAxisX: false, pitch: 90f);
            kit.Place("pipe", new Vector3(-cornerOffset, 0f, cornerOffset), 0f, 0f, "Prop_Pipe_NW",
                addCollider: true, longAxisX: false, pitch: 90f);
            kit.Place("pipe", new Vector3(cornerOffset, 0f, -cornerOffset), 0f, 0f, "Prop_Pipe_SE",
                addCollider: true, longAxisX: false, pitch: 90f);
            kit.Place("pipe", new Vector3(-cornerOffset, 0f, -cornerOffset), 0f, 0f, "Prop_Pipe_SW",
                addCollider: true, longAxisX: false, pitch: 90f);

            // Extra cargo stacked in the south-west corner.
            kit.Place("container-wide", new Vector3(-6.5f, 0f, -10.3f), 0f, 0f, "Prop_ContainerWide",
                addCollider: true, autoOrient: false);
            kit.Place("container-flat", new Vector3(-4.2f, 0f, -10.7f), 0f, 0f, "Prop_ContainerFlat",
                addCollider: true, autoOrient: false);

            // Wide console along the north wall.
            kit.Place("computer-wide", new Vector3(9.7f, 0f, RoomHalf - wideDepth * 0.5f), 0f, 180f, "Prop_ComputerWide",
                addCollider: true, autoOrient: false);

            // Raised floor platform as a loading dock against the south
            // wall (the kit's floor-panel is a 3 x 3 x 0.9 m riser — too
            // big to tile mid-room without walling off the walkways).
            kit.Place("floor-panel", new Vector3(6f, 0f, -10f), 0.002f, 0f, "Prop_FloorPanelA", addCollider: true);

            // --- Wall architecture: pillars and detail panels break the
            // flat wall runs so the room reads as a built space, not a box.
            // NOTE: wall-pillar pieces are 4 m wide x 3 m tall slabs at kit
            // scale — far too dominant for these 24 m walls and they swallow
            // the light strips, so they are deliberately not used.

            var detailDepth = kit.Measure("wall-detail").z;
            if (detailDepth > 0f)
            {
                // Vertical wall trim panels (near-full-height at kit
                // scale, so they start close to the floor).
                kit.Place("wall-detail", new Vector3(-7.5f, 0.2f, RoomHalf - detailDepth * 0.5f), 0f, 180f, "Prop_WallDetail_N1",
                    addCollider: false, autoOrient: false);
                kit.Place("wall-detail", new Vector3(0.5f, 0.2f, -RoomHalf + detailDepth * 0.5f), 0f, 0f, "Prop_WallDetail_S1",
                    addCollider: false, autoOrient: false);
                kit.Place("wall-detail", new Vector3(RoomHalf - detailDepth * 0.5f, 0.2f, -4f), 0f, -90f, "Prop_WallDetail_E1",
                    addCollider: false, autoOrient: false);
            }

            // Ceiling conduit run above the loading dock: three pipe
            // segments mounted flush to the 4 m ceiling (bottomY 2.5 +
            // 1.5 m diameter = touching the ceiling plane, so they read
            // as mounted infrastructure, not floating debris). NOTE:
            // Place() grounds props by default — elevation must go in
            // the bottomY parameter; the y inside the position vector
            // is ignored.
            kit.Place("pipe", new Vector3(-1.5f, 0f, -11.4f), 2.5f, 0f, "Prop_PipeOverhead_A",
                addCollider: false, longAxisX: true);
            kit.Place("pipe", new Vector3(-0.65f, 0f, -11.4f), 2.5f, 0f, "Prop_PipeOverhead_B",
                addCollider: false, longAxisX: true);
            kit.Place("pipe", new Vector3(0.2f, 0f, -11.4f), 2.5f, 0f, "Prop_PipeOverhead_C",
                addCollider: false, longAxisX: true);

            // Workstation cluster: a big lab bench with its chair pulled
            // up, south-west of the room center under the fill light. (The
            // kit's computer-screen is a 4 m console — far too big to sit
            // on a table, so the bench stays bare.)
            kit.Place("table-large", new Vector3(-4f, 0f, -7.5f), 0f, 0f, "Prop_TableLarge",
                addCollider: true, autoOrient: false);
            kit.Place("chair", new Vector3(-4f, 0f, -5.3f), 0f, 180f, "Prop_ChairWork",
                addCollider: true, autoOrient: false);

            // --- The disaster: the facility was abandoned mid-shift, so
            // furniture lies where the emergency threw it.
            // A chair tipped onto its back beside the mess table.
            kit.Place("chair", new Vector3(10.5f, 0f, -4.6f), 0f, 200f, "Prop_ChairTipped",
                addCollider: true, autoOrient: false, pitch: 85f);
            // A tall container on its side, thrown by the blast.
            kit.Place("container-tall", new Vector3(-7.6f, 0f, -7.6f), 0f, 25f, "Prop_ContainerKnocked",
                addCollider: true, autoOrient: false, pitch: 90f);
            // A console dropped mid-carry during the evacuation, near the
            // bunks (its old spot covered the player's spawn point).
            kit.Place("computer-screen", new Vector3(7.8f, 0f, 6.5f), 0f, 15f, "Prop_ScreenDropped",
                addCollider: true, autoOrient: false, pitch: 90f);
        }

        /// <summary>
        /// Logs any pair of placed props whose bounds strictly interpenetrate
        /// (touching is fine — propped and stacked props are intended).
        /// </summary>
        private static void WarnOverlappingProps()
        {
            int overlaps = 0;
            for (int i = 0; i < placedProps.Count; i++)
                for (int j = i + 1; j < placedProps.Count; j++)
                {
                    var a = placedProps[i].bounds;
                    var b = placedProps[j].bounds;
                    Vector3 min = Vector3.Max(a.min, b.min);
                    Vector3 max = Vector3.Min(a.max, b.max);
                    Vector3 overlap = max - min;
                    if (overlap.x > 0.01f && overlap.y > 0.01f && overlap.z > 0.01f)
                    {
                        Debug.LogWarning($"[EchoShift] PROP OVERLAP: {placedProps[i].name} <-> {placedProps[j].name} ({overlap.x:F2} x {overlap.y:F2} x {overlap.z:F2} m).");
                        overlaps++;
                    }
                }
            Debug.Log($"[EchoShift] Prop overlap check: {overlaps} overlapping pair(s) among {placedProps.Count} placed props.");
        }

        private static Material LoadMaterial(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");
            if (material == null)
                Debug.LogError($"[EchoShift] Material '{name}.mat' missing; run 'Echo Shift > Generate Project Assets' first (RenderingSetup creates the material library).");
            return material;
        }

        /// <summary>
        /// Per-wall tiling variant of a base PBR material, so every chamber
        /// surface keeps the same physical texture scale (1 m repeats —
        /// dense enough that the corrugated profile reads as sheet metal).
        /// </summary>
        private static Material TiledVariant(string name, Material baseMaterial, Vector2 tiling)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                AssetDatabase.DeleteAsset(path);

            var variant = new Material(baseMaterial);
            variant.name = name;
            variant.SetTextureScale("_BaseMap", tiling);
            variant.SetTextureScale("_BumpMap", tiling);
            variant.SetTextureScale("_MetallicGlossMap", tiling);
            AssetDatabase.CreateAsset(variant, path);
            return variant;
        }

        /// <summary>
        /// URP-safe font material for the world-space prompt TextMesh (the
        /// built-in GUI/Text shader is not supported by URP).
        /// </summary>
        private static Material LoadOrCreatePromptFontMaterial(TextMesh textMesh)
        {
            string path = $"{MaterialsDir}/ES_PromptFont.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            try
            {
                var font = textMesh.font;
                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                var fontMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                fontMat.name = "ES_PromptFont";
                fontMat.SetFloat("_Surface", 1f);
                fontMat.SetFloat("_Blend", 0f);
                fontMat.SetOverrideTag("RenderType", "Transparent");
                fontMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                fontMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                fontMat.SetInt("_ZWrite", 0);
                fontMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                fontMat.renderQueue = (int)RenderQueue.Transparent;
                fontMat.SetTexture("_BaseMap", font.material.mainTexture);
                AssetDatabase.CreateAsset(fontMat, path);
                return fontMat;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[EchoShift] Prompt font material fallback: {ex.Message}");
                return textMesh.font != null ? textMesh.font.material : null;
            }
        }
    }
}