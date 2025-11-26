// Assets/Tools/Editor/ProjectWiringReport.cs
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if TMP_PRESENT
using TMPro;
#endif

public static class ProjectWiringReport
{
    [MenuItem("Tools/Generate Wiring Report")]
    public static void Generate()
    {
        var startScene = SceneManager.GetActiveScene().path;
        var outDir = "Assets/_Reports";
        Directory.CreateDirectory(outDir);
        var txtPath = Path.Combine(outDir, $"wiring_report_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

        var sb = new StringBuilder(256 * 1024);
        sb.AppendLine("=== Neon Mini-Arcade — Wiring Report (Ultra) ===");
        sb.AppendLine($"Generated: {DateTime.Now}");
        sb.AppendLine(UnityHeader());
        sb.AppendLine(ProjectSettingsSnapshot());
        sb.AppendLine();

        // 1) Build scenes overview
        var buildScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToList();

        sb.AppendLine("[Build Settings — Scenes]");
        for (int i = 0; i < buildScenes.Count; i++)
            sb.AppendLine($"  {i:00} • {buildScenes[i]}");
        sb.AppendLine();

        // 2) Scan each scene (single-load, no saves)
        foreach (var path in buildScenes)
        {
            sb.AppendLine($"--- Scene: {path} ---");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            AppendSceneSummary(sb, scene);
            AppendDirectorPresence(sb, scene);
            AppendEventSystems(sb, scene);
            AppendCameras(sb, scene);
            AppendCanvasBlock(sb, scene);
            AppendButtons(sb, scene);
            AppendScripts(sb, scene);
            AppendMissingScripts(sb, scene);
            AppendPhysicsSummary(sb, scene);
            AppendAudioSummary(sb, scene);
            AppendLayerUsage(sb, scene);
            AppendLegacyOverlayCheck(sb, scene);

            sb.AppendLine();
        }

        // 3) Prefab audits (buttons, missing scripts, legacy overlay names)
        AppendPrefabAudit(sb);

        // 4) Save
        File.WriteAllText(txtPath, sb.ToString());
        AssetDatabase.Refresh();
        Debug.Log($"[Wiring Report] Wrote: {txtPath}");

        // Restore previous scene
        if (!string.IsNullOrEmpty(startScene) && File.Exists(startScene))
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
    }

    // ──────────────────────────────────────────────────────────────────────────────
    // Headers / Project snapshot
    // ──────────────────────────────────────────────────────────────────────────────

    static string UnityHeader()
    {
        return $"[Unity]\n  Version: {Application.unityVersion}\n  Platform: {EditorUserBuildSettings.activeBuildTarget}\n  Color Space: {PlayerSettings.colorSpace}\n  Scripting Backend: {PlayerSettings.GetScriptingBackend(EditorUserBuildSettings.selectedBuildTargetGroup)}\n  API Compatibility: {PlayerSettings.GetApiCompatibilityLevel(EditorUserBuildSettings.selectedBuildTargetGroup)}\n  Default Orientation: {PlayerSettings.defaultInterfaceOrientation}\n";
    }

    static string ProjectSettingsSnapshot()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[Project Settings Snapshot]");
        sb.AppendLine($"  Company: {PlayerSettings.companyName}");
        sb.AppendLine($"  Product: {PlayerSettings.productName}");
        sb.AppendLine($"  Bundle ID: {PlayerSettings.applicationIdentifier}");
        sb.AppendLine($"  Run In Background: {PlayerSettings.runInBackground}");
        sb.AppendLine($"  VSync: {QualitySettings.vSyncCount}");
        sb.AppendLine($"  Target FPS: {Application.targetFrameRate}");
        sb.AppendLine($"  Time.fixedDeltaTime: {Time.fixedDeltaTime}");
        sb.AppendLine($"  Time.maximumDeltaTime: {Time.maximumDeltaTime}");
        sb.AppendLine($"  Physics.defaultContactOffset: {Physics.defaultContactOffset}");
        sb.AppendLine($"  Physics.queriesHitTriggers: {Physics.queriesHitTriggers}");
        sb.AppendLine($"  Physics2D.queriesHitTriggers: {Physics2D.queriesHitTriggers}");
        return sb.ToString();
    }

    // ──────────────────────────────────────────────────────────────────────────────
    // Scene details
    // ──────────────────────────────────────────────────────────────────────────────

    static void AppendSceneSummary(StringBuilder sb, Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        int goCount = 0, compCount = 0;
        foreach (var r in roots)
        {
            CountDeep(r, ref goCount, ref compCount);
        }

        sb.AppendLine("[Scene Summary]");
        sb.AppendLine($"  Root Objects: {roots.Length}");
        sb.AppendLine($"  Total GameObjects: {goCount}");
        sb.AppendLine($"  Total Components: {compCount}");
    }

