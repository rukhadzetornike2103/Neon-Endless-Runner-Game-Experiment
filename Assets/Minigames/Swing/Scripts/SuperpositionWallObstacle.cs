using UnityEngine;

/// <summary>
/// Superposition wall obstacle:
/// - Alternates between solid (lethal) and passable (non-lethal) states.
/// - Durations for each state are tunable (solidTime / passableTime).
/// - Visuals swap colors to sell the two-state "superposition" vibe.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class SuperpositionWallObstacle : SwingObstacle
{
    public enum SuperpositionState
    {
        Solid,
        Passable
    }

    [Header("Timing")]
    [Tooltip("Duration in seconds while the wall is solid (lethal).")]
    [SerializeField] float solidTime = 2.0f;

    [Tooltip("Duration in seconds while the wall is passable (non-lethal).")]
    [SerializeField] float passableTime = 1.5f;

    [Header("Visuals")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Color solidColor = Color.red;
    [SerializeField] Color passableColor = Color.cyan;

    [Header("Collision")]
    [Tooltip("Collider toggled on only when Solid if lethalOnlyWhenSolid is true.")]
    [SerializeField] Collider2D wallCollider;

    [Header("Behavior")]
    [Tooltip("If true, wall is only lethal in Solid state.")]
    [SerializeField] bool lethalOnlyWhenSolid = true;

    SuperpositionState state = SuperpositionState.Solid;
    float stateTime; // time in current state

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (wallCollider == null)
            wallCollider = GetComponent<Collider2D>();

        state = SuperpositionState.Solid;
        stateTime = 0f;
        ApplyVisual();
    }

    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        // From spec for Cycle 4:
        // solidTime: 2.0, passableTime: 1.5
        if (currentCycle >= 4)
        {
            solidTime = 2.0f;
            passableTime = 1.5f;
        }

        state = SuperpositionState.Solid;
        stateTime = 0f;
        ApplyVisual();
    }

    void Update()
    {
        if (!IsActive) return;

        base.UpdateObstacle(Time.deltaTime, Position);

        float dt = Time.deltaTime;
        stateTime += dt;

        switch (state)
        {
            case SuperpositionState.Solid:
                if (stateTime >= Mathf.Max(0.05f, solidTime))
                    SwitchState(SuperpositionState.Passable);
                break;

            case SuperpositionState.Passable:
                if (stateTime >= Mathf.Max(0.05f, passableTime))
                    SwitchState(SuperpositionState.Solid);
                break;
        }
    }

    void SwitchState(SuperpositionState next)
    {
        state = next;
        stateTime = 0f;
        ApplyVisual();
    }

    void ApplyVisual()
    {
        if (spriteRenderer == null) return;

        spriteRenderer.color = state == SuperpositionState.Solid
            ? solidColor
            : passableColor;

        // Keep collider enabled only while solid when using lethalOnlyWhenSolid,
        // so passable state does not block movement.
        if (wallCollider != null && lethalOnlyWhenSolid)
        {
            wallCollider.enabled = state == SuperpositionState.Solid;
        }
    }

    public override bool ShouldKillOnContact(SwingController controller)
    {
        if (!IsActive) return false;

        if (!lethalOnlyWhenSolid)
            return base.ShouldKillOnContact(controller);

        // Lethal only while solid.
        return state == SuperpositionState.Solid && base.ShouldKillOnContact(controller);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (solidTime < 0f) solidTime = 0f;
        if (passableTime < 0f) passableTime = 0f;
        if (wallCollider == null)
            wallCollider = GetComponent<Collider2D>();
    }
#endif
}
