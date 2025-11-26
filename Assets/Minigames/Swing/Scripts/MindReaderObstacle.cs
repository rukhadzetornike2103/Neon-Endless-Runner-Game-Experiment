using UnityEngine;

/// <summary>
/// Advanced Swing obstacle (BRANCH 3).
/// "Mind Reader":
/// - Designed to predict the player's likely path and move to block it.
/// - In this branch it is a data carrier; the actual prediction / movement
///   will be implemented by higher-level AI systems later.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class MindReaderObstacle : SwingObstacle
{
    [Header("Prediction Settings")]
    [SerializeField, Tooltip("How far into the future (seconds) we try to predict the player path.")]
    float predictionHorizonSeconds = 1.2f;

    [SerializeField, Tooltip("Radius around the predicted point this obstacle considers 'blocked'.")]
    float blockRadius = 1.5f;

    [SerializeField, Tooltip("Base prediction accuracy (0-1). Used as design-time knob.")]
    [Range(0f, 1f)]
    float baseAccuracy = 0.6f;

    [SerializeField, Tooltip("Maximum accuracy this obstacle can reach (0-1).")]
    [Range(0f, 1f)]
    float maxAccuracy = 0.85f;

    [Header("Collision")]
    [Tooltip("Collider used for detecting player contact. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D mindCollider;

    [Header("Telemetry (optional)")]
    [Tooltip("Optional emotion system reference for future use. Auto-grabbed if empty.")]
    [SerializeField] EmotionResponseSystem emotionSystem;

    [Header("Behavior")]
    [Tooltip("Toggle to enable/disable MindReader movement behavior.")]
    [SerializeField] bool enableMindReaderBehavior = true;

    [SerializeField, Tooltip("Max move speed toward target (units/sec).")]
    float maxMoveSpeed = 4f;

    [SerializeField, Tooltip("Max distance from spawn this obstacle can reposition (units).")]
    float maxRepositionRadius = 5f;

    [SerializeField, Tooltip("Minimum separation from the player when choosing a target (units).")]
    float minSeparationFromPlayer = 1.2f;

    [SerializeField, Tooltip("Seconds between prediction ticks.")]
    float tickInterval = 0.2f;

    [Header("Debug (read-only)")]
    [SerializeField, Tooltip("Latest computed accuracy after difficulty scaling.")]
    float currentAccuracy;
    [SerializeField, Tooltip("Current target position after clamping and separation checks.")]
    Vector2 currentTarget;
    [SerializeField, Tooltip("Raw predicted point before clamping.")]
    Vector2 currentPrediction;

    float lastTickTime;
    Vector2 spawnPosition;
    public int CurrentCycle { private get; set; } = 1;
    public Vector2 CurrentTarget => currentTarget;
    public float CurrentAccuracy => currentAccuracy;
    public Vector2 CurrentPrediction => currentPrediction;

    /// <summary>Seconds ahead we try to predict the player movement.</summary>
    public float PredictionHorizonSeconds => predictionHorizonSeconds;

    /// <summary>Radius considered 'blocked' around predicted position.</summary>
    public float BlockRadius => blockRadius;

    /// <summary>Baseline accuracy used by AI systems.</summary>
    public float BaseAccuracy => baseAccuracy;

    /// <summary>Upper bound for accuracy scaling with difficulty.</summary>
    public float MaxAccuracy => maxAccuracy;

    public override void OnPlayerCollision(SwingController controller)
    {
        base.OnPlayerCollision(controller);

        // Behavior handled via TickAI; collision contract unchanged.
    }

    void OnEnable()
    {
        spawnPosition = transform.position;
        currentTarget = spawnPosition;
        lastTickTime = 0f;
    }

    void Awake()
    {
        if (mindCollider == null)
            mindCollider = GetComponent<Collider2D>();
        if (emotionSystem == null)
            emotionSystem = FindObjectOfType<EmotionResponseSystem>();
    }

    public void TickAI(float dt, Vector2 playerPos, Vector2 playerVel, float gravityY)
    {
        if (!enableMindReaderBehavior) return;

        // Move toward current target each frame.
        transform.position = Vector2.MoveTowards((Vector2)transform.position, currentTarget, maxMoveSpeed * dt);

        float now = Time.time;
        if (now - lastTickTime < tickInterval) return;
        lastTickTime = now;

        Vector2 predicted = ComputePredictedPoint(playerPos, playerVel, gravityY);
        currentPrediction = predicted;

        // Clamp to allowed radius around spawn
        Vector2 toPred = predicted - spawnPosition;
        float predDist = toPred.magnitude;
        Vector2 clamped = predDist > maxRepositionRadius
            ? spawnPosition + toPred.normalized * maxRepositionRadius
            : predicted;

        // Enforce minimum separation from player
        Vector2 toPlayer = clamped - playerPos;
        float distToPlayer = toPlayer.magnitude;
        if (distToPlayer < minSeparationFromPlayer && distToPlayer > 0.001f)
        {
            clamped = playerPos + toPlayer.normalized * minSeparationFromPlayer;
        }

        currentTarget = clamped;
    }

    public Vector2 ComputePredictedPoint(Vector2 playerPos, Vector2 playerVel, float gravityY)
    {
        float t = Mathf.Max(0f, predictionHorizonSeconds);
        Vector2 gravity = new Vector2(0f, gravityY);
        Vector2 truePrediction = playerPos + playerVel * t + 0.5f * gravity * (t * t);

        float difficulty01 = Mathf.Clamp01(Mathf.InverseLerp(5f, 8f, CurrentCycle));
        currentAccuracy = Mathf.Lerp(baseAccuracy, maxAccuracy, difficulty01);

        Vector2 offset = Vector2.zero;
        if (playerVel.sqrMagnitude > 0.0001f)
        {
            Vector2 perp = new Vector2(-playerVel.y, playerVel.x).normalized;
            float offsetMag = blockRadius * 0.5f;
            offset = perp * offsetMag;
        }

        Vector2 perturbed = truePrediction + offset;
        return Vector2.Lerp(perturbed, truePrediction, currentAccuracy);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (predictionHorizonSeconds < 0f) predictionHorizonSeconds = 0f;
        if (blockRadius < 0f) blockRadius = 0f;
        baseAccuracy = Mathf.Clamp01(baseAccuracy);
        maxAccuracy = Mathf.Clamp01(maxAccuracy);
        if (baseAccuracy > maxAccuracy) baseAccuracy = maxAccuracy;
        if (maxMoveSpeed < 0f) maxMoveSpeed = 0f;
        if (maxRepositionRadius < 0f) maxRepositionRadius = 0f;
        if (minSeparationFromPlayer < 0f) minSeparationFromPlayer = 0f;
        if (tickInterval < 0.01f) tickInterval = 0.01f;
        if (mindCollider == null)
            mindCollider = GetComponent<Collider2D>();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, blockRadius);

        Vector2 spawn = spawnPosition == Vector2.zero ? (Vector2)transform.position : spawnPosition;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(spawn, 0.15f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(currentTarget, 0.15f);
        Gizmos.DrawLine(transform.position, currentPrediction);
    }
#endif
}
