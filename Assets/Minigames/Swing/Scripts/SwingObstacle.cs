using UnityEngine;

/// <summary>
/// Base class for all Swing obstacles.
/// - Lives on the same GameObject as the Collider2D that SwingController hits.
/// - Provides shared data + behavior for MirrorWalls, TimeGates, etc.
/// - Designed to match the BRANCH 2 deep spec while staying backward compatible.
/// </summary>
[DisallowMultipleComponent]
public class SwingObstacle : MonoBehaviour
{
    public enum ObstacleKind
    {
        Unknown = 0,
        BasicGate,
        MirrorWall,
        TimeGate,
        EchoPlayer,
        GravityWell,
        AntiGravity,
        SuperpositionWall,
        QuantumTunnel,

        // BRANCH 3 / advanced obstacle types
        PerspectiveShifter,
        DimensionFolder,
        MindReader,
        EmotionReactor,
        LivingObstacle
    }

    [Header("Core")]
    [SerializeField] ObstacleKind kind = ObstacleKind.Unknown;
    [SerializeField] bool lethalOnContact = true;

    [Header("Runtime State")]
    [SerializeField] Vector2 position;
    [SerializeField] float collisionRadius = 0.5f;
    [SerializeField] bool isActive = true;
    [SerializeField] float activationTime = 0f;
    [SerializeField] float difficultyMultiplier = 1f;

    /// <summary>Enum accessor other systems (spawner, cycle manager) can read.</summary>
    public ObstacleKind Kind => kind;

    /// <summary>World-space center used by manual collision checks.</summary>
    public Vector2 Position => position;

    /// <summary>Radius used for simple circle-based collision tests.</summary>
    public float CollisionRadius => collisionRadius;

    /// <summary>True if this obstacle should currently be considered in logic.</summary>
    public bool IsActive => isActive;

    /// <summary>Seconds since this obstacle became active.</summary>
    public float ActivationTime => activationTime;

    /// <summary>Difficulty scaling factor derived from cycle number.</summary>
    public float DifficultyMultiplier => difficultyMultiplier;

    /// <summary>
    /// Optional hook: called when the player collides with this obstacle.
    /// By default we just say whether this should kill the player.
    /// Derived classes can override to implement special logic.
    /// </summary>
    public virtual bool ShouldKillOnContact(SwingController controller)
        => lethalOnContact && isActive;

    /// <summary>
    /// Called by collision system when the player actually hits this obstacle.
    /// Default implementation just consults ShouldKillOnContact; concrete
    /// obstacles are free to override and add custom behavior.
    /// </summary>
    public virtual void OnPlayerCollision(SwingController controller)
    {
        // Default: logic lives in SwingController using ShouldKillOnContact.
        // This method exists to satisfy the spec and for future expansion.
    }

    /// <summary>
    /// Initialize this obstacle with a spawn position and cycle number.
    /// Cycle-specific subclasses can override and apply more detailed params.
    /// </summary>
    public virtual void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        transform.position = spawnPosition;
        position = spawnPosition;
        activationTime = 0f;
        isActive = true;
        difficultyMultiplier = Mathf.Max(0.01f, difficulty);
    }

    /// <summary>
    /// Per-frame logical update used by the obstacle system.
    /// NOTE: This is NOT Unity's MonoBehaviour.Update; external systems
    /// should call this with their own deltaTime and player position.
    /// </summary>
    public virtual void UpdateObstacle(float deltaTime, Vector2 playerPosition)
    {
        if (!isActive) return;

        activationTime += deltaTime;
        position = transform.position;
    }

    /// <summary>
    /// Manual collision test using a simple circle-vs-circle check.
    /// External systems can use this in addition to or instead of physics.
    /// </summary>
    public virtual bool CheckCollision(Vector2 playerPosition, float playerRadius)
    {
        if (!isActive) return false;

        Vector2 toPlayer = playerPosition - position;
        float combined = playerRadius + collisionRadius;
        return toPlayer.sqrMagnitude <= combined * combined;
    }

    /// <summary>
    /// Simple container for visual-state info, for VFX/UI systems.
    /// Can be extended or overridden by subclasses.
    /// </summary>
    public struct ObstacleVisualState
    {
        public bool isActive;
        public float activationTime;
        public float intensity;
    }

    /// <summary>
    /// Returns current visual representation data for this obstacle.
    /// Default implementation exposes basic timing + on/off state.
    /// </summary>
    public virtual ObstacleVisualState GetVisualState()
    {
        return new ObstacleVisualState
        {
            isActive = isActive,
            activationTime = activationTime,
            intensity = isActive ? 1f : 0f
        };
    }

    /// <summary>Enable/disable obstacle logic without disabling the GameObject.</summary>
    public virtual void SetActiveState(bool active)
    {
        if (isActive == active) return;

        isActive = active;
        if (!isActive)
            activationTime = 0f;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // Sync position field with transform for clarity in inspector.
        position = transform.position;

        if (collisionRadius < 0f)
            collisionRadius = 0f;

        // Small safety to ensure there is some collider when used as an obstacle.
        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            Debug.LogWarning($"[SwingObstacle] {name} has no Collider2D. It will never be hit.");
        }
    }
#endif
}
