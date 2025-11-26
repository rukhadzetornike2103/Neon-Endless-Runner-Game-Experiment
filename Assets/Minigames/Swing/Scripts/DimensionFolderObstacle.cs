using UnityEngine;

/// <summary>
/// Advanced Swing obstacle (BRANCH 3).
/// Represents a "Dimension Folder":
/// - Conceptually brings distant anchors closer / warps space in a local area.
/// - For now this is a data carrier; the actual anchor-warp logic will be wired
///   later by systems that read these parameters.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class DimensionFolderObstacle : SwingObstacle
{
    [Header("Fold Settings")]
    [SerializeField, Tooltip("Radius around this obstacle where folding can occur.")]
    float foldRadius = 3f;

    [SerializeField, Tooltip("How strongly anchors are 'pulled closer' (1 = no change, 2 = half distance, etc.).")]
    float foldFactor = 1.5f;

    [SerializeField, Tooltip("How long (seconds) the folding effect should be considered active.")]
    float activeDurationSeconds = 3f;

    [Header("Collision")]
    [Tooltip("Collider that defines the fold volume. Auto-grabbed if left empty.")]
    [SerializeField] Collider2D foldCollider;

    /// <summary>Radius within which anchors can be affected.</summary>
    public float FoldRadius => foldRadius;

    /// <summary>Strength of folding. Higher = more space compression.</summary>
    public float FoldFactor => foldFactor;

    /// <summary>Design-time hint for how long the fold should matter.</summary>
    public float ActiveDurationSeconds => activeDurationSeconds;

    public override void OnPlayerCollision(SwingController controller)
    {
        base.OnPlayerCollision(controller);

        // NOTE:
        // BRANCH 3 does NOT directly move anchors here.
        // A later system (e.g. AnchorManager) will:
        // - Query nearby DimensionFolderObstacles
        // - Adjust anchor positions based on FoldRadius / FoldFactor
        // for ActiveDurationSeconds.
    }

    void Awake()
    {
        if (foldCollider == null)
            foldCollider = GetComponent<Collider2D>();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (foldRadius < 0f) foldRadius = 0f;
        if (foldFactor < 0f) foldFactor = 0f;
        if (activeDurationSeconds < 0f) activeDurationSeconds = 0f;
        if (foldCollider == null)
            foldCollider = GetComponent<Collider2D>();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, foldRadius);
    }
#endif
}
