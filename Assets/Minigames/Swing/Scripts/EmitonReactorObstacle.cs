using UnityEngine;

/// <summary>
/// Advanced Swing obstacle (BRANCH 3).
/// "Emotion Reactor":
/// - Changes its behavior based on how the player is swinging (rhythm, risk).
/// - In this branch it is a data container; an external system will read these
///   parameters and decide how to react (open up, tighten, become aggressive, etc.).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class EmotionReactorObstacle : SwingObstacle
{
    [Header("Rhythm Window")]
    [SerializeField, Tooltip("How long (seconds) of recent play we consider for rhythm analysis.")]
    float analysisWindowSeconds = 4f;

    [Header("Player Style Thresholds")]
    [SerializeField, Tooltip("Below this tap/hold frequency the player is considered 'calm'.")]
    float calmFrequencyThreshold = 0.7f;

    [SerializeField, Tooltip("Above this tap/hold frequency the player is considered 'aggressive'.")]
    float aggressiveFrequencyThreshold = 1.4f;

    [Header("Behavior Weights")]
    [SerializeField, Tooltip("How strongly this obstacle should respond to calm play (0-1).")]
    [Range(0f, 1f)]
    float calmResponseWeight = 0.5f;

    [SerializeField, Tooltip("How strongly this obstacle should respond to aggressive play (0-1).")]
    [Range(0f, 1f)]
    float aggressiveResponseWeight = 0.8f;

    [Header("Intensity Scaling")]
    [Tooltip("Minimum scale multiplier applied to collider/visuals at lowest intensity.")]
    [SerializeField] float minScale = 0.85f;

    [Tooltip("Maximum scale multiplier applied at highest intensity.")]
    [SerializeField] float maxScale = 1.2f;

    [Tooltip("Optional base pulse speed; multiplied by intensity if > 0 (for future VFX).")]
    [SerializeField] float basePulseSpeed = 0f;

    [Tooltip("Transform to scale for visuals. If null, this transform is used.")]
    [SerializeField] Transform visualRoot;

    [Header("Collision")]
    [Tooltip("Collider used to detect player contact. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D reactorCollider;

    [Header("Telemetry (read-only)")]
    [Tooltip("Optional central emotion system to read player style metrics. Auto-grabbed if empty.")]
    [SerializeField] EmotionResponseSystem emotionSystem;

    float lastTapFrequency;
    float lastHoldDuty;
    PlayerPatternAnalyzer.PlayStyle lastPlayStyle = PlayerPatternAnalyzer.PlayStyle.Neutral;
    float currentIntensity = 0.5f;
    Vector3 initialVisualScale = Vector3.one;
    float initialCircleRadius = -1f;
    Vector2 initialBoxSize = Vector2.zero;

    /// <summary>Seconds of input history to consider.</summary>
    public float AnalysisWindowSeconds => analysisWindowSeconds;

    /// <summary>Tap/hold frequency below which the player is treated as calm.</summary>
    public float CalmFrequencyThreshold => calmFrequencyThreshold;

    /// <summary>Tap/hold frequency above which the player is treated as aggressive.</summary>
    public float AggressiveFrequencyThreshold => aggressiveFrequencyThreshold;

    /// <summary>Weight for how much we react to calm patterns.</summary>
    public float CalmResponseWeight => calmResponseWeight;

    /// <summary>Weight for how much we react to aggressive patterns.</summary>
    public float AggressiveResponseWeight => aggressiveResponseWeight;
    public float LastTapFrequency => lastTapFrequency;
    public float LastHoldDutyCycle => lastHoldDuty;
    public PlayerPatternAnalyzer.PlayStyle LastPlayStyle => lastPlayStyle;
    public float CurrentIntensity => currentIntensity;

    public override void OnPlayerCollision(SwingController controller)
    {
        base.OnPlayerCollision(controller);

        // NOTE:
        // BRANCH 3 does NOT directly change behavior here.
        // A later "EmotionResponseSystem" / "PlayerPatternAnalyzer" will:
        // - Track tap/hold rhythm over AnalysisWindowSeconds
        // - Classify player style vs Calm/Aggressive thresholds
        // - Use CalmResponseWeight / AggressiveResponseWeight
        //   to choose which obstacle behavior profile to apply.
    }

    void Awake()
    {
        if (reactorCollider == null)
            reactorCollider = GetComponent<Collider2D>();
        if (emotionSystem == null)
            emotionSystem = FindObjectOfType<EmotionResponseSystem>();

        visualRoot = visualRoot != null ? visualRoot : transform;
        initialVisualScale = visualRoot != null ? visualRoot.localScale : Vector3.one;

        CacheColliderBaseline();
    }

    void Update()
    {
        if (emotionSystem != null)
        {
            lastTapFrequency = emotionSystem.CurrentTapFrequency;
            lastHoldDuty = emotionSystem.CurrentHoldDutyCycle;
            lastPlayStyle = emotionSystem.CurrentPlayStyle;
        }
        else
        {
            lastTapFrequency = 0f;
            lastHoldDuty = 0f;
            lastPlayStyle = PlayerPatternAnalyzer.PlayStyle.Neutral;
        }

        UpdateIntensity();
        ApplyIntensity(currentIntensity);
    }

    void UpdateIntensity()
    {
        float calm = Mathf.Max(0f, calmFrequencyThreshold);
        float agg = Mathf.Max(calm, aggressiveFrequencyThreshold);
        float aggression01 = Mathf.InverseLerp(calm, agg, lastTapFrequency);

        float calmWeight = Mathf.Clamp01(calmResponseWeight);
        float aggWeight = Mathf.Clamp01(aggressiveResponseWeight);
        float blended = Mathf.Lerp(calmWeight, aggWeight, aggression01);

        currentIntensity = Mathf.Clamp01(blended);
    }

    void ApplyIntensity(float intensity01)
    {
        float scale = Mathf.Lerp(minScale, maxScale, intensity01);

        // Scale visuals
        if (visualRoot != null)
        {
            visualRoot.localScale = initialVisualScale * scale;
        }

        // Adjust collider size safely (stays enabled/lethal)
        if (reactorCollider is CircleCollider2D circle)
        {
            float baseRadius = initialCircleRadius >= 0f ? initialCircleRadius : circle.radius;
            circle.radius = Mathf.Max(0f, baseRadius) * scale;
        }
        else if (reactorCollider is BoxCollider2D box)
        {
            Vector2 baseSize = initialBoxSize != Vector2.zero ? initialBoxSize : box.size;
            box.size = baseSize * scale;
        }
        // Other collider types left unchanged deliberately.

        // basePulseSpeed reserved for VFX/anim hook later.
    }

    void CacheColliderBaseline()
    {
        if (reactorCollider is CircleCollider2D circle)
        {
            initialCircleRadius = circle.radius;
        }
        else if (reactorCollider is BoxCollider2D box)
        {
            initialBoxSize = box.size;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (analysisWindowSeconds < 0f) analysisWindowSeconds = 0f;
        if (calmFrequencyThreshold < 0f) calmFrequencyThreshold = 0f;
        if (aggressiveFrequencyThreshold < 0f) aggressiveFrequencyThreshold = 0f;
        calmResponseWeight = Mathf.Clamp01(calmResponseWeight);
        aggressiveResponseWeight = Mathf.Clamp01(aggressiveResponseWeight);
        if (reactorCollider == null)
            reactorCollider = GetComponent<Collider2D>();
        if (emotionSystem == null)
            emotionSystem = FindObjectOfType<EmotionResponseSystem>();
        if (visualRoot == null)
            visualRoot = transform;
        if (minScale < 0f) minScale = 0f;
        if (maxScale < minScale) maxScale = minScale;
        CacheColliderBaseline();
    }
#endif
}
