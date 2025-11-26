// Assets/Tools/Editor/CleanLegacyOverlays.cs
#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CleanLegacyOverlays
{
    [MenuItem("Tools/Clean Legacy Overlays")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Clean Legacy Overlays ===");

        var buildScenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        int deleted = 0, scenesTouched = 0;

        // remember current scene
        var startScene = SceneManager.GetActiveScene().path;

        foreach (var path in buildScenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int before = deleted;

            // 1) Any GameObject or component with legacy "TransitionOverlay"
            var allComps = Resources.FindObjectsOfTypeAll<Component>()
                .Where(c => c != null && c.gameObject.scene == scene);

            var legacyObjs = allComps
                .Where(c =>
                    c.gameObject.name.Contains("TransitionOverlay") ||
                    c.GetType().Name.Contains("TransitionOverlay"))
                .Select(c => c.gameObject)
                .Distinct()
                .ToList();

            foreach (var go in legacyObjs)
            {
                sb.AppendLine($"[{scene.name}] REMOVE Legacy TransitionOverlay → {HierarchyPath(go)}");
                Object.DestroyImmediate(go);
                deleted++;
            }

            // 2) Any scene-local CountdownOverlay (we use a global DDOL overlay now)
            var countdowns = Resources.FindObjectsOfTypeAll<Component>()
                .Where(c => c != null && c.gameObject.scene == scene)
                .Where(c => c.GetType().Name == "CountdownOverlay")
                .Select(c => c.gameObject)
                .Distinct()
                .ToList();

            foreach (var go in countdowns)
            {
                sb.AppendLine($"[{scene.name}] REMOVE Scene-local CountdownOverlay → {HierarchyPath(go)}");
                Object.DestroyImmediate(go);
                deleted++;
            }

            // 3) Strip stray DDOL components attached to UI overlays (defensive)
            var ddols = Resources.FindObjectsOfTypeAll<Component>()
                .Where(c => c != null && c.gameObject.scene == scene)
                .Where(c => c.GetType().Name == "DDOL")
                .Select(c => c.gameObject)
                .Distinct()
                .ToList();

            foreach (var go in ddols)
            {
                // Only remove if it also had overlay-ish names
                if (go.name.Contains("Overlay") || go.name.Contains("GlobalUI"))
                {
                    var comp = go.GetComponent(go.GetType().Assembly.GetType("DDOL")) ?? go.GetComponent("DDOL");
                    if (comp != null)
                    {
                        sb.AppendLine($"[{scene.name}] REMOVE DDOL tag from overlay-ish object → {HierarchyPath(go)}");
                        Object.DestroyImmediate(comp as Component, true);
                        deleted++;
                    }
                }
            }

            if (deleted > before)
            {
                scenesTouched++;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        // restore previous scene
        if (!string.IsNullOrEmpty(startScene) && System.IO.File.Exists(startScene))
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        sb.AppendLine($"Done. Scenes touched: {scenesTouched}, Objects/components removed: {deleted}");
        Debug.Log(sb.ToString());
    }

    private static string HierarchyPath(GameObject go)
    {
        if (go == null) return "null";
        var names = new System.Collections.Generic.List<string>();
        var t = go.transform;
        while (t != null)
        {
            names.Add(t.name);
            t = t.parent;
        }
        names.Reverse();
        return string.Join("/", names);
    }
}
#endif
