using UnityEngine;

/// <summary>
/// Represents a single anchor the rope can attach to.
/// Different types change how the rope behaves.
/// </summary>
[DisallowMultipleComponent]
public class AnchorPoint : MonoBehaviour
{
    public enum AnchorType
    {
        Standard,
        Charged,
        Chain,
        Momentum
    }

    [Header("Type")]
    [SerializeField] AnchorType type = AnchorType.Standard;

    [Header("Attachment Settings")]
    [Tooltip("Max distance at which this anchor can be grabbed.")]
    [SerializeField] float attachRadius = 5f;

    [Tooltip("For Charged anchors: how long player must hold before it activates.")]
    [SerializeField] float chargeTime = 0.5f;

    [Tooltip("Priority bias for smart targeting. Higher = more attractive.")]
    [SerializeField, Range(0f, 5f)] float priorityWeight = 1f;

    [Header("Chain Settings (optional)")]
    [Tooltip("Next anchor in a chain sequence (for Chain type).")]
    [SerializeField] AnchorPoint nextInChain;

    public AnchorType Type => type;
    public float AttachRadius => attachRadius;
    public float ChargeTime => chargeTime;
    public float PriorityWeight => priorityWeight;
    public AnchorPoint NextInChain => nextInChain;

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, attachRadius);

        // Small icon by type
        Vector3 p = transform.position;
        float s = 0.15f;

        switch (type)
        {
            case AnchorType.Standard:
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(p, s);
                break;

            case AnchorType.Charged:
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(p, Vector3.one * s);
                break;

            case AnchorType.Chain:
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireCube(p, new Vector3(s * 1.5f, s * 0.75f, s));
                if (nextInChain != null)
                    Gizmos.DrawLine(p, nextInChain.transform.position);
                break;

            case AnchorType.Momentum:
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(p, s * 1.4f);
                break;
        }
    }
#endif
}
