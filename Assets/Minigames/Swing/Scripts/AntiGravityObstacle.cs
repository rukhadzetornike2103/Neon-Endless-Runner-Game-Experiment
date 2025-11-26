using UnityEngine;

/// <summary>
/// Anti-gravity obstacle:
/// - Applies a localized push away from its center when the player is within effectRadius.
/// - Same math as GravityWellObstacle but with reversed force direction.
/// - Cycle systems can override strength/radius based on CycleDefinition params.
///
/// NOTE:
/// - If playerBody is assigned, this component will push the player directly.
/// - Otherwise, external systems can call ApplyAntiGravity(...) with their own velocity.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class AntiGravityObstacle : SwingObstacle
{
    [Header("Field Settings")]
    [Tooltip("Radius within which the anti-gravity field influences the player (world units).")]
    [SerializeField] float effectRadius = 2.0f;

    [Tooltip("Base repulsion strength in units/sec² (Cycle 3 spec: 2.5, Cycle 4: 3.5).")]
    [SerializeField] float baseStrength = 2.5f;

    [Header("Player (optional)")]
    [Tooltip("Optional: player rigidbody to push. If null, field is only used via external calls.")]
    [SerializeField] Rigidbody2D playerBody;

    public float EffectRadius => effectRadius;
    public float BaseStrength => baseStrength;

    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        // Cycle-based defaults from spec:
        // Cycle 3: strength 2.5, radius 1.8
        // Cycle 4+: strength 3.5, radius 2.2
        if (currentCycle == 3)
        {
            baseStrength = 2.5f;
            effectRadius = 1.8f;
        }
        else if (currentCycle >= 4)
        {
            baseStrength = 3.5f;
            effectRadius = 2.2f;
        }
    }

    public override void UpdateObstacle(float deltaTime, Vector2 playerPosition)
    {
        base.UpdateObstacle(deltaTime, playerPosition);

        if (!IsActive) return;
        if (effectRadius <= 0f) return;

        if (playerBody != null)
        {
            Vector2 pos = playerBody.position;
            Vector2 vel = playerBody.linearVelocity;
            ApplyAntiGravity(ref vel, pos, deltaTime);
            playerBody.linearVelocity = vel;
        }
        // Otherwise, higher-level systems may call ApplyAntiGravity externally.
    }

    /// <summary>
    /// Applies anti-gravity influence to a velocity vector (push away from center).
    /// </summary>
    public void ApplyAntiGravity(ref Vector2 playerVelocity, Vector2 playerPosition, float deltaTime)
    {
        Vector2 fromField = playerPosition - Position;
        float distance = fromField.magnitude;

        if (distance <= 0f || distance > effectRadius)
            return;

        float normalized = Mathf.Clamp(distance / effectRadius, 0.05f, 1f);
        float falloff = 1f / (normalized * normalized); // inverse-square style
        float strength = baseStrength * falloff * DifficultyMultiplier;

        Vector2 repulsion = fromField.normalized * strength;
        playerVelocity += repulsion * deltaTime;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (effectRadius < 0f) effectRadius = 0f;
        if (baseStrength < 0f) baseStrength = 0f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, effectRadius);
    }
#endif
}
