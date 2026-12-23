using UnityEditor;
using UnityEngine;

namespace EchoShift.EditorTools
{
    /// <summary>
    /// Throwaway diagnostic: logs the real renderer-bounds size, center and
    /// import scale of Kenney kit pieces so scene-layout decisions are made
    /// from measured geometry, not guesses. Run in batch mode with
    /// -executeMethod EchoShift.EditorTools.KitProbe.Probe.
    /// </summary>
    public static class KitProbe
    {
        private const string Dir = "Assets/_Project/Art/Models/SpaceStationKit/Models/FBX format";

        public static void Probe()
        {
            string[] pieces =
            {
                "door-single", "door-double", "door-single-closed", "door-single-half",
                "door-double-closed", "door-double-half",
                "wall-door", "wall-door-center", "wall-door-edge", "wall-door-wide",
                "wall-switch", "wall-window", "wall-window-frame", "wall-detail",
                "wall-corner", "wall-pillar",
                "floor-detail", "floor-panel", "floor-panel-straight",
                "computer", "computer-system", "computer-screen", "computer-wide",
                "table", "table-display", "table-display-planet", "chair",
                "bed-single", "bed-double", "container", "container-tall",
                "pipe", "pipe-bend", "display-wall", "display-wall-wide",
                "structure", "structure-panel"
            };
            foreach (string piece in pieces)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{piece}.fbx");
                if (prefab == null)
                {
                    Debug.Log($"[Probe] {piece}: MISSING");
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var renderers = go.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                {
                    Debug.Log($"[Probe] {piece}: NO RENDERERS");
                    Object.DestroyImmediate(go);
                    continue;
                }
                var b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    b.Encapsulate(renderers[i].bounds);
                Debug.Log($"[Probe] {piece}: size ({b.size.x:F3}, {b.size.y:F3}, {b.size.z:F3}) " +
                          $"center ({b.center.x:F3}, {b.center.y:F3}, {b.center.z:F3}) " +
                          $"renderers={renderers.Length} rootScale={go.transform.localScale} " +
                          $"rootRot={go.transform.localEulerAngles}");
                Object.DestroyImmediate(go);
            }
            Debug.Log("[Probe] done.");
        }
    }
}