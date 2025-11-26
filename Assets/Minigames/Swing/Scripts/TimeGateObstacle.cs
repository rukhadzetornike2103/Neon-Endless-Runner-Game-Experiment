using UnityEngine;

/// <summary>
/// Time gate obstacle.
/// - Alternates between open (safe) and closed (lethal) states.
/// - Uses a simple state machine: Opening → Open → Closing → Closed.
/// - Timings are controlled by total cycleDuration + closedFraction.
/// - Visuals: color swap and optional transition hooks (for UI / radial bar).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class TimeGateObstacle : SwingObstacle
{
    public enum GateState
    {
        Opening,
        Open,
        Closing,
        Closed
    }

    [Header("Timing")]
    [Tooltip("Total period for one full open+closed cycle (seconds).")]
    [SerializeField] float cycleDuration = 3f;                 // spec: 3.0s in Cycle 2
    [Tooltip("Fraction of cycle spent closed (lethal).")]
    [SerializeField, Range(0f, 1f)] float closedFraction = 0.5f; // spec: 1.5s open / 1.5s closed

    [Header("Transition Timing")]
    [Tooltip("Duration of Opening and Closing states (seconds).")]
    [SerializeField] float transitionDuration = 0.3f;          // spec: 0.3s for open/close anim

    [Header("Visuals (optional)")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [Tooltip("Collider that blocks/kills when closed. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D gateCollider;
    [SerializeField] Color openColor = Color.green;
    [SerializeField] Color closedColor = Color.red;
    [Tooltip("Optional: 0–1 radial progress for UI/FX (not required).")]
    [SerializeField] string progressShaderProperty = "_Progress";

    GateState state = GateState.Closed;
    float stateTime;              // time in current state
    float openTime;               // pure open duration (excluding transitions)
    float closedTime;             // pure closed duration (excluding transitions)

    bool isClosed;                // cached lethal flag for ShouldKillOnContact

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (gateCollider == null)
            gateCollider = GetComponent<Collider2D>();

        RecomputeDurations();
        state = GateState.Closed;
        stateTime = 0f;
        isClosed = true;
        UpdateColliderState();
        UpdateVisual(0f);
    }

    /// <summary>
    /// Optional: initialize from a cycle-specific param set (cycleTime, openRatio, etc.).
    /// Called by external systems if they want to sync this gate with CycleDefinition.
    /// </summary>
    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        RecomputeDurations();
        state = GateState.Closed;
        stateTime = 0f;
        isClosed = true;
        UpdateColliderState();
        UpdateVisual(0f);
    }

    void Update()
    {
        if (!IsActive) return;
        if (cycleDuration <= 0f) return;

        float dt = Time.deltaTime;
        stateTime += dt;

        switch (state)
        {
            case GateState.Closed:
                if (stateTime >= closedTime)
                    SwitchState(GateState.Opening);
                break;

            case GateState.Opening:
                if (stateTime >= transitionDuration)
                    SwitchState(GateState.Open);
                break;

            case GateState.Open:
                if (stateTime >= openTime)
                    SwitchState(GateState.Closing);
                break;

            case GateState.Closing:
                if (stateTime >= transitionDuration)
                    SwitchState(GateState.Closed);
                break;
        }

        // Update visuals with normalized progress within state.
        float stateDuration = GetStateDuration(state);
        float normalized = stateDuration > 0f ? Mathf.Clamp01(stateTime / stateDuration) : 0f;
        UpdateVisual(normalized);
    }

    void SwitchState(GateState newState)
    {
        state = newState;
        stateTime = 0f;

        // Closed state is the only lethal one.
        isClosed = (state == GateState.Closed);
        UpdateColliderState();
    }

    float GetStateDuration(GateState s)
    {
        switch (s)
        {
            case GateState.Opening:
            case GateState.Closing:
                return transitionDuration;
            case GateState.Open:
                return openTime;
            case GateState.Closed:
            default:
                return closedTime;
        }
    }

    void RecomputeDurations()
    {
        // Derive pure open/closed durations from total cycle + closedFraction.
        float total = Mathf.Max(0.1f, cycleDuration);
        float closedPortion = Mathf.Clamp01(closedFraction);
        float openPortion = 1f - closedPortion;

        closedTime = total * closedPortion;
        openTime = total * openPortion;

        // Clamp so transitions fit inside.
        float minCore = 2f * transitionDuration;
        if (openTime < 0f) openTime = 0f;
        if (closedTime < 0f) closedTime = 0f;

        // If open/closed become too tiny, we still keep the transition times.
        if (openTime + closedTime < minCore)
        {
            float scale = minCore / Mathf.Max(0.0001f, openTime + closedTime);
            openTime *= scale;
            closedTime *= scale;
        }
    }

    void UpdateVisual(float stateProgress)
    {
        if (spriteRenderer == null) return;

        // Simple color logic: closed = closedColor, else = openColor.
        spriteRenderer.color = isClosed ? closedColor : openColor;

        // Optional: write progress to shader for radial bar, etc.
        if (!string.IsNullOrEmpty(progressShaderProperty) &&
            spriteRenderer.material.HasProperty(progressShaderProperty))
        {
            spriteRenderer.material.SetFloat(progressShaderProperty, stateProgress);
        }
    }

    public override bool ShouldKillOnContact(SwingController controller)
    {
        // Only lethal while in Closed state and active.
        return IsActive && isClosed;
    }

    void UpdateColliderState()
    {
        if (gateCollider == null) return;

        gateCollider.enabled = isClosed;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (cycleDuration < 0.1f) cycleDuration = 0.1f;
        if (transitionDuration < 0f) transitionDuration = 0f;
        if (gateCollider == null)
            gateCollider = GetComponent<Collider2D>();
        RecomputeDurations();
    }
#endif
}
