using UnityEngine;

/// <summary>
/// Advanced Swing obstacle (BRANCH 3).
/// "Living Obstacle": coordinates simple visual pulses with nearby group members.
/// Lethality/collider is unchanged; only visuals scale briefly on triggers.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class LivingObstacleObstacle : SwingObstacle
{
    [Header("Coordination Group")]
    [SerializeField, Tooltip("ID used to group LivingObstacles into a coordinated set.")]
    int groupId = 0;

    [SerializeField, Tooltip("Radius within which neighbors are considered for coordination.")]
    float coordinationRadius = 5f;

    [Header("Timing")]
    [SerializeField, Tooltip("Base delay before this obstacle reacts (seconds).")]
    float baseReactionDelay = 0.4f;

    [SerializeField, Tooltip("Random extra delay range added to base (seconds).")]
    float maxReactionRandomOffset = 0.3f;

    [Header("Roles")]
    [SerializeField, Tooltip("If true, this obstacle can start patterns.")]
    bool canLead = true;

    [SerializeField, Tooltip("If true, this obstacle can follow others in the same group.")]
    bool canFollow = true;

    [Header("Behavior")]
    [SerializeField, Tooltip("Toggle to enable/disable coordination behavior for debugging.")]
    bool enableCoordinationBehavior = true;

    [SerializeField, Tooltip("Minimum visual scale during a pulse reaction.")]
    float pulseScaleMin = 0.9f;

    [SerializeField, Tooltip("Maximum visual scale during a pulse reaction.")]
    float pulseScaleMax = 1.15f;

    [SerializeField, Tooltip("Seconds to interpolate from min to max scale during a pulse.")]
    float pulseDuration = 0.35f;

    [Header("Collision")]
    [Tooltip("Collider used to detect player contact. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D livingCollider;

    [Header("Telemetry (optional)")]
    [Tooltip("Optional emotion system reference for future use. Auto-grabbed if empty.")]
    [SerializeField] EmotionResponseSystem emotionSystem;

    [Header("AI (optional)")]
    [Tooltip("Optional AI system reference for coordination. Auto-grabbed if empty.")]
    [SerializeField] SwingObstacleAISystem aiSystem;

    Vector3 baseScale = Vector3.one;
    float nextReactionTime = float.PositiveInfinity;
    bool missingAISystemWarned;

    public int GroupId => groupId;
    public float CoordinationRadius => coordinationRadius;
    public float BaseReactionDelay => baseReactionDelay;
    public float MaxReactionRandomOffset => maxReactionRandomOffset;
    public bool CanLead => canLead;
    public bool CanFollow => canFollow;
    public bool EnableCoordinationBehavior => enableCoordinationBehavior;

    public override void OnPlayerCollision(SwingController controller)
    {
        base.OnPlayerCollision(controller);

        if (!enableCoordinationBehavior) return;
        if (aiSystem == null)
        {
            DisableCoordinationDueToMissingAI();
            return;
        }

        if (canLead)
        {
            nextReactionTime = Time.time + baseReactionDelay;
            aiSystem.NotifyLivingGroupTrigger(groupId, transform.position);
        }
    }

    void Awake()
    {
        if (livingCollider == null)
            livingCollider = GetComponent<Collider2D>();
        if (emotionSystem == null)
            emotionSystem = FindObjectOfType<EmotionResponseSystem>();
        if (aiSystem == null)
            aiSystem = FindObjectOfType<SwingObstacleAISystem>();

        baseScale = transform.localScale;

        if (aiSystem == null && enableCoordinationBehavior)
        {
            DisableCoordinationDueToMissingAI();
        }
    }

    void OnEnable()
    {
        baseScale = transform.localScale;
        nextReactionTime = float.PositiveInfinity;
    }

    void Update()
    {
        if (!enableCoordinationBehavior) return;

        float now = Time.time;

        bool isPulsing = now >= nextReactionTime;
        if (!isPulsing)
        {
            transform.localScale = baseScale;
            return;
        }

        float elapsed = now - nextReactionTime;
        float t = pulseDuration > 0f ? Mathf.Clamp01(elapsed / pulseDuration) : 1f;
        float scale = Mathf.Lerp(pulseScaleMin, pulseScaleMax, t);
        transform.localScale = baseScale * scale;

        if (elapsed >= pulseDuration)
        {
            transform.localScale = baseScale;
            nextReactionTime = float.PositiveInfinity;
        }
    }

    public void OnGroupTriggered()
    {
        if (!enableCoordinationBehavior) return;
        if (!canFollow) return;

        float randomOffset = maxReactionRandomOffset > 0f
            ? Random.Range(0f, maxReactionRandomOffset)
            : 0f;

        nextReactionTime = Time.time + baseReactionDelay + randomOffset;
    }

    void DisableCoordinationDueToMissingAI()
    {
        if (missingAISystemWarned) return;

        missingAISystemWarned = true;
        enableCoordinationBehavior = false;
        Debug.LogWarning($"[LivingObstacle] {name} has no SwingObstacleAISystem in scene; coordination disabled but obstacle remains lethal.");
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (coordinationRadius < 0f) coordinationRadius = 0f;
        if (baseReactionDelay < 0f) baseReactionDelay = 0f;
        if (maxReactionRandomOffset < 0f) maxReactionRandomOffset = 0f;
        if (pulseDuration < 0f) pulseDuration = 0f;
        if (pulseScaleMin < 0f) pulseScaleMin = 0f;
        if (pulseScaleMax < 0f) pulseScaleMax = pulseScaleMin;
        if (livingCollider == null)
            livingCollider = GetComponent<Collider2D>();
        if (emotionSystem == null)
            emotionSystem = FindObjectOfType<EmotionResponseSystem>();
        if (aiSystem == null)
            aiSystem = FindObjectOfType<SwingObstacleAISystem>();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 1f, 0.4f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, coordinationRadius);

        if (enableCoordinationBehavior && Time.time >= nextReactionTime && Time.time <= nextReactionTime + pulseDuration)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, 0.15f);
        }
    }
#endif
}
