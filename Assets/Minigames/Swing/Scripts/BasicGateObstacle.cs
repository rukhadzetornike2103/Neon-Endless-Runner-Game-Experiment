using UnityEngine;

/// <summary>
/// Simple static gate obstacle used in early cycles.
/// Kills on contact, no special behavior.
/// Attach a Collider2D (BoxCollider2D is typical) on the same GameObject.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class BasicGateObstacle : SwingObstacle
{
    Collider2D cachedCollider;

    void Awake()
    {
        cachedCollider = GetComponent<Collider2D>();

        if (cachedCollider == null)
        {
            Debug.LogWarning($"[BasicGateObstacle] {name} is missing a Collider2D and will be non-lethal/passable.");
        }
    }

    void OnValidate()
    {
        cachedCollider = GetComponent<Collider2D>();
    }
}
