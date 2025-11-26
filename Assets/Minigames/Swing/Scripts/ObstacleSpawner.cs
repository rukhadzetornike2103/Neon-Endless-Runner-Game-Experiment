using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Obstacle spawner for Swing.
/// - Primary responsibility: build obstacle layouts for each cycle.
/// - Uses anchor-based spawning when anchors are available.
/// - Falls back to legacy line-based layouts for early/dev usage.
/// - Implements object pooling to match BRANCH 2 performance requirements.
/// </summary>
[DisallowMultipleComponent]
public class ObstacleSpawner : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] Transform player;
    [SerializeField] SwingController controller;
    [Tooltip("Optional explicit list of anchors. If empty, spawner will auto-discover AnchorPoint components once.")]
    [SerializeField] List<AnchorPoint> anchorPoints = new();

    [Header("Prefabs - Core / BRANCH 2")]
    [SerializeField] BasicGateObstacle basicGatePrefab;
    [SerializeField] MirrorWallObstacle mirrorWallPrefab;
    [SerializeField] TimeGateObstacle timeGatePrefab;
    [SerializeField] EchoPlayerObstacle echoPlayerPrefab;
    [SerializeField] GravityWellObstacle gravityWellPrefab;
    [SerializeField] AntiGravityObstacle antiGravityPrefab;
    [SerializeField] SuperpositionWallObstacle superpositionWallPrefab;
    [SerializeField] QuantumTunnelObstacle quantumTunnelPrefab;

    [Header("Prefabs - Advanced / BRANCH 3")]
    [SerializeField] PerspectiveShifterObstacle perspectiveShifterPrefab;
    [SerializeField] DimensionFolderObstacle dimensionFolderPrefab;
    [SerializeField] MindReaderObstacle mindReaderPrefab;
    [SerializeField] EmotionReactorObstacle emotionReactorPrefab;
    [SerializeField] LivingObstacleObstacle livingObstaclePrefab;

    [Header("Spawn Layout (legacy line-based fallback)")]
    [SerializeField] float gateY = 0f;
    [SerializeField] float firstSpawnX = 6f;
    [SerializeField] float spacingX = 6f;
    [SerializeField] int prewarmCount = 10;
    [SerializeField] bool autoSpawnOnStart = false; // CycleManager owns layout now

    [Header("Pooling & Limits")]
    [SerializeField, Min(1)] int poolSizePerType = 20;
    [SerializeField, Min(1)] int maxActiveObstacles = 15;

    // Active instances for current layout.
    readonly List<SwingObstacle> spawned = new();

    // Pooling structures.
    readonly Dictionary<SwingObstacle, Queue<SwingObstacle>> pools = new();
    readonly Dictionary<SwingObstacle, SwingObstacle> instanceToPrefab = new();

    // Anchor cache.
    List<AnchorPoint> runtimeAnchors;
    bool anchorsInitialized;

    void Awake()
    {
        // BRANCH 2 prefabs
        InitPool(basicGatePrefab);
        InitPool(mirrorWallPrefab);
        InitPool(timeGatePrefab);
        InitPool(echoPlayerPrefab);
        InitPool(gravityWellPrefab);
        InitPool(antiGravityPrefab);
        InitPool(superpositionWallPrefab);
        InitPool(quantumTunnelPrefab);

        // BRANCH 3 prefabs (advanced)
        InitPool(perspectiveShifterPrefab);
        InitPool(dimensionFolderPrefab);
        InitPool(mindReaderPrefab);
        InitPool(emotionReactorPrefab);
        InitPool(livingObstaclePrefab);

        WarnIfMissingAdvancedPrefab(perspectiveShifterPrefab, "PerspectiveShifter");
        WarnIfMissingAdvancedPrefab(dimensionFolderPrefab, "DimensionFolder");
        WarnIfMissingAdvancedPrefab(mindReaderPrefab, "MindReader");
        WarnIfMissingAdvancedPrefab(emotionReactorPrefab, "EmotionReactor");
        WarnIfMissingAdvancedPrefab(livingObstaclePrefab, "LivingObstacle");
    }

    void Start()
    {
        if (basicGatePrefab == null)
        {
            Debug.LogError("[ObstacleSpawner] BasicGate prefab is not assigned.");
            enabled = false;
            return;
        }

        if (autoSpawnOnStart && prewarmCount > 0)
        {
            SpawnBasicLine(prewarmCount, firstSpawnX, spacingX, gateY);
        }
    }

    // ---------- POOLING ----------

    Queue<SwingObstacle> InitPool(SwingObstacle prefab)
    {
        if (prefab == null) return null;

        if (!pools.TryGetValue(prefab, out var queue))
        {
            queue = new Queue<SwingObstacle>(poolSizePerType);
            pools[prefab] = queue;

            for (int i = 0; i < poolSizePerType; i++)
            {
                var inst = Instantiate(prefab, new Vector3(10000f, 10000f, 0f), Quaternion.identity, transform);
                inst.gameObject.SetActive(false);
                instanceToPrefab[inst] = prefab;
                queue.Enqueue(inst);
            }
        }

        return queue;
    }

    SwingObstacle GetFromPool(SwingObstacle prefab, Vector2 position, int cycleNumber)
    {
        if (prefab == null) return null;

        if (!pools.TryGetValue(prefab, out var queue) || queue == null)
        {
            queue = InitPool(prefab);
        }

        SwingObstacle inst = null;

        if (queue != null && queue.Count > 0)
        {
            inst = queue.Dequeue();
        }
        else
        {
            inst = Instantiate(prefab, transform);
            instanceToPrefab[inst] = prefab;
        }

        inst.gameObject.SetActive(true);
        inst.transform.position = position;
        inst.Initialize(position, cycleNumber, 1f);
        spawned.Add(inst);

        return inst;
    }

    void ReleaseToPool(SwingObstacle inst)
    {
        if (inst == null) return;

        spawned.Remove(inst);

        if (!instanceToPrefab.TryGetValue(inst, out var prefab) || prefab == null)
        {
            // Unknown origin: just disable and drop.
            inst.gameObject.SetActive(false);
            return;
        }

        if (!pools.TryGetValue(prefab, out var queue) || queue == null)
        {
            queue = new Queue<SwingObstacle>();
            pools[prefab] = queue;
        }

        inst.SetActiveState(false);
        inst.gameObject.SetActive(false);
        queue.Enqueue(inst);
    }

    void ClearSpawned()
    {
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            ReleaseToPool(spawned[i]);
        }

        spawned.Clear();
    }

    // ---------- ANCHORS ----------

    public void SetAnchors(List<AnchorPoint> anchors)
    {
        runtimeAnchors = anchors;
        anchorsInitialized = true;
    }

    IReadOnlyList<AnchorPoint> GetAnchors()
    {
        if (runtimeAnchors != null && runtimeAnchors.Count > 0)
            return runtimeAnchors;

        if (anchorPoints != null && anchorPoints.Count > 0)
            return anchorPoints;

        if (!anchorsInitialized)
        {
            runtimeAnchors = new List<AnchorPoint>(FindObjectsOfType<AnchorPoint>());
            anchorsInitialized = true;
        }

        return runtimeAnchors;
    }

    bool PositionBlocked(Vector2 candidatePos, float radius = 0.5f)
    {
        // Enforce minimum separation between obstacles.
        const float minObstacleSeparation = 1.2f;
        float minSq = (minObstacleSeparation + radius) * (minObstacleSeparation + radius);

        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] == null) continue;
            Vector2 p = spawned[i].Position;
            if ((p - candidatePos).sqrMagnitude < minSq)
                return true;
        }

        // Keep some clearance around player, if we have one.
        if (player != null)
        {
            const float minPlayerDistance = 2.0f;
            float playerSq = minPlayerDistance * minPlayerDistance;
            if (((Vector2)player.position - candidatePos).sqrMagnitude < playerSq)
                return true;
        }

        return false;
    }

    Vector2 GetRandomSpawnPosAroundAnchor(Vector2 anchorPos)
    {
        // Matches spec: 1.5–3.0 units from anchor, random direction.
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir == Vector2.zero) dir = Vector2.right;

        float dist = Random.Range(1.5f, 3.0f);
        return anchorPos + dir * dist;
    }

    // ---------- GENERIC ANCHOR-BASED SPAWNER ----------

    void SpawnAroundAnchors(
        float obstaclesPerAnchor,
        System.Func<float, SwingObstacle> pickPrefab,
        int cycleNumber)
    {
        ClearSpawned();

        var anchors = GetAnchors();
        if (anchors == null || anchors.Count == 0)
        {
            Debug.LogWarning("[ObstacleSpawner] No anchors found; falling back to line layout.");
            return;
        }

        float spawnProbabilityPerAnchor = Mathf.Clamp01(obstaclesPerAnchor);

        foreach (var anchor in anchors)
        {
            if (anchor == null) continue;
            if (spawned.Count >= maxActiveObstacles) break;

            if (Random.value < spawnProbabilityPerAnchor)
            {
                // Up to a few attempts to find a non-blocked spawn position.
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    Vector2 pos = GetRandomSpawnPosAroundAnchor(anchor.transform.position);

                    if (PositionBlocked(pos)) continue;

                    float roll = Random.value;
                    var prefab = pickPrefab(roll) ?? basicGatePrefab;
                    if (prefab == null) return;

                    GetFromPool(prefab, pos, cycleNumber);
                    break;
                }
            }
        }
    }

    // ---------- LEGACY BASIC LINE SPAWN (FALLBACK) ----------

    public void SpawnBasicLine(int count, float firstX, float spacing, float y)
    {
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            SpawnObstacle(basicGatePrefab, new Vector2(x, y), 0);
        }
    }

    // ---------- CYCLE HELPERS (PUBLIC API PRESERVED + EXTENDED) ----------

    // Cycle 1: Basic + Mirrors
    public void SpawnCycle1Layout(int count, float firstX, float spacing, float y, float mirrorChance)
    {
        // Anchor-based preferred path.
        var anchors = GetAnchors();
        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.2f; // 1 obstacle per 5 anchors
            float mwChance = Mathf.Clamp01(mirrorChance);

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (mirrorWallPrefab != null && roll < mwChance)
                        return mirrorWallPrefab;

                    return basicGatePrefab;
                },
                1);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        float mwLegacy = Mathf.Clamp01(mirrorChance);

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (mirrorWallPrefab != null && r < mwLegacy)
            {
                SpawnObstacle(mirrorWallPrefab, pos, 1);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 1);
            }
        }
    }

    // Cycle 2: TimeGates + Echo + Mirrors + Basic
    public void SpawnCycle2Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float timeGateChance,
        float echoChance,
        float mirrorChance)
    {
        var anchors = GetAnchors();
        float tg = Mathf.Clamp01(timeGateChance);
        float echo = Mathf.Clamp01(echoChance);
        float mw = Mathf.Clamp01(mirrorChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.25f; // 1 obstacle per 4 anchors

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (timeGatePrefab != null && roll < tg)
                        return timeGatePrefab;
                    if (echoPlayerPrefab != null && roll < tg + echo)
                        return echoPlayerPrefab;
                    if (mirrorWallPrefab != null && roll < tg + echo + mw)
                        return mirrorWallPrefab;

                    return basicGatePrefab;
                },
                2);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (timeGatePrefab != null && r < tg)
            {
                SpawnObstacle(timeGatePrefab, pos, 2);
            }
            else if (echoPlayerPrefab != null && r < tg + echo)
            {
                SpawnObstacle(echoPlayerPrefab, pos, 2);
            }
            else if (mirrorWallPrefab != null && r < tg + echo + mw)
            {
                SpawnObstacle(mirrorWallPrefab, pos, 2);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 2);
            }
        }
    }

    // Cycle 3: GravityWell + AntiGravity + TimeGate + Echo (+ Basic fallback)
    public void SpawnCycle3Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float gravityWellChance,
        float antiGravityChance,
        float timeGateChance,
        float echoChance)
    {
        var anchors = GetAnchors();
        float gw = Mathf.Clamp01(gravityWellChance);
        float ag = Mathf.Clamp01(antiGravityChance);
        float tg = Mathf.Clamp01(timeGateChance);
        float echo = Mathf.Clamp01(echoChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.285f; // 1 obstacle per 3.5 anchors

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (gravityWellPrefab != null && roll < gw)
                        return gravityWellPrefab;
                    if (antiGravityPrefab != null && roll < gw + ag)
                        return antiGravityPrefab;
                    if (timeGatePrefab != null && roll < gw + ag + tg)
                        return timeGatePrefab;
                    if (echoPlayerPrefab != null && roll < gw + ag + tg + echo)
                        return echoPlayerPrefab;

                    return basicGatePrefab;
                },
                3);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (gravityWellPrefab != null && r < gw)
            {
                SpawnObstacle(gravityWellPrefab, pos, 3);
            }
            else if (antiGravityPrefab != null && r < gw + ag)
            {
                SpawnObstacle(antiGravityPrefab, pos, 3);
            }
            else if (timeGatePrefab != null && r < gw + ag + tg)
            {
                SpawnObstacle(timeGatePrefab, pos, 3);
            }
            else if (echoPlayerPrefab != null && r < gw + ag + tg + echo)
            {
                SpawnObstacle(echoPlayerPrefab, pos, 3);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 3);
            }
        }
    }

    // Cycle 4: Superposition + QuantumTunnel + GravityWell + AntiGravity (+ Basic fallback)
    public void SpawnCycle4Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float superpositionChance,
        float quantumChance,
        float gravityWellChance,
        float antiGravityChance)
    {
        var anchors = GetAnchors();
        float sp = Mathf.Clamp01(superpositionChance);
        float qt = Mathf.Clamp01(quantumChance);
        float gw = Mathf.Clamp01(gravityWellChance);
        float ag = Mathf.Clamp01(antiGravityChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.333f; // 1 obstacle per 3 anchors

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (superpositionWallPrefab != null && roll < sp)
                        return superpositionWallPrefab;
                    if (quantumTunnelPrefab != null && roll < sp + qt)
                        return quantumTunnelPrefab;
                    if (gravityWellPrefab != null && roll < sp + qt + gw)
                        return gravityWellPrefab;
                    if (antiGravityPrefab != null && roll < sp + qt + gw + ag)
                        return antiGravityPrefab;

                    return basicGatePrefab;
                },
                4);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (superpositionWallPrefab != null && r < sp)
            {
                SpawnObstacle(superpositionWallPrefab, pos, 4);
            }
            else if (quantumTunnelPrefab != null && r < sp + qt)
            {
                SpawnObstacle(quantumTunnelPrefab, pos, 4);
            }
            else if (gravityWellPrefab != null && r < sp + qt + gw)
            {
                SpawnObstacle(gravityWellPrefab, pos, 4);
            }
            else if (antiGravityPrefab != null && r < sp + qt + gw + ag)
            {
                SpawnObstacle(antiGravityPrefab, pos, 4);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 4);
            }
        }
    }

    // Cycle 5: PerspectiveShifter + DimensionFolder + Superposition + QuantumTunnel + GravityWell (+ Basic fallback)
    public void SpawnCycle5Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float perspectiveChance,
        float dimensionChance,
        float superpositionChance,
        float quantumChance,
        float gravityWellChance)
    {
        var anchors = GetAnchors();
        float ps = Mathf.Clamp01(perspectiveChance);
        float df = Mathf.Clamp01(dimensionChance);
        float sp = Mathf.Clamp01(superpositionChance);
        float qt = Mathf.Clamp01(quantumChance);
        float gw = Mathf.Clamp01(gravityWellChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.36f; // slightly denser than Cycle 4

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (perspectiveShifterPrefab != null && roll < ps)
                        return perspectiveShifterPrefab;
                    if (dimensionFolderPrefab != null && roll < ps + df)
                        return dimensionFolderPrefab;
                    if (superpositionWallPrefab != null && roll < ps + df + sp)
                        return superpositionWallPrefab;
                    if (quantumTunnelPrefab != null && roll < ps + df + sp + qt)
                        return quantumTunnelPrefab;
                    if (gravityWellPrefab != null && roll < ps + df + sp + qt + gw)
                        return gravityWellPrefab;

                    return basicGatePrefab;
                },
                5);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (perspectiveShifterPrefab != null && r < ps)
            {
                SpawnObstacle(perspectiveShifterPrefab, pos, 5);
            }
            else if (dimensionFolderPrefab != null && r < ps + df)
            {
                SpawnObstacle(dimensionFolderPrefab, pos, 5);
            }
            else if (superpositionWallPrefab != null && r < ps + df + sp)
            {
                SpawnObstacle(superpositionWallPrefab, pos, 5);
            }
            else if (quantumTunnelPrefab != null && r < ps + df + sp + qt)
            {
                SpawnObstacle(quantumTunnelPrefab, pos, 5);
            }
            else if (gravityWellPrefab != null && r < ps + df + sp + qt + gw)
            {
                SpawnObstacle(gravityWellPrefab, pos, 5);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 5);
            }
        }
    }

    // Cycle 6: MindReaders + EmotionReactors + PerspectiveShifters + DimensionFolders + Superposition (+ Basic fallback)
    public void SpawnCycle6Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float mindReaderChance,
        float emotionReactorChance,
        float perspectiveChance,
        float dimensionChance,
        float superpositionChance)
    {
        var anchors = GetAnchors();
        float mr = Mathf.Clamp01(mindReaderChance);
        float er = Mathf.Clamp01(emotionReactorChance);
        float ps = Mathf.Clamp01(perspectiveChance);
        float df = Mathf.Clamp01(dimensionChance);
        float sp = Mathf.Clamp01(superpositionChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.38f;

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (mindReaderPrefab != null && roll < mr)
                        return mindReaderPrefab;
                    if (emotionReactorPrefab != null && roll < mr + er)
                        return emotionReactorPrefab;
                    if (perspectiveShifterPrefab != null && roll < mr + er + ps)
                        return perspectiveShifterPrefab;
                    if (dimensionFolderPrefab != null && roll < mr + er + ps + df)
                        return dimensionFolderPrefab;
                    if (superpositionWallPrefab != null && roll < mr + er + ps + df + sp)
                        return superpositionWallPrefab;

                    return basicGatePrefab;
                },
                6);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (mindReaderPrefab != null && r < mr)
            {
                SpawnObstacle(mindReaderPrefab, pos, 6);
            }
            else if (emotionReactorPrefab != null && r < mr + er)
            {
                SpawnObstacle(emotionReactorPrefab, pos, 6);
            }
            else if (perspectiveShifterPrefab != null && r < mr + er + ps)
            {
                SpawnObstacle(perspectiveShifterPrefab, pos, 6);
            }
            else if (dimensionFolderPrefab != null && r < mr + er + ps + df)
            {
                SpawnObstacle(dimensionFolderPrefab, pos, 6);
            }
            else if (superpositionWallPrefab != null && r < mr + er + ps + df + sp)
            {
                SpawnObstacle(superpositionWallPrefab, pos, 6);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 6);
            }
        }
    }

    // Cycle 7: LivingObstacles + MindReaders + EmotionReactors (+ Basic fallback)
    public void SpawnCycle7Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float livingChance,
        float mindReaderChance,
        float emotionReactorChance)
    {
        var anchors = GetAnchors();
        float lo = Mathf.Clamp01(livingChance);
        float mr = Mathf.Clamp01(mindReaderChance);
        float er = Mathf.Clamp01(emotionReactorChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.40f;

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (livingObstaclePrefab != null && roll < lo)
                        return livingObstaclePrefab;
                    if (mindReaderPrefab != null && roll < lo + mr)
                        return mindReaderPrefab;
                    if (emotionReactorPrefab != null && roll < lo + mr + er)
                        return emotionReactorPrefab;

                    return basicGatePrefab;
                },
                7);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (livingObstaclePrefab != null && r < lo)
            {
                SpawnObstacle(livingObstaclePrefab, pos, 7);
            }
            else if (mindReaderPrefab != null && r < lo + mr)
            {
                SpawnObstacle(mindReaderPrefab, pos, 7);
            }
            else if (emotionReactorPrefab != null && r < lo + mr + er)
            {
                SpawnObstacle(emotionReactorPrefab, pos, 7);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 7);
            }
        }
    }

    // Cycle 8: Full mix of advanced types (+ Basic fallback)
    public void SpawnCycle8Layout(
        int count,
        float firstX,
        float spacing,
        float y,
        float livingChance,
        float mindReaderChance,
        float emotionReactorChance,
        float perspectiveChance,
        float dimensionChance,
        float superpositionChance,
        float quantumChance,
        float gravityWellChance)
    {
        var anchors = GetAnchors();
        float lo = Mathf.Clamp01(livingChance);
        float mr = Mathf.Clamp01(mindReaderChance);
        float er = Mathf.Clamp01(emotionReactorChance);
        float ps = Mathf.Clamp01(perspectiveChance);
        float df = Mathf.Clamp01(dimensionChance);
        float sp = Mathf.Clamp01(superpositionChance);
        float qt = Mathf.Clamp01(quantumChance);
        float gw = Mathf.Clamp01(gravityWellChance);

        if (anchors != null && anchors.Count > 0)
        {
            float density = 0.42f;

            SpawnAroundAnchors(
                density,
                roll =>
                {
                    if (livingObstaclePrefab != null && roll < lo)
                        return livingObstaclePrefab;
                    if (mindReaderPrefab != null && roll < lo + mr)
                        return mindReaderPrefab;
                    if (emotionReactorPrefab != null && roll < lo + mr + er)
                        return emotionReactorPrefab;
                    if (perspectiveShifterPrefab != null && roll < lo + mr + er + ps)
                        return perspectiveShifterPrefab;
                    if (dimensionFolderPrefab != null && roll < lo + mr + er + ps + df)
                        return dimensionFolderPrefab;
                    if (superpositionWallPrefab != null && roll < lo + mr + er + ps + df + sp)
                        return superpositionWallPrefab;
                    if (quantumTunnelPrefab != null && roll < lo + mr + er + ps + df + sp + qt)
                        return quantumTunnelPrefab;
                    if (gravityWellPrefab != null && roll < lo + mr + er + ps + df + sp + qt + gw)
                        return gravityWellPrefab;

                    return basicGatePrefab;
                },
                8);

            return;
        }

        // Legacy fallback: line-based.
        ClearSpawned();

        for (int i = 0; i < count; i++)
        {
            if (spawned.Count >= maxActiveObstacles) break;

            float x = firstX + i * spacing;
            Vector2 pos = new Vector2(x, y);
            float r = Random.value;

            if (livingObstaclePrefab != null && r < lo)
            {
                SpawnObstacle(livingObstaclePrefab, pos, 8);
            }
            else if (mindReaderPrefab != null && r < lo + mr)
            {
                SpawnObstacle(mindReaderPrefab, pos, 8);
            }
            else if (emotionReactorPrefab != null && r < lo + mr + er)
            {
                SpawnObstacle(emotionReactorPrefab, pos, 8);
            }
            else if (perspectiveShifterPrefab != null && r < lo + mr + er + ps)
            {
                SpawnObstacle(perspectiveShifterPrefab, pos, 8);
            }
            else if (dimensionFolderPrefab != null && r < lo + mr + er + ps + df)
            {
                SpawnObstacle(dimensionFolderPrefab, pos, 8);
            }
            else if (superpositionWallPrefab != null && r < lo + mr + er + ps + df + sp)
            {
                SpawnObstacle(superpositionWallPrefab, pos, 8);
            }
            else if (quantumTunnelPrefab != null && r < lo + mr + er + ps + df + sp + qt)
            {
                SpawnObstacle(quantumTunnelPrefab, pos, 8);
            }
            else if (gravityWellPrefab != null && r < lo + mr + er + ps + df + sp + qt + gw)
            {
                SpawnObstacle(gravityWellPrefab, pos, 8);
            }
            else
            {
                SpawnObstacle(basicGatePrefab, pos, 8);
            }
        }
    }

    // ---------- INTERNAL SPAWN WRAPPER ----------

    void SpawnObstacle(SwingObstacle prefab, Vector2 pos, int cycleNumber)
    {
        if (prefab == null) return;
        if (spawned.Count >= maxActiveObstacles) return;

        GetFromPool(prefab, pos, cycleNumber);
    }

    void WarnIfMissingAdvancedPrefab(SwingObstacle prefab, string label)
    {
        if (prefab != null) return;

        Debug.LogWarning($"[ObstacleSpawner] {label} prefab not assigned; will fall back to BasicGate for that type.");
    }
}
