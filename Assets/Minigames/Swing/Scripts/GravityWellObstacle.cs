using UnityEngine;

/// <summary>
/// Gravity well obstacle:
/// - Applies a localized pull toward its center when the player is within effectRadius.
/// - Strength is frame-rate independent and scales with distance (inverse-square-ish falloff).
/// - Still uses the base SwingObstacle collision for lethal-on-contact if the prefab is set that way.
///
/// NOTE:
/// - The gravitational influence is applied via an optional Rigidbody2D reference.
/// - Cycle systems can override baseStrength/effectRadius using CycleDefinition params later.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class GravityWellObstacle : SwingObstacle
{
    [Header("Well Settings")]
    [Tooltip("Radius within which the gravity well influences the player (world units).")]
    [SerializeField] float effectRadius = 2.0f;

    [Tooltip("Base gravitational strength in units/sec² (Cycle 3 spec: 3.0, Cycle 4: 4.5).")]
    [SerializeField] float baseStrength = 3.0f;

    [Header("Player (optional)")]
    [Tooltip("Optional: player rigidbody to pull. If null, well only exposes API for external callers.")]
    [SerializeField] Rigidbody2D playerBody;

    /// <summary>Public read-only accessors for other systems.</summary>
    public float EffectRadius => effectRadius;
    public float BaseStrength => baseStrength;

    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        // Simple cycle-based defaults; can be overridden explicitly later.
        // Cycle 3: 3.0, 2.0 radius; Cycle 4: 4.5, 2.5 radius (from spec).
        if (currentCycle == 3)
        {
            baseStrength = 3.0f;
            effectRadius = 2.0f;
        }
        else if (currentCycle >= 4)
        {
            baseStrength = 4.5f;
            effectRadius = 2.5f;
        }
    }

    /// <summary>
    /// Main per-frame logic hook.
    /// - Updates activation time via base implementation.
    /// - Optionally applies gravity to the player rigidbody if assigned.
    /// </summary>
    public override void UpdateObstacle(float deltaTime, Vector2 playerPosition)
    {
        base.UpdateObstacle(deltaTime, playerPosition);

        if (!IsActive) return;
        if (effectRadius <= 0f) return;

        // If we have a rigidbody reference, apply force directly.
        if (playerBody != null)
        {
            Vector2 pos = playerBody.position;
            Vector2 vel = playerBody.linearVelocity;
            ApplyGravity(ref vel, pos, deltaTime);
            playerBody.linearVelocity = vel;
        }
        // Otherwise, we still allow external systems to call ApplyGravity(...) themselves.
    }

    /// <summary>
    /// Applies gravitational influence to a velocity vector, given player position & deltaTime.
    /// This matches the spec: localized pull toward the well center, inverse-square-ish falloff.
    /// </summary>
    public void ApplyGravity(ref Vector2 playerVelocity, Vector2 playerPosition, float deltaTime)
    {
        Vector2 toWell = Position - playerPosition;
        float distance = toWell.magnitude;

        if (distance <= 0f || distance > effectRadius)
            return;

        // Normalize and compute falloff. We clamp to avoid division by zero and extreme spikes.
        float normalized = Mathf.Clamp(distance / effectRadius, 0.05f, 1f);
        // Inverse-square style falloff in [1, ~400] before we clamp:
        float falloff = 1f / (normalized * normalized);
        float strength = baseStrength * falloff * DifficultyMultiplier;

        Vector2 gravityForce = toWell.normalized * strength;
        playerVelocity += gravityForce * deltaTime;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (effectRadius < 0f) effectRadius = 0f;
        if (baseStrength < 0f) baseStrength = 0f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, effectRadius);
    }
#endif
}