    static void CountDeep(GameObject go, ref int goCount, ref int compCount)
    {
        goCount++;
        compCount += go.GetComponents<Component>().Length;
        foreach (Transform child in go.transform)
            CountDeep(child.gameObject, ref goCount, ref compCount);
    }

    static void AppendDirectorPresence(StringBuilder sb, Scene scene)
    {
        string[] directorNames =
        {
            "GameRotationDirector",
            "SessionDirector",
            "TransitionDirector",
            "MinigameMenuRuntime",
            "CountdownOverlay",
        };

        sb.AppendLine("[Directors/Singletons]");
        foreach (var name in directorNames)
        {
            var found = FindInSceneByTypeName(scene, name);
            sb.AppendLine($"  {name,-22} : {(found.Count > 0 ? string.Join(", ", found) : "—")}");
        }
    }

    static List<string> FindInSceneByTypeName(Scene scene, string typeName)
    {
        var list = new List<string>();
        var all = Resources.FindObjectsOfTypeAll<Component>()
            .Where(c => c != null && c.gameObject.scene == scene);
        foreach (var c in all)
        {
            var t = c.GetType();
            if (t.Name == typeName)
                list.Add(HierarchyPath(c.gameObject));
        }
        return list;
    }

    static void AppendEventSystems(StringBuilder sb, Scene scene)
    {
        var ev = Resources.FindObjectsOfTypeAll<EventSystem>()
            .Where(e => e.gameObject.scene == scene)
            .ToList();
        sb.AppendLine($"[EventSystem] count={ev.Count}");
        foreach (var e in ev)
            sb.AppendLine($"  {HierarchyPath(e.gameObject)}  modules: {string.Join(", ", e.GetComponents<BaseInputModule>().Select(m => m.GetType().Name))}");
    }

    static void AppendCameras(StringBuilder sb, Scene scene)
    {
        var cams = Resources.FindObjectsOfTypeAll<Camera>()
            .Where(c => c.gameObject.scene == scene)
            .ToList();
        sb.AppendLine($"[Cameras] count={cams.Count}");
        foreach (var c in cams.OrderBy(c => c.depth))
        {
            sb.AppendLine($"  {HierarchyPath(c.gameObject)}  depth={c.depth} clear={c.clearFlags} cullingMask=0x{c.cullingMask:X8} proj={(c.orthographic ? "Ortho" : "Persp")}");
        }
    }

    static void AppendCanvasBlock(StringBuilder sb, Scene scene)
    {
        var canvases = Resources.FindObjectsOfTypeAll<Canvas>()
            .Where(c => c.gameObject.scene == scene)
            .ToList();
        sb.AppendLine($"[UI Canvases] count={canvases.Count}");
        foreach (var c in canvases.OrderBy(c => c.sortingOrder))
        {
            var scaler = c.GetComponent<CanvasScaler>();
            sb.AppendLine($"  {HierarchyPath(c.gameObject)}  mode={c.renderMode} order={c.sortingOrder} overrideSort={c.overrideSorting}");
            if (scaler != null)
            {
                sb.AppendLine($"    CanvasScaler: {scaler.uiScaleMode} ref={scaler.referenceResolution} match={scaler.matchWidthOrHeight:F2}");
            }
        }
    }

    static void AppendButtons(StringBuilder sb, Scene scene)
    {
        var buttons = Resources.FindObjectsOfTypeAll<Button>()
            .Where(b => b.gameObject.scene == scene)
            .ToList();

        sb.AppendLine($"[Buttons: {buttons.Count}]");
        foreach (var b in buttons)
        {
            var path = HierarchyPath(b.gameObject);
            var evt = b.onClick;
            int n = evt.GetPersistentEventCount();
            sb.AppendLine($"  Button: {path}  (listeners: {n})");

            for (int i = 0; i < n; i++)
            {
                UnityEngine.Object target = evt.GetPersistentTarget(i);
                string method = evt.GetPersistentMethodName(i);
                string mode = evt.GetPersistentListenerState(i).ToString();

                string targetPath = TargetPath(target, scene);
                string scriptPath = ScriptAssetPathFromTarget(target);
                sb.AppendLine($"    → [{i}] {method}  [{mode}]");
                sb.AppendLine($"       Target: {targetPath}");
                if (!string.IsNullOrEmpty(scriptPath))
                    sb.AppendLine($"       Script: {scriptPath}");
            }
            if (n == 0)
                sb.AppendLine("    (no persistent listeners)");
        }
    }

