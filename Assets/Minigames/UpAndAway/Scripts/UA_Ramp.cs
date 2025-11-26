using System.Collections.Generic;
using UnityEngine;
using System.Reflection;

[DisallowMultipleComponent]
public class UA_Ramp : MonoBehaviour
{
    [Header("Base Speeds (Cycle 1)")]
    public float baseVerticalSpeed   = 180f;  // ObstacleMover.speed
    public float baseHorizontalDown  = 442f;  // ObstacleHMover.downSpeed
    public float baseHorizontalSwing = 0.14f; // ObstacleHMover.swaySpeed
    public float baseSpinDown        = 180f;  // ObstacleSpinMover.downSpeed
    public float baseSpinRotation    = 180f;  // ObstacleSpinMover.spinSpeed

    [Header("Safety Caps for H")]
    public float minHDownSpeed = 220f;
    public float maxHSwaySpeed = 0.90f;

    [Header("Optional: drive spawn rate")]
    public float baseSpawnHz = 1.0f;
    public bool  driveSpawnRate = false;

    RectTransform _obstacles;
    int _cycle; // 1-based
    static readonly Dictionary<string,int> _firstSeenCycle = new Dictionary<string,int>();
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    void OnEnable()
    {
        _cycle = Mathf.Max(1, RunMeta.IncrementVisit("UpAndAway"));
        // find Obstacles container once
        var ctrl = FindObjectOfType<UpAndAwayController>();
        if (ctrl) _obstacles = ctrl.Obstacles;
        Debug.Log($"[UA_Ramp] Cycle {_cycle}");
    }

    void Update()
    {
        if (!_obstacles) { var ctrl = FindObjectOfType<UpAndAwayController>(); if (ctrl) _obstacles = ctrl.Obstacles; if (!_obstacles) return; }

        // (optional) spawn pacing
        if (driveSpawnRate)
        {
            var ctrl = FindObjectOfType<UpAndAwayController>();
            if (ctrl)
            {
                // prefer frequency if exposed, else interval
                if (!TrySetFloat(ctrl, new[] { "spawnHz", "spawnsPerSecond" }, baseSpawnHz))
                    TrySetFloat(ctrl, new[] { "spawnInterval", "spawnSeconds", "secondsPerSpawn" }, 1f / Mathf.Max(0.01f, baseSpawnHz));
            }
        }

        // Walk all live obstacles and apply per-type tuning
        for (int i = 0; i < _obstacles.childCount; i++)
        {
            var rt = _obstacles.GetChild(i) as RectTransform;
            if (!rt) continue;

            // --- Vertical bars (V) ---
            var vComp = rt.GetComponent<ObstacleMover>();
            if (vComp)
            {
                const string key = "V";
                EnsureFirstSeen(key, 1); // V is introduced at Cycle 1
                float mult = MultForCycle(_cycle, _firstSeenCycle[key]); // 1.00 @C1, 1.10 @C2, +0.04 thereafter
                TrySetFloat(vComp, new[] { "speed" }, baseVerticalSpeed * mult);
                continue;
            }

            // --- Horizontal sweeper (H) ---
            var hComp = rt.GetComponent<ObstacleHMover>();
            if (hComp)
            {
                const string key = "H";
                EnsureFirstSeen(key, 2); // H is introduced at Cycle 2
                float mult = MultForCycle(_cycle, _firstSeenCycle[key]);

                float targetDown  = Mathf.Max(minHDownSpeed,  baseHorizontalDown  * mult);
                float targetSway  = Mathf.Min(maxHSwaySpeed,  baseHorizontalSwing * mult);

                // use properties if exposed, else fields
                if (!TrySetFloat(hComp, new[] { "downSpeed" }, targetDown))
                    TrySetFloat(hComp, new[] { "downSpeedBase" }, targetDown);
                if (!TrySetFloat(hComp, new[] { "swaySpeed" }, targetSway))
                    TrySetFloat(hComp, new[] { "swaySpeedBase" }, targetSway);

                // near full-width sweep
                var bounds = _obstacles.parent as RectTransform ?? _obstacles;
                float nearFull = bounds.rect.width * 0.96f;
                TrySetFloat(hComp, new[] { "swayWidth" }, nearFull);
                continue;
            }

            // --- Spinner (S) ---
            var sComp = rt.GetComponent<ObstacleSpinMover>();
            if (sComp)
            {
                const string key = "S";
                EnsureFirstSeen(key, 3); // S is introduced at Cycle 3
                float mult = MultForCycle(_cycle, _firstSeenCycle[key]);

                TrySetFloat(sComp, new[] { "downSpeed" }, baseSpinDown * mult);
                TrySetFloat(sComp, new[] { "spinSpeed" }, baseSpinRotation * mult);
                continue;
            }
        }
    }

    // ---------- helpers ----------
    static void EnsureFirstSeen(string key, int introCycle)
    {
        if (!_firstSeenCycle.ContainsKey(key))
            _firstSeenCycle[key] = introCycle;
    }

    // 1.00 at intro cycle, 1.10 next cycle, then +0.04 per extra after that (linear, non-compound)
    static float MultForCycle(int currentCycle, int firstSeenCycle)
    {
        if (currentCycle <= firstSeenCycle) return 1.0f;
        int extra = currentCycle - (firstSeenCycle + 1);
        return 1.10f + Mathf.Max(0, extra) * 0.04f;
    }

    static bool TrySetFloat(object target, string[] names, float value)
    {
        if (target == null) return false;
        var t = target.GetType();
        foreach (var n in names)
        {
            var f = t.GetField(n, F);
            if (f != null && f.FieldType == typeof(float)) { f.SetValue(target, value); return true; }
            var p = t.GetProperty(n, F);
            if (p != null && p.CanWrite && p.PropertyType == typeof(float)) { p.SetValue(target, value); return true; }
        }
        return false;
    }
}
