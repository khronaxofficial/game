using EchoShift.Player;
using EchoShift.TimeSystem;
using UnityEditor;
using UnityEngine;

namespace EchoShift.EditorTools
{
    /// <summary>
    /// One-shot project setup: creates the default PlayerConfig asset and builds
    /// the Milestone 1 test scene. Run from the menu or batch mode with
    /// -executeMethod EchoShift.EditorTools.ProjectSetup.GenerateAll.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ConfigPath = "Assets/_Project/Config/PlayerConfig.asset";
        public const string InputAssetPath = "Assets/_Project/Input/EchoShiftInput.inputactions";
        public const string EchoConfigPath = "Assets/_Project/Config/EchoConfig.asset";

        [MenuItem("Echo Shift/Generate Project Assets")]
        public static void GenerateAll()
        {
            EnsureFolders();
            CreatePlayerConfig();
            CreateEchoConfig();
            RenderingSetup.Generate();
            TestSceneBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[EchoShift] Project setup complete.");
        }

        [MenuItem("Echo Shift/Open Test Scene")]
        public static void OpenTestScene()
        {
            const string scenePath = "Assets/_Project/Scenes/TestScene.unity";
            if (System.IO.File.Exists(scenePath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                Debug.Log($"[EchoShift] Opened {scenePath}");
            }
            else
            {
                Debug.LogError($"[EchoShift] Scene not found at {scenePath}. " +
                                "Run 'Echo Shift > Generate Project Assets' first.");
            }
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Project",
                "Assets/_Project/Art",
                "Assets/_Project/Art/Materials",
                "Assets/_Project/Config",
                "Assets/_Project/Scenes"
            };
            foreach (string folder in folders)
            {
                string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
                string leaf = System.IO.Path.GetFileName(folder);
                if (parent == null || !AssetDatabase.IsValidFolder(parent))
                    continue;
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        private static void CreatePlayerConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ConfigPath);
            if (existing != null)
            {
                Debug.Log("[EchoShift] PlayerConfig already exists, skipping.");
                return;
            }

            var config = ScriptableObject.CreateInstance<PlayerConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            Debug.Log($"[EchoShift] Created {ConfigPath}");
        }

        private static void CreateEchoConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<EchoConfig>(EchoConfigPath);
            if (existing != null)
            {
                Debug.Log("[EchoShift] EchoConfig already exists, skipping.");
                return;
            }

            var config = ScriptableObject.CreateInstance<EchoConfig>();
            AssetDatabase.CreateAsset(config, EchoConfigPath);
            Debug.Log($"[EchoShift] Created {EchoConfigPath}");
        }
    }
}