    static void AppendScripts(StringBuilder sb, Scene scene)
    {
        var monos = Resources.FindObjectsOfTypeAll<MonoBehaviour>()
            .Where(m => m != null && m.gameObject.scene == scene)
            .ToList();

        sb.AppendLine($"[Scripts In Scene: {monos.Count}]");
        foreach (var m in monos.OrderBy(m => m.GetType().FullName))
        {
            string goPath = HierarchyPath(m.gameObject);
            var ms = MonoScript.FromMonoBehaviour(m);
            string scriptPath = ms ? AssetDatabase.GetAssetPath(ms) : "(unknown)";
            sb.AppendLine($"  {goPath}  →  {m.GetType().FullName}  [{scriptPath}]");
        }
    }

    static void AppendMissingScripts(StringBuilder sb, Scene scene)
    {
        int missingCount = 0;
        foreach (var go in scene.GetRootGameObjects())
            missingCount += CountMissingScriptsDeep(go, sb);

        sb.AppendLine($"[Missing Scripts] total={missingCount}");
        if (missingCount == 0)
            sb.AppendLine("  (none)");
    }

    static int CountMissingScriptsDeep(GameObject go, StringBuilder sb)
    {
        int count = 0;
        var comps = go.GetComponents<Component>();
        foreach (var c in comps)
        {
            if (c == null)
            {
                count++;
                sb.AppendLine($"  MISSING on {HierarchyPath(go)}");
            }
        }
        foreach (Transform t in go.transform)
            count += CountMissingScriptsDeep(t.gameObject, sb);
        return count;
    }

    static void AppendPhysicsSummary(StringBuilder sb, Scene scene)
    {
        var bodies = Resources.FindObjectsOfTypeAll<Rigidbody>()
            .Where(x => x.gameObject.scene == scene).ToList();
        var bodies2D = Resources.FindObjectsOfTypeAll<Rigidbody2D>()
            .Where(x => x.gameObject.scene == scene).ToList();

        sb.AppendLine("[Physics]");
        sb.AppendLine($"  Rigidbody3D: {bodies.Count}   Rigidbody2D: {bodies2D.Count}");

        var coll3 = Resources.FindObjectsOfTypeAll<Collider>()
            .Where(x => x.gameObject.scene == scene).ToList();
        var coll2 = Resources.FindObjectsOfTypeAll<Collider2D>()
            .Where(x => x.gameObject.scene == scene).ToList();
        sb.AppendLine($"  Colliders3D: {coll3.Count}    Colliders2D: {coll2.Count}");
    }

    static void AppendAudioSummary(StringBuilder sb, Scene scene)
    {
        var listeners = Resources.FindObjectsOfTypeAll<AudioListener>()
            .Where(a => a.gameObject.scene == scene).ToList();
        var sources = Resources.FindObjectsOfTypeAll<AudioSource>()
            .Where(a => a.gameObject.scene == scene).ToList();

        sb.AppendLine("[Audio]");
        sb.AppendLine($"  AudioListeners: {listeners.Count} {(listeners.Count > 1 ? "(! multiple listeners may cause warnings)" : "")}");
        foreach (var l in listeners)
            sb.AppendLine($"    {HierarchyPath(l.gameObject)}");
        sb.AppendLine($"  AudioSources: {sources.Count}");
    }

    static void AppendLayerUsage(StringBuilder sb, Scene scene)
    {
        var map = new Dictionary<int, int>();
        foreach (var go in scene.GetRootGameObjects())
            CountLayersDeep(go, map);

        sb.AppendLine("[Layer Usage]");
        foreach (var kv in map.OrderBy(kv => kv.Key))
            sb.AppendLine($"  {LayerMask.LayerToName(kv.Key)}({kv.Key}) : {kv.Value}");
    }

    static void CountLayersDeep(GameObject go, Dictionary<int, int> map)
    {
        map.TryGetValue(go.layer, out int v);
        map[go.layer] = v + 1;
        foreach (Transform t in go.transform)
            CountLayersDeep(t.gameObject, map);
    }

    static void AppendLegacyOverlayCheck(StringBuilder sb, Scene scene)
    {
        var legacy = Resources.FindObjectsOfTypeAll<Component>()
            .Where(c => c != null && c.gameObject.scene == scene)
            .Where(c => c.GetType().Name.Contains("TransitionOverlay") || c.gameObject.name.Contains("TransitionOverlay"))
            .Select(c => HierarchyPath(c.gameObject))
            .Distinct()
            .ToList();

        sb.AppendLine("[Legacy Prefab Remnants]");
        if (legacy.Count == 0) sb.AppendLine("  (none)");
        else foreach (var p in legacy) sb.AppendLine($"  {p}");
    }

