using UnityEngine;

/// <summary>
/// Quantum tunnel obstacle:
/// - Visually pulses to look like an energy tunnel.
/// - Only lethal if the player approaches with a disallowed trajectory.
/// - Allowed approach angles are defined in degrees, with a tolerance band.
/// 
/// In BRANCH 2 spec, Cycle 4 uses params:
///   allowedAngles: [45,135,225,315]
/// which we expose as serialized angles.
/// 
/// This does NOT teleport yet; it just gates lethal vs safe based on approach angle.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class QuantumTunnelObstacle : SwingObstacle
{
    [Header("Visuals")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Color baseColor = Color.yellow;
    [SerializeField] Color peakColor = new Color(1f, 0.4f, 0f); // orange-ish
    [SerializeField] float pulseSpeed = 2.5f;

    [Header("Angle Gating")]
    [Tooltip("Allowed approach angles in degrees (0–360).")]
    [SerializeField] float[] allowedAngles = { 45f, 135f, 225f, 315f };

    [Tooltip("Tolerance in degrees around each allowed angle.")]
    [SerializeField] float angleTolerance = 15f;

    [Header("Player (optional)")]
    [Tooltip("Optional: player rigidbody used to read approach velocity on collision.")]
    [SerializeField] Rigidbody2D playerBody;
    [Tooltip("Collider that represents the tunnel volume. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D tunnelCollider;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (tunnelCollider == null)
            tunnelCollider = GetComponent<Collider2D>();
    }

    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        // For Cycle 4+, default to [45,135,225,315] if not manually tweaked.
        if (currentCycle >= 4 && (allowedAngles == null || allowedAngles.Length == 0))
        {
            allowedAngles = new[] { 45f, 135f, 225f, 315f };
        }
    }

    void Update()
    {
        if (spriteRenderer == null || pulseSpeed <= 0f) return;

        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f; // 0–1
        spriteRenderer.color = Color.Lerp(baseColor, peakColor, t);
    }

    /// <summary>
    /// Lethality is controlled by approach angle:
    /// - If playerBody is assigned and its velocity angle is within any allowed band,
    ///   we treat this as a "valid tunnel entry" and do NOT kill.
    /// - Otherwise we fall back to base lethal behavior.
    /// </summary>
    public override bool ShouldKillOnContact(SwingController controller)
    {
        if (!IsActive) return false;

        // If no playerBody or no allowed angles defined, use base behavior.
        if (playerBody == null || allowedAngles == null || allowedAngles.Length == 0)
            return base.ShouldKillOnContact(controller);

        Vector2 v = playerBody.linearVelocity;
        if (v.sqrMagnitude < 0.0001f)
        {
            // No clear direction → treat as invalid entry (lethal).
            return base.ShouldKillOnContact(controller);
        }

        float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;

        float tol = Mathf.Abs(angleTolerance);

        for (int i = 0; i < allowedAngles.Length; i++)
        {
            float target = allowedAngles[i];
            // Normalize target.
            while (target < 0f) target += 360f;
            while (target >= 360f) target -= 360f;

            float diff = Mathf.DeltaAngle(angle, target); // signed shortest diff
            if (Mathf.Abs(diff) <= tol)
            {
                // Valid tunnel entry angle -> safe (non-lethal).
                return false;
            }
        }

        // Angle not in any allowed band -> lethal.
        return base.ShouldKillOnContact(controller);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (pulseSpeed < 0f) pulseSpeed = 0f;
        if (angleTolerance < 0f) angleTolerance = 0f;
        if (tunnelCollider == null)
            tunnelCollider = GetComponent<Collider2D>();
    }
#endif
}
