using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mirror wall obstacle:
/// - Watches for the player entering a trigger radius around the wall.
/// - Records the player path over time.
/// - Spawns / moves a mirror "ghost" that replays that path with a fixed delay.
/// - Collision with the wall itself is still lethal via SwingObstacle.ShouldKillOnContact().
///
/// Visual notes:
/// - Assign mirrorRoot to a child transform that has the mirror visuals
///   (semi-transparent cyan, pulse, trail) and, if desired, its own collider.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class MirrorWallObstacle : SwingObstacle
{
    [Header("Mirror Setup")]
    [Tooltip("Player transform used for path recording.")]
    [SerializeField] Transform playerTransform;

    [Tooltip("Optional root transform for the mirror ghost visuals.")]
    [SerializeField] Transform mirrorRoot;

    [Header("Mirror Parameters")]
    [Tooltip("Radius around the wall where recording starts (world units).")]
    [SerializeField] float triggerRadius = 2.0f;

    [Tooltip("Time delay between player motion and mirror replay (seconds).")]
    [SerializeField] float mirrorDelay = 2.0f;

    [Tooltip("Time interval between recorded samples (seconds).")]
    [SerializeField] float recordInterval = 0.1f;

    [Tooltip("Maximum recorded history duration (seconds).")]
    [SerializeField] float maxHistoryDuration = 12.0f;

    struct PathPoint
    {
        public float time;      // seconds since recording started
        public Vector2 pos;
    }

    readonly List<PathPoint> pathBuffer = new();

    bool recordingStarted;
    float recordingTime;       // local time since recording began
    float recordTimer;         // accumulates until recordInterval

    bool mirrorActive;
    Vector2 mirrorPosition;

    // -------- Lifecycle --------

    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        pathBuffer.Clear();
        recordingStarted = false;
        recordingTime = 0f;
        recordTimer = 0f;
        mirrorActive = false;

        // Ensure kind is consistent.
        // (If already set correctly in the prefab, this just reaffirms it.)
#if UNITY_EDITOR
        // Only touch kind in editor for safety — runtime can override via prefab.
        var soField = typeof(SwingObstacle).GetField("kind",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        if (soField != null)
        {
            soField.SetValue(this, ObstacleKind.MirrorWall);
        }
#endif

        UpdateMirrorVisual(true);
    }

    public override void UpdateObstacle(float deltaTime, Vector2 playerPosition)
    {
        base.UpdateObstacle(deltaTime, playerPosition);

        if (!IsActive) return;

        // 1. Determine actual player position source.
        Vector2 actualPlayerPos = playerTransform != null
            ? (Vector2)playerTransform.position
            : playerPosition;

        // 2. Start recording when player enters trigger radius.
        if (!recordingStarted)
        {
            Vector2 toPlayer = actualPlayerPos - Position;
            float sq = toPlayer.sqrMagnitude;
            float triggerSq = triggerRadius * triggerRadius;

            if (sq <= triggerSq)
            {
                recordingStarted = true;
                recordingTime = 0f;
                recordTimer = 0f;
                pathBuffer.Clear();
            }
        }

        if (!recordingStarted)
        {
            UpdateMirrorVisual(false);
            return;
        }

        // 3. Advance local recording time.
        recordingTime += deltaTime;
        recordTimer += deltaTime;

        // 4. Sample player path at fixed intervals.
        while (recordTimer >= recordInterval)
        {
            recordTimer -= recordInterval;
            AddSample(recordingTime, actualPlayerPos);
        }

        // 5. Compute mirror position at (recordingTime - mirrorDelay).
        float targetTime = recordingTime - mirrorDelay;
        if (targetTime <= 0f || pathBuffer.Count == 0)
        {
            mirrorActive = false;
            UpdateMirrorVisual(false);
            return;
        }

        mirrorPosition = GetInterpolatedPosition(targetTime);
        mirrorActive = true;

        UpdateMirrorVisual(true);
    }

    // -------- Path Buffer Management --------

    void AddSample(float time, Vector2 pos)
    {
        PathPoint p = new PathPoint
        {
            time = time,
            pos = pos
        };

        pathBuffer.Add(p);

        // Trim old samples beyond maxHistoryDuration.
        float cutoff = time - maxHistoryDuration;
        int removeCount = 0;

        for (int i = 0; i < pathBuffer.Count; i++)
        {
            if (pathBuffer[i].time < cutoff)
                removeCount++;
            else
                break;
        }

        if (removeCount > 0 && removeCount < pathBuffer.Count)
        {
            pathBuffer.RemoveRange(0, removeCount);
        }
        else if (removeCount >= pathBuffer.Count)
        {
            // Should not normally happen, but be safe.
            pathBuffer.Clear();
        }
    }

    Vector2 GetInterpolatedPosition(float targetTime)
    {
        if (pathBuffer.Count == 0)
            return Position;

        // If targetTime is before the first sample, clamp to first.
        if (targetTime <= pathBuffer[0].time)
            return pathBuffer[0].pos;

        // Walk until we find the segment that spans targetTime.
        for (int i = 0; i < pathBuffer.Count - 1; i++)
        {
            PathPoint a = pathBuffer[i];
            PathPoint b = pathBuffer[i + 1];

            if (targetTime >= a.time && targetTime <= b.time)
            {
                float t = Mathf.InverseLerp(a.time, b.time, targetTime);
                return Vector2.Lerp(a.pos, b.pos, t);
            }
        }

        // If beyond last sample, clamp to last.
        return pathBuffer[pathBuffer.Count - 1].pos;
    }

    // -------- Visuals --------

    void UpdateMirrorVisual(bool visible)
    {
        if (mirrorRoot == null)
            return;

        mirrorRoot.gameObject.SetActive(visible);

        if (visible)
        {
            mirrorRoot.position = mirrorPosition;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // Keep trigger radius sane.
        if (triggerRadius < 0f) triggerRadius = 0f;
        if (recordInterval < 0.01f) recordInterval = 0.01f;
        if (maxHistoryDuration < 1f) maxHistoryDuration = 1f;

        // Make sure there's a collider.
        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            Debug.LogWarning($"[MirrorWallObstacle] {name} has no Collider2D. It will never be hit.");
        }
    }
#endif
}