    // ──────────────────────────────────────────────────────────────────────────────
    // Prefab audit
    // ──────────────────────────────────────────────────────────────────────────────

    static void AppendPrefabAudit(StringBuilder sb)
    {
        var prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        sb.AppendLine("--- Prefabs Audit ---");

        foreach (var guid in prefabGuids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                continue;

            var buttons = prefab.GetComponentsInChildren<Button>(true);
            var missing = CountMissingScriptsInPrefab(prefab);
            bool hasLegacy = HasLegacyOverlayInPrefab(prefab);

            if (buttons.Length == 0 && missing == 0 && !hasLegacy)
                continue; // keep output focused

            sb.AppendLine($"Prefab: {path}");

            // Buttons
            if (buttons.Length > 0)
            {
                sb.AppendLine($"  [Buttons: {buttons.Length}]");
                foreach (var b in buttons)
                    AppendButtonPrefab(sb, b, prefab);
            }

            // Missing scripts
            if (missing > 0)
                sb.AppendLine($"  [Missing Scripts] total={missing}");

            // Legacy overlay
            if (hasLegacy)
                sb.AppendLine("  [Legacy] contains TransitionOverlay reference/name");
            sb.AppendLine();
        }
    }

    static int CountMissingScriptsInPrefab(GameObject root)
    {
        int count = 0;
        foreach (var c in root.GetComponentsInChildren<Component>(true))
            if (c == null) count++;
        return count;
    }

    static bool HasLegacyOverlayInPrefab(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("TransitionOverlay"))
                return true;
            var comps = t.GetComponents<Component>();
            foreach (var c in comps)
                if (c != null && c.GetType().Name.Contains("TransitionOverlay"))
                    return true;
        }
        return false;
    }

    static void AppendButtonPrefab(StringBuilder sb, Button b, GameObject rootPrefab)
    {
        string path = PrefabRelativePath(b.gameObject, rootPrefab);
        var evt = b.onClick;
        int n = evt.GetPersistentEventCount();
        sb.AppendLine($"  Button: {path}  (listeners: {n})");

        for (int i = 0; i < n; i++)
        {
            UnityEngine.Object target = evt.GetPersistentTarget(i);
            string method = evt.GetPersistentMethodName(i);
            string mode = evt.GetPersistentListenerState(i).ToString();

            string tName = target ? target.name : "null";
            string scriptPath = ScriptAssetPathFromTarget(target);
            sb.AppendLine($"    → [{i}] {method}  [{mode}]");
            sb.AppendLine($"       Target: {tName}");
            if (!string.IsNullOrEmpty(scriptPath))
                sb.AppendLine($"       Script: {scriptPath}");
        }
        if (n == 0)
            sb.AppendLine("    (no persistent listeners)");
    }

    // ──────────────────────────────────────────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────────────────────────────────────────

    static string HierarchyPath(GameObject go)
    {
        if (go == null)
            return "null";
        var names = new List<string>();
        var t = go.transform;
        while (t != null)
        {
            names.Add(t.name);
            t = t.parent;
        }
        names.Reverse();
        return string.Join("/", names);
    }

    static string PrefabRelativePath(GameObject go, GameObject root)
    {
        if (go == null || root == null)
            return "null";
        var names = new List<string>();
        var t = go.transform;
        while (t != null && t.gameObject != root)
        {
            names.Add(t.name);
            t = t.parent;
        }
        names.Reverse();
        return $"{root.name}/{string.Join("/", names)}";
    }

    static string TargetPath(UnityEngine.Object target, Scene scene)
    {
        if (target == null)
            return "null";
        if (target is Component c && c.gameObject.scene == scene)
            return HierarchyPath(c.gameObject);
        if (target is GameObject g && g.scene == scene)
            return HierarchyPath(g);
        // asset/prefab or object from another scene
        return $"{target.name} (asset)";
    }

    static string ScriptAssetPathFromTarget(UnityEngine.Object target)
    {
        if (target is MonoBehaviour mb)
        {
            var ms = MonoScript.FromMonoBehaviour(mb);
            return ms ? AssetDatabase.GetAssetPath(ms) : "";
        }
        if (target is ScriptableObject so)
        {
            var ms = MonoScript.FromScriptableObject(so);
            return ms ? AssetDatabase.GetAssetPath(ms) : "";
        }
        return "";
    }
}
#endif
