using UnityEngine;

/// <summary>
/// Predictive 2D follow camera for the Swing minigame.
/// - Predicts player trajectory using velocity + acceleration
/// - Enforces a lead distance and limits lag
/// - Optionally adjusts zoom based on rope length
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Transform target;
    [SerializeField] RopePhysics ropePhysics;   // optional, for velocity + rope length

    [Header("Base Offset")]
    [SerializeField] Vector3 baseOffset = new Vector3(0f, 0f, -10f);

    [Header("Predictive Settings")]
    [Tooltip("Weight for velocity term in prediction (p + v * velFactor).")]
    [SerializeField] float velocityFactor = 0.5f;
    [Tooltip("Weight for acceleration term in prediction (p + ... + a * accelFactor).")]
    [SerializeField] float accelerationFactor = 0.125f;

    [Header("Lead / Lag")]
    [Tooltip("Minimum forward lead distance relative to player along X.")]
    [SerializeField] float minLeadDistance = 2.0f;
    [Tooltip("Maximum allowed lag distance behind the player along X.")]
    [SerializeField] float maxLagDistance = 1.5f;

    [Header("Smoothing")]
    [SerializeField, Range(0f, 20f)] float followSpeed = 8f;

    [Header("Dynamic Zoom")]
    [SerializeField] bool enableDynamicZoom = true;
    [SerializeField] float baseOrthoSize = 5f;
    [SerializeField] float zoomLerpSpeed = 6f;

    Camera cam;
    Vector2 lastTargetPos;
    Vector2 lastVelocity;
    bool hasHistory;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    public RopePhysics Rope
    {
        get => ropePhysics;
        set => ropePhysics = value;
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            // Hard snap if time delta is invalid
            Vector3 snap = target.position + baseOffset;
            snap.z = baseOffset.z;
            transform.position = snap;
            return;
        }

        Vector2 currentPos2D = target.position;

        // Determine velocity
        Vector2 velocity2D;
        if (ropePhysics != null)
        {
            velocity2D = ropePhysics.Velocity;
        }
        else if (hasHistory)
        {
            velocity2D = (currentPos2D - lastTargetPos) / dt;
        }
        else
        {
            velocity2D = Vector2.zero;
        }

        // Determine acceleration
        Vector2 acceleration2D;
        if (hasHistory)
        {
            acceleration2D = (velocity2D - lastVelocity) / dt;
        }
        else
        {
            acceleration2D = Vector2.zero;
        }

        // Predictive camera target: p + v * 0.5 + a * 0.125
        Vector2 predictedPos2D =
            currentPos2D +
            velocity2D * velocityFactor +
            acceleration2D * accelerationFactor;

        Vector3 desired = new Vector3(predictedPos2D.x, predictedPos2D.y, 0f);
        desired += new Vector3(baseOffset.x, baseOffset.y, baseOffset.z);

        // Enforce lead / lag on X axis relative to player
        float vx = velocity2D.x;
        float dx = desired.x - currentPos2D.x;

        if (Mathf.Abs(vx) > 0.01f)
        {
            float sign = Mathf.Sign(vx);
            float desiredLead = minLeadDistance * sign;

            if (sign > 0f)
            {
                if (dx < desiredLead)
                    desired.x = currentPos2D.x + desiredLead;

                if (dx < -maxLagDistance)
                    desired.x = currentPos2D.x - maxLagDistance;
            }
            else
            {
                if (dx > desiredLead)
                    desired.x = currentPos2D.x + desiredLead;

                if (dx > maxLagDistance)
                    desired.x = currentPos2D.x + maxLagDistance;
            }
        }

        // Smooth follow towards desired position
        Vector3 current = transform.position;
        float t = 1f - Mathf.Exp(-followSpeed * dt);
        transform.position = Vector3.Lerp(current, desired, t);

        // Dynamic zoom based on rope length (if available)
        if (enableDynamicZoom && cam != null)
        {
            float length = ropePhysics != null ? ropePhysics.CurrentRopeLength : 1f;
            float normalized = Mathf.Clamp01((length - 1f) / 3f); // 1..4 → 0..1
            float targetSize = baseOrthoSize * (1f + 0.2f * normalized);
            float zt = 1f - Mathf.Exp(-zoomLerpSpeed * dt);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, zt);
        }

        lastTargetPos = currentPos2D;
        lastVelocity = velocity2D;
        hasHistory = true;
    }
}
