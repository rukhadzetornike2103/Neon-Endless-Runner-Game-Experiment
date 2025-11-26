using UnityEngine;

/// <summary>
/// Advanced Swing obstacle (BRANCH 3).
/// Represents a "Perspective Shifter":
/// - When the player passes through/collides, the game can temporarily
///   change gravity / orientation for a short duration.
/// - For now, this is a data carrier only; actual gravity changes will be
///   hooked up once SwingController / RopePhysics expose a public API.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class PerspectiveShifterObstacle : SwingObstacle
{
    [Header("Perspective Shift")]
    [SerializeField, Tooltip("Target gravity direction in degrees. 90 = up, -90 = down, etc.")]
    float gravityAngleDegrees = 90f;

    [SerializeField, Tooltip("How long (seconds) the shifted perspective should last.")]
    float shiftDurationSeconds = 2f;

    [Header("Collision")]
    [Tooltip("Collider used to detect player contact. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D shifterCollider;

    /// <summary>Angle in degrees for the new gravity / orientation.</summary>
    public float GravityAngleDegrees => gravityAngleDegrees;

    /// <summary>How long the shift should last, in seconds (design-time hint).</summary>
    public float ShiftDurationSeconds => shiftDurationSeconds;

    /// <summary>
    /// Called when the player hits this obstacle.
    /// Currently just a hook; real behavior will be wired later.
    /// </summary>
    public override void OnPlayerCollision(SwingController controller)
    {
        base.OnPlayerCollision(controller);

        // NOTE:
        // BRANCH 3 does NOT change SwingController here yet.
        // A later branch will:
        // - Listen for this collision
        // - Rotate gravity/camera for ShiftDurationSeconds
        // using GravityAngleDegrees as the target.
    }

    void Awake()
    {
        if (shifterCollider == null)
            shifterCollider = GetComponent<Collider2D>();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (shiftDurationSeconds < 0f) shiftDurationSeconds = 0f;
        if (shifterCollider == null)
            shifterCollider = GetComponent<Collider2D>();
    }
#endif
}
