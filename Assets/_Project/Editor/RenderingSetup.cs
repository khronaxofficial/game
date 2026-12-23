using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EchoShift.EditorTools
{
    /// <summary>
    /// Realistic rendering setup for ECHO SHIFT. Called from
    /// ProjectSetup.GenerateAll once the URP package is installed:
    ///  - fixes PBR texture import settings (normal maps, linear data maps);
    ///  - packs metal + roughness maps into the R = metal / A = smoothness
    ///    texture that URP Lit expects;
    ///  - creates the URP Lit material library (tiled metal floor / walls /
    ///    ceiling, corrugated-metal chamber, props, door, emissive light
    ///    strips, transparent Echo hologram);
    ///  - creates the URP pipeline asset (HDR, 4x MSAA, SSAO renderer
    ///    feature, per-pixel additional light shadows) and makes it the
    ///    project default;
    ///  - creates the cinematic post-processing profile (bloom, ACES tone
    ///    mapping, contrast, vignette) used by the scene's global volume.
    /// </summary>
    public static class RenderingSetup
    {
        public const string RenderingDir = "Assets/_Project/Art/Rendering";
        public const string PipelineAssetPath = RenderingDir + "/URP Asset.asset";
        public const string RendererDataPath = RenderingDir + "/URP Renderer.asset";
        public const string SSAOFeaturePath = RenderingDir + "/SSAO Feature.asset";
        public const string VolumeProfilePath = RenderingDir + "/Post Process Profile.asset";

        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string TexturesDir = "Assets/_Project/Art/Textures";
        private const string FloorTexDir = TexturesDir + "/MetalPlates003";
        private const string WallTexDir = TexturesDir + "/metal_plate_02";
        private const string ChamberTexDir = TexturesDir + "/box_profile_metal_sheet";

        [MenuItem("Echo Shift/Install URP")]
        public static void InstallURP()
        {
            var request = Client.Add("com.unity.render-pipelines.universal");
            while (!request.IsCompleted)
                System.Threading.Thread.Sleep(100);

            if (request.Status == StatusCode.Success)
                Debug.Log($"[EchoShift] URP_INSTALL_OK {request.Result.version}");
            else
                Debug.LogError($"[EchoShift] URP_INSTALL_FAIL {request.Error.message}");
        }

        public static void Generate()
        {
            EnsureRenderingFolder();
            DeleteStaleAssets();
            FixTextureImporters();
            FixKitLightmapUvs();
            PackMetallicSmoothness();
            CreateMaterials();
            CreatePipelineAsset();
            CreateVolumeProfile();
            Debug.Log("[EchoShift] Rendering setup complete (URP + PBR materials + post-processing).");
        }

        private static void EnsureRenderingFolder()
        {
            if (!AssetDatabase.IsValidFolder(RenderingDir))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Rendering");
        }

        /// <summary>Rendering assets are regenerated from scratch on every run.</summary>
        private static void DeleteStaleAssets()
        {
            foreach (var path in new[] { PipelineAssetPath, RendererDataPath, SSAOFeaturePath, VolumeProfilePath })
                if (File.Exists(path))
                    AssetDatabase.DeleteAsset(path);
        }

        /// <summary>
        /// Normal maps get the NormalMap import type; roughness/metal/AO maps
        /// are linear (sRGB off); color maps stay sRGB. Everything repeats and
        /// gets 8x aniso for grazing-angle sharpness.
        /// </summary>
        private static void FixTextureImporters()
        {
            int fixedCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                bool isColor = file.Contains("_color") || file.Contains("_diff");
                bool isNormal = file.Contains("normalgl") || file.Contains("nor_gl");
                bool isData = !isColor && !isNormal &&
                    (file.Contains("roughness") || file.Contains("metalness") || file.Contains("_metal_")
                     || file.Contains("_rough_") || file.Contains("_ao_") || file.Contains("displacement")
                     || file.Contains("metalsmooth"));

                bool dirty = false;
                if (isNormal && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    dirty = true;
                }
                bool wantSRgb = !isNormal && !isData;
                if (importer.sRGBTexture != wantSRgb)
                {
                    importer.sRGBTexture = wantSRgb;
                    dirty = true;
                }
                if (importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    dirty = true;
                }
                if (importer.anisoLevel != 8)
                {
                    importer.anisoLevel = 8;
                    dirty = true;
                }
                if (!importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = true;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    fixedCount++;
                }
            }
            Debug.Log($"[EchoShift] Texture import settings fixed for {fixedCount} texture(s).");
        }

        /// <summary>
        /// Kenney kit FBX meshes ship without a lightmap UV channel, so their
        /// importers are switched to auto-generate secondary UVs — baked GI
        /// needs that channel to place the pieces in lightmaps.
        /// </summary>
        private static void FixKitLightmapUvs()
        {
            int fixedCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null || importer.generateSecondaryUV)
                    continue;
                importer.generateSecondaryUV = true;
                importer.SaveAndReimport();
                fixedCount++;
            }
            Debug.Log($"[EchoShift] Lightmap UV generation enabled for {fixedCount} kit model(s).");
        }

        /// <summary>
        /// URP Lit reads metallic from R and smoothness from A of a single
        /// metallic map, so the downloaded metal + roughness maps are merged
        /// into one PNG (A = 1 - roughness).
        /// </summary>
        private static void PackMetallicSmoothness()
        {
            var noise = GenerateNoise(256, 8);
            Pack(FloorTexDir + "/MetalPlates003_1K-JPG_Metalness.jpg",
                 FloorTexDir + "/MetalPlates003_1K-JPG_Roughness.jpg",
                 FloorTexDir + "/ES_Floor_MetalSmooth.png", noise);
            Pack(WallTexDir + "/metal_plate_02_metal_1k.jpg",
                 WallTexDir + "/metal_plate_02_rough_1k.jpg",
                 WallTexDir + "/ES_Wall_MetalSmooth.png", noise);
            Pack(ChamberTexDir + "/box_profile_metal_sheet_metal_1k.jpg",
                 ChamberTexDir + "/box_profile_metal_sheet_rough_1k.jpg",
                 ChamberTexDir + "/ES_Chamber_MetalSmooth.png", noise);
        }

        private static void Pack(string metalPath, string roughPath, string outPath, float[,] noise)
        {
            if (!File.Exists(metalPath) || !File.Exists(roughPath))
            {
                Debug.LogWarning($"[EchoShift] PackMetallicSmoothness: missing {metalPath} or {roughPath}; skipped.");
                return;
            }

            var metal = LoadLinearTexture(metalPath);
            var rough = LoadLinearTexture(roughPath);
            Color[] px = metal.GetPixels();
            Color[] r = rough.GetPixels();
            int n = Mathf.Min(px.Length, r.Length);
            int width = metal.width;
            int noiseSize = noise.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                int nx = (i % width) * noiseSize / width;
                int ny = (i / width) * noiseSize / width;
                float grime = noise[ny, nx];
                // Bare-metal maps are ~1.0 metallic, which leaves almost no
                // diffuse albedo — the room can never bounce or receive
                // ambient light and reads as black voids. Scaling metal down
                // to 0.7 keeps 30% diffuse so surfaces read as worn painted
                // metal and the baked GI actually shows.
                px[i].r *= 0.7f;
                px[i].g *= 0.7f;
                px[i].b *= 0.7f;
                // smoothness = 1 - roughness, dulled globally and broken up
                // by grime so reflections read as scuffed metal, not mirrors.
                px[i].a = Mathf.Clamp01((1f - r[i].r) * 0.85f * (0.7f + 0.5f * grime));
            }

            var packed = new Texture2D(metal.width, metal.height, TextureFormat.RGBA32, false, true);
            packed.SetPixels(px);
            packed.Apply();
            File.WriteAllBytes(outPath, packed.EncodeToPNG());
            Object.DestroyImmediate(metal);
            Object.DestroyImmediate(rough);
            Object.DestroyImmediate(packed);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(outPath) as TextureImporter;
            if (importer != null)
            {
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            Debug.Log($"[EchoShift] Packed metallic+smoothness map: {outPath}");
        }

        private static Texture2D LoadLinearTexture(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!tex.LoadImage(File.ReadAllBytes(path)))
                Debug.LogWarning($"[EchoShift] Failed to load image {path}.");
            return tex;
        }

        /// <summary>
        /// Bakes grime into a color map: every pixel is scaled by tileable
        /// noise (0.8 - 1.2) so surfaces get subtle dirt patches instead of
        /// a perfectly uniform tint. Returns the original path on failure.
        /// </summary>
        private static string GrungeColor(string sourcePath, string outPath, float[,] noise)
        {
            if (!File.Exists(sourcePath))
            {
                Debug.LogWarning($"[EchoShift] GrungeColor: missing {sourcePath}; using source.");
                return sourcePath;
            }

            var tex = LoadLinearTexture(sourcePath);
            Color[] px = tex.GetPixels();
            int width = tex.width;
            int noiseSize = noise.GetLength(0);
            for (int i = 0; i < px.Length; i++)
            {
                int nx = (i % width) * noiseSize / width;
                int ny = (i / width) * noiseSize / width;
                float g = 0.8f + 0.4f * noise[ny, nx]; // 0.8 .. 1.2
                px[i] = new Color(
                    Mathf.Clamp01(px[i].r * g),
                    Mathf.Clamp01(px[i].g * g),
                    Mathf.Clamp01(px[i].b * g),
                    px[i].a);
            }

            var grunged = new Texture2D(width, tex.height, TextureFormat.RGBA32, false, true);
            grunged.SetPixels(px);
            grunged.Apply();
            File.WriteAllBytes(outPath, grunged.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(grunged);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(outPath) as TextureImporter;
            if (importer != null)
            {
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            Debug.Log($"[EchoShift] Grime baked into color map: {outPath}");
            return outPath;
        }

        /// <summary>Tileable 3-octave value noise, values in [0, 1].</summary>
        private static float[,] GenerateNoise(int size, int basePeriod)
        {
            var noise = new float[size, size];
            float max = 0f;
            for (int oct = 0; oct < 3; oct++)
            {
                int period = basePeriod << oct;
                float amp = 1f / (oct + 1f);
                max += amp;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x * period / (float)size;
                        float fy = y * period / (float)size;
                        int x0 = (int)fx, y0 = (int)fy;
                        float tx = Mathf.SmoothStep(0f, 1f, fx - x0);
                        float ty = Mathf.SmoothStep(0f, 1f, fy - y0);
                        int wx0 = x0 % period, wx1 = (x0 + 1) % period;
                        int wy0 = y0 % period, wy1 = (y0 + 1) % period;
                        float v = Mathf.Lerp(
                            Mathf.Lerp(Hash(wx0, wy0, period), Hash(wx1, wy0, period), tx),
                            Mathf.Lerp(Hash(wx0, wy1, period), Hash(wx1, wy1, period), tx),
                            ty);
                        noise[y, x] += v * amp;
                    }
                }
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    noise[y, x] /= max;
            return noise;
        }

        /// <summary>Deterministic per-lattice hash in [0, 1].</summary>
        private static float Hash(int x, int y, int seed)
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            n = (n << 13) ^ n;
            n = n * (n * n * 15731u + 789221u) + 1376312589u;
            return (n & 0x7fffffff) / 2147483647f;
        }

        /// <summary>
        /// Recreates the whole material library with URP Lit. The previous
        /// Built-in Standard materials render magenta under URP, so every
        /// material is regenerated from scratch.
        /// </summary>
        private static void CreateMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

            var noise = GenerateNoise(256, 8);

            // Floor: ambientCG MetalPlates003 — 1 m plates tiled across the 24 m slab.
            var floor = LitMaterial("ES_Floor");
            ApplyPbr(floor,
                LoadTex(GrungeColor(FloorTexDir + "/MetalPlates003_1K-JPG_Color.jpg",
                    FloorTexDir + "/ES_Floor_ColorGrunge.png", noise)),
                LoadTex(FloorTexDir + "/MetalPlates003_1K-JPG_NormalGL.jpg"),
                LoadTex(FloorTexDir + "/ES_Floor_MetalSmooth.png"));
            SetTiling(floor, new Vector2(24f, 24f));

            // Outer walls: Poly Haven metal_plate_02 — 2 m repeats over 24 x 4 m faces.
            var wall = LitMaterial("ES_Wall");
            ApplyPbr(wall,
                LoadTex(GrungeColor(WallTexDir + "/metal_plate_02_diff_1k.jpg",
                    WallTexDir + "/ES_Wall_ColorGrunge.png", noise)),
                LoadTex(WallTexDir + "/metal_plate_02_nor_gl_1k.jpg"),
                LoadTex(WallTexDir + "/ES_Wall_MetalSmooth.png"));
            SetTiling(wall, new Vector2(12f, 2f));

            // Ceiling: same plates, darker tint, 2 m repeats.
            var ceiling = LitMaterial("ES_Ceiling");
            ApplyPbr(ceiling,
                LoadTex(WallTexDir + "/ES_Wall_ColorGrunge.png"),
                LoadTex(WallTexDir + "/metal_plate_02_nor_gl_1k.jpg"),
                LoadTex(WallTexDir + "/ES_Wall_MetalSmooth.png"));
            ceiling.SetColor("_BaseColor", new Color(0.55f, 0.6f, 0.66f));
            SetTiling(ceiling, new Vector2(12f, 12f));

            // Chamber: Poly Haven corrugated box-profile sheet; per-wall tiling
            // variants are derived by the scene builder.
            var chamber = LitMaterial("ES_ChamberWall");
            ApplyPbr(chamber,
                LoadTex(GrungeColor(ChamberTexDir + "/box_profile_metal_sheet_diff_1k.jpg",
                    ChamberTexDir + "/ES_Chamber_ColorGrunge.png", noise)),
                LoadTex(ChamberTexDir + "/box_profile_metal_sheet_nor_gl_1k.jpg"),
                LoadTex(ChamberTexDir + "/ES_Chamber_MetalSmooth.png"));

            // Props & door: plain dark metal (the kit's atlas UVs break tiling).
            var prop = LitMaterial("ES_Prop");
            prop.SetColor("_BaseColor", new Color(0.52f, 0.55f, 0.58f));
            prop.SetFloat("_Metallic", 0.6f);
            prop.SetFloat("_Smoothness", 0.4f);

            var door = LitMaterial("ES_Door");
            door.SetColor("_BaseColor", new Color(0.32f, 0.36f, 0.42f));
            door.SetFloat("_Metallic", 0.75f);
            door.SetFloat("_Smoothness", 0.55f);

            var platform = LitMaterial("ES_Platform");
            platform.SetColor("_BaseColor", new Color(0.25f, 0.28f, 0.33f));
            platform.SetFloat("_Metallic", 0.6f);
            platform.SetFloat("_Smoothness", 0.5f);

            // Switch / lamp state materials.
            var switchOff = LitMaterial("ES_SwitchOff");
            switchOff.SetColor("_BaseColor", new Color(0.08f, 0.08f, 0.10f));
            switchOff.SetFloat("_Metallic", 0.3f);
            switchOff.SetFloat("_Smoothness", 0.3f);

            var switchOn = LitMaterial("ES_SwitchOn");
            switchOn.SetColor("_BaseColor", new Color(0.5f, 0.25f, 0.05f));
            SetEmission(switchOn, new Color(1f, 0.5f, 0.12f) * 2f);

            var lampOff = LitMaterial("ES_LampOff");
            lampOff.SetColor("_BaseColor", new Color(0.06f, 0.08f, 0.10f));

            var lampOn = LitMaterial("ES_LampOn");
            lampOn.SetColor("_BaseColor", new Color(0.1f, 0.35f, 0.55f));
            SetEmission(lampOn, new Color(0.25f, 0.8f, 1.2f) * 2f);

            // Emissive light strips (bloom makes them glow). HDR multipliers
            // kept low so they read as bright fixtures, not clipped white.
            var strip = LitMaterial("ES_EmissiveStrip");
            strip.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.03f));
            SetEmission(strip, new Color(0.55f, 0.85f, 1.3f) * 2.2f);

            var stripCyan = LitMaterial("ES_EmissiveStripCyan");
            stripCyan.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.04f));
            SetEmission(stripCyan, new Color(0.1f, 0.7f, 1.2f) * 2.5f);

            // Red alert strip: containment-breach beacons around the Echo
            // chamber wing (pairs with the red emergency point lights).
            var stripRed = LitMaterial("ES_EmissiveStripRed");
            stripRed.SetColor("_BaseColor", new Color(0.03f, 0.02f, 0.02f));
            SetEmission(stripRed, new Color(1.2f, 0.1f, 0.06f) * 3f);

            // Echo hologram: transparent cyan.
            var echo = LitMaterial("ES_Echo");
            MakeTransparent(echo);
            echo.SetColor("_BaseColor", new Color(0.25f, 0.85f, 1f, 0.45f));
            SetEmission(echo, new Color(0.1f, 0.7f, 1.1f));

            AssetDatabase.SaveAssets();
            Debug.Log("[EchoShift] URP material library created.");
        }

        private static Material LitMaterial(string name)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            AssetDatabase.CreateAsset(material, $"{MaterialsDir}/{name}.mat");
            return material;
        }

        private static Texture2D LoadTex(string path) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        private static void ApplyPbr(Material m, Texture2D color, Texture2D normal, Texture2D metalSmooth)
        {
            m.SetFloat("_WorkflowMode", 1f); // metallic workflow
            m.SetTexture("_BaseMap", color);
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_MetallicGlossMap", metalSmooth);
            // URP multiplies the packed map by these sliders; leave them at
            // 1 so the metal/smoothness maps are authoritative (the 0.5
            // default halves the real smoothness and turns metal matte).
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        private static void SetTiling(Material m, Vector2 scale)
        {
            m.SetTextureScale("_BaseMap", scale);
            m.SetTextureScale("_BumpMap", scale);
            m.SetTextureScale("_MetallicGlossMap", scale);
        }

        private static void SetEmission(Material m, Color hdr)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", hdr);
            // Baked GI: emissive strips must feed the lightmapper so their
            // glow bounces onto nearby surfaces (the Realtime* flags only
            // feed Enlighten, which this project does not use).
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission;
        }

        /// <summary>URP Lit transparent surface (alpha blend, no ZWrite).</summary>
        private static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>
        /// URP pipeline asset with the renderer data (post-processing enabled,
        /// SSAO feature) and quality settings tuned for the enclosed station
        /// room: HDR for bloom, 4x MSAA, 40 m shadow distance, per-pixel
        /// shadows for the practical point lights.
        /// </summary>
        private static void CreatePipelineAsset()
        {
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            var postProcessData = LoadPackageAsset("PostProcessData", "41439944d30ece34e96484bdb6645b55");
            if (postProcessData == null)
                Debug.LogWarning("[EchoShift] PostProcessData not found in the URP package; post-processing may not work.");

            var rso = new SerializedObject(rendererData);
            var postProp = rso.FindProperty("postProcessData"); // URP 17: no m_ prefix
            if (postProp == null) postProp = rso.FindProperty("m_PostProcessData");
            if (postProp != null && postProcessData != null) postProp.objectReferenceValue = postProcessData;
            rso.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(rendererData, RendererDataPath);

            AttachSSAO(rendererData);

            var pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            var pso = new SerializedObject(pipeline);
            var list = pso.FindProperty("m_RendererDataList");
            if (list != null)
            {
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
            }
            var defaultIndex = pso.FindProperty("m_DefaultRendererIndex");
            if (defaultIndex != null) defaultIndex.intValue = 0;

            SetBool(pso, "m_SupportsHDR", true);
            SetInt(pso, "m_MSAA", 4);
            SetFloat(pso, "m_RenderScale", 1f);
            SetBool(pso, "m_RequireDepthTexture", true);
            SetBool(pso, "m_RequireOpaqueTexture", true);
            SetInt(pso, "m_ShadowDistance", 50);
            SetInt(pso, "m_MainLightShadowmapResolution", 2048);
            SetInt(pso, "m_AdditionalLightsShadowmapResolution", 2048);
            SetBool(pso, "m_SoftShadowsSupported", true);
            SetInt(pso, "m_SoftShadowQuality", 3);
            SetBool(pso, "m_UseSRPBatcher", true);
            SetBool(pso, "m_SRPBatcher", true);
            SetInt(pso, "m_AdditionalLightsPerObjectLimit", 16);
            SetInt(pso, "m_MaxAdditionalLightsCount", 16);
            SetBool(pso, "m_AdditionalLightShadowsSupported", true);
            pso.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            AssetDatabase.SaveAssets();
            Debug.Log($"[EchoShift] URP pipeline asset assigned as default: {PipelineAssetPath}");
        }

        /// <summary>Loads a ScriptableObject shipped inside the URP package.</summary>
        private static Object LoadPackageAsset(string className, string guid = null)
        {
            if (!string.IsNullOrEmpty(guid))
            {
                string guidPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(guidPath))
                {
                    var byGuid = AssetDatabase.LoadAssetAtPath<Object>(guidPath);
                    if (byGuid != null)
                        return byGuid;
                }
            }

            var direct = AssetDatabase.LoadAssetAtPath<Object>(
                $"Packages/com.unity.render-pipelines.universal/Runtime/Data/{className}.asset");
            if (direct != null)
                return direct;

            foreach (var found in AssetDatabase.FindAssets("t:" + className,
                new[] { "Packages/com.unity.render-pipelines.universal" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(found));
                if (asset != null)
                    return asset;
            }
            return null;
        }

        /// <summary>
        /// Attaches the SSAO renderer feature to the renderer data. The
        /// feature list is a serialized property; the parallel GUID map is a
        /// private field, kept in sync via reflection so the feature survives
        /// asset reloads.
        /// </summary>
        private static void AttachSSAO(UniversalRendererData rendererData)
        {
            try
            {
                var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "SSAO Feature";
                var fso = new SerializedObject(ssao);
                var active = fso.FindProperty("m_Active");
                if (active != null)
                    active.boolValue = true;
                // Stronger, wider occlusion than the defaults so props and
                // furniture read as grounded (real URP 17 field names — the
                // settings struct has no m_ prefix on its members).
                SetSsaoSetting(fso, "Intensity", 5f);
                SetSsaoSetting(fso, "Radius", 0.35f);
                SetSsaoSetting(fso, "DirectLightingStrength", 0.5f);
                fso.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(ssao, SSAOFeaturePath);

                var rso = new SerializedObject(rendererData);
                var features = rso.FindProperty("m_RendererFeatures");
                if (features != null)
                {
                    features.arraySize = 1;
                    features.GetArrayElementAtIndex(0).objectReferenceValue = ssao;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                }

                var mapField = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (mapField?.GetValue(rendererData) is List<long> map)
                {
                    // URP 17: local-id map; 0 falls back to the object reference.
                    map.Clear();
                    map.Add(0L);
                }
                else
                {
                    Debug.LogWarning("[EchoShift] m_RendererFeatureMap not found; SSAO may not persist.");
                }
                EditorUtility.SetDirty(rendererData);
                Debug.Log("[EchoShift] SSAO renderer feature attached.");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[EchoShift] SSAO feature skipped: {ex.Message}");
            }
        }

        /// <summary>
        /// Sets one SSAO parameter. URP 17 nests them under m_Settings;
        /// older builds used a single-element list — both layouts are tried.
        /// </summary>
        private static void SetSsaoSetting(SerializedObject so, string field, float value)
        {
            var p = so.FindProperty($"m_Settings.{field}");
            if (p == null) p = so.FindProperty($"m_Settings.Array.data[0].{field}");
            if (p != null)
            {
                p.floatValue = value;
                return;
            }
            Debug.LogWarning($"[EchoShift] SSAO setting '{field}' not found; package default kept.");
        }

        /// <summary>Cinematic post stack: bloom, ACES, contrast, vignette.</summary>
        private static void CreateVolumeProfile()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Post Process Profile";


            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.3f);
            bloom.scatter.Override(0.5f);
            bloom.highQualityFiltering.Override(true);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(1.5f);
            color.contrast.Override(3f);
            color.saturation.Override(-2f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.3f);

            // Film grain sells the "cinematic" look (values from the
            // reference project's CinematicProfile; 2 = medium grain).
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override((FilmGrainLookup)2);
            grain.intensity.Override(0.08f);
            grain.response.Override(0.8f);

            // profile.Add<T>() creates the components as loose in-memory
            // ScriptableObjects — without AddObjectToAsset they never
            // serialize into the profile (the asset saved with an empty
            // components list, so NO post-processing ever applied to
            // captures or play mode despite the overrides below).
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            foreach (var component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(VolumeProfilePath);
            Debug.Log($"[EchoShift] Post-processing profile created: {VolumeProfilePath} ({profile.components.Count} effects).");
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }
    }
}