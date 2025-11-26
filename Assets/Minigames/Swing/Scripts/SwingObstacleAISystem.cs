using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight AI loop for advanced Swing obstacles (Branch 3).
/// Finds and ticks MindReader obstacles with current player state.
/// </summary>
[DisallowMultipleComponent]
public class SwingObstacleAISystem : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] SwingController controller;
    [SerializeField] RopePhysics ropePhysics;

    [Header("Debug")]
    [SerializeField] bool enableDebugLogging = false;
    [SerializeField] int lastTriggeredGroupId = -1;
    [SerializeField] int lastTriggeredCount = 0;

    readonly List<MindReaderObstacle> mindReaders = new();
    readonly List<LivingObstacleObstacle> livingObstacles = new();

    void Awake()
    {
        if (controller == null)
            controller = FindObjectOfType<SwingController>();
        if (ropePhysics == null)
            ropePhysics = FindObjectOfType<RopePhysics>();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        RefreshMindReaders();
        RefreshLivingObstacles();
        TickMindReaders(dt, mindReaders);
    }

    void RefreshMindReaders()
    {
        mindReaders.Clear();
        mindReaders.AddRange(FindObjectsOfType<MindReaderObstacle>());
    }

    public void TickMindReaders(float dt, IList<MindReaderObstacle> obstacles)
    {
        if (controller == null || ropePhysics == null) return;
        if (obstacles == null || obstacles.Count == 0) return;

        Vector2 playerPos = controller != null ? (Vector2)controller.transform.position : Vector2.zero;
        Vector2 playerVel = ropePhysics != null ? ropePhysics.Velocity : Vector2.zero;
        float gravityY = ropePhysics != null ? -ropePhysics.Gravity : Physics2D.gravity.y;
        int cycle = controller != null ? controller.CurrentCycle : 1;

        int ticked = 0;
        for (int i = 0; i < obstacles.Count; i++)
        {
            var o = obstacles[i];
            if (o == null || !o.isActiveAndEnabled) continue;
            o.CurrentCycle = cycle;
            o.TickAI(dt, playerPos, playerVel, gravityY);
            ticked++;
        }

        if (enableDebugLogging)
        {
            Debug.Log($"[SwingObstacleAISystem] Ticked {ticked} MindReaders.");
        }
    }

    void RefreshLivingObstacles()
    {
        livingObstacles.Clear();
        livingObstacles.AddRange(FindObjectsOfType<LivingObstacleObstacle>());
    }

    public void NotifyLivingGroupTrigger(int groupId, Vector2 triggerPosition)
    {
        if (livingObstacles.Count == 0)
            RefreshLivingObstacles();

        lastTriggeredGroupId = groupId;
        lastTriggeredCount = 0;

        for (int i = 0; i < livingObstacles.Count; i++)
        {
            var o = livingObstacles[i];
            if (o == null || !o.isActiveAndEnabled) continue;
            if (o.GroupId != groupId) continue;

            float radius = o.CoordinationRadius;
            if (radius > 0f)
            {
                float dist = Vector2.Distance(triggerPosition, o.transform.position);
                if (dist > radius) continue;
            }

            o.OnGroupTriggered();
            lastTriggeredCount++;
        }

        if (enableDebugLogging && lastTriggeredCount > 0)
        {
            Debug.Log($"[SwingObstacleAISystem] Triggered group {groupId} for {lastTriggeredCount} living obstacles.");
        }
    }
}
