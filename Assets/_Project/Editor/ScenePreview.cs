using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoShift.EditorTools
{
    /// <summary>
    /// Renders preview screenshots of the test scene from fixed vantage
    /// points, so the visuals can be checked without opening the editor.
    /// Run in batch mode with
    /// -executeMethod EchoShift.EditorTools.ScenePreview.Capture.
    /// </summary>
    public static class ScenePreview
    {
        private const string ScenePath = "Assets/_Project/Scenes/TestScene.unity";
        private const string OutDir = "Logs";

        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var shots = new (string name, Vector3 pos, Vector3 look)[]
            {
                ("preview_main", new Vector3(0f, 2.2f, -8f), new Vector3(0f, 1.4f, 11.5f)),
                ("preview_chamber_door", new Vector3(-3.5f, 2.0f, -2.5f), new Vector3(-8.5f, 1.2f, 2.1f)),
                ("preview_chamber_inside", new Vector3(-8.4f, 1.7f, 8.5f), new Vector3(-8.4f, 1.4f, 2.4f)),
                ("preview_props", new Vector3(2.5f, 2.2f, -1.5f), new Vector3(9f, 1.0f, 7f)),
            };

            foreach (var shot in shots)
                CaptureOne(shot.name, shot.pos, shot.look);

            Debug.Log($"[EchoShift] Preview screenshots written to {OutDir}/");
        }

        private static void CaptureOne(string name, Vector3 pos, Vector3 look)
        {
            var go = new GameObject("PreviewCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            // URP: post-processing only renders when the additional camera
            // data says so.
            var camData = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            go.transform.position = pos;
            go.transform.LookAt(look);

            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            System.IO.File.WriteAllBytes($"{OutDir}/{name}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(go);
            Debug.Log($"[EchoShift] Wrote {OutDir}/{name}.png");
        }
    }
}