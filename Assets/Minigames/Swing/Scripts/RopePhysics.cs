using UnityEngine;

/// <summary>
/// Rope-based swing physics for the Swing minigame.
/// Implements:
/// - Pendulum-style angular motion (θ, ω)
/// - Rope length control with easeOutQuad + rate limits
/// - Centrifugal stretch + tension calculation
/// - Simple air drag (free flight)
/// - Smart anchor targeting with multi-factor scoring + prediction
/// </summary>
[DisallowMultipleComponent]
public class RopePhysics : MonoBehaviour
{
    [Header("Rope Length")]
    [SerializeField] float minRopeLength = 1f;
    [SerializeField] float maxRopeLength = 4f;
    [SerializeField] float ropeHoldTimeToMax = 1.5f; // conceptual (normalizedHold still 0..1)
    [SerializeField] float extendSpeed = 3f;          // units/sec
    [SerializeField] float retractSpeed = 6f;         // units/sec

    [Header("Anchor Search & Targeting")]
    [Tooltip("How far we look for candidate anchors when attaching.")]
    [SerializeField] float searchRadius = 7f;
    [SerializeField] float predictionTime = 0.3f;
    [SerializeField] LayerMask obstacleLayers;

    [Header("Physics")]
    [SerializeField] float gravity = 10f;
    [SerializeField, Range(0f, 0.2f)]
    float airFriction = 0.02f; // acts as scale on drag during free flight
    [SerializeField] float mass = 1f;

    [Header("Rope Elasticity / Tension")]
    [SerializeField] float springK = 150f;
    [SerializeField] float springDamping = 8f;
    [SerializeField] float breakTension = 25f;
    [SerializeField] float highTensionThreshold = 20f;
    [SerializeField] float lowTensionThreshold = 5f;
    [SerializeField] float angularDamping = 0.1f;

    [Header("Aerodynamics")]
    [SerializeField] float airDensity = 1.2f;
    [SerializeField] float dragCoefficient = 0.1f;
    [SerializeField] float playerRadius = 0.3f;

    [Header("Debug")]
    [SerializeField] bool drawRopeGizmo = true;

    Transform player;
    Vector2 velocity;
    AnchorPoint currentAnchor;

    // Rope state
    float baseRopeLength;        // L_rest
    float targetBaseRopeLength;  // desired L_rest from input
    float currentRopeLength;     // L_current after centrifugal stretch

    // Pendulum state
    // θ: angle from downward vertical (radians). θ=0 => straight down.
    float theta;
    float omega;                 // angular velocity (rad/s)

    float lastRopeLength;
    float currentTension;

    bool isAttached;
    float crossSectionArea;

    const float MaxSubstep = 0.00833f;
    const int MaxSubsteps = 4;

    public bool IsAttached => isAttached;
    public AnchorPoint CurrentAnchor => currentAnchor;
    public float CurrentRopeLength => currentRopeLength;
    public Vector2 Velocity => velocity;
    public float CurrentTension => currentTension;
    public float Gravity => gravity;

    void Awake()
    {
        RecalculateArea();
    }

    void OnValidate()
    {
        maxRopeLength = Mathf.Max(minRopeLength, maxRopeLength);
        RecalculateArea();
    }

    void RecalculateArea()
    {
        if (playerRadius <= 0f) playerRadius = 0.3f;
        crossSectionArea = Mathf.PI * playerRadius * playerRadius;
    }

    /// <summary>
    /// Called once from SwingController to wire references and baseline gravity.
    /// </summary>
    public void Configure(Transform playerTransform, float baseGravity)
    {
        player = playerTransform;
        gravity = baseGravity;
    }

    /// <summary>
    /// Called when a run starts or restarts.
    /// </summary>
    public void ResetState(Vector2 startPosition, Vector2 initialVelocity)
    {
        if (player == null)
        {
            Debug.LogError("[RopePhysics] Player not configured.");
            enabled = false;
            return;
        }

        player.position = startPosition;
        velocity = initialVelocity;

        currentAnchor = null;
        isAttached = false;

        baseRopeLength = minRopeLength;
        targetBaseRopeLength = minRopeLength;
        currentRopeLength = minRopeLength;
        lastRopeLength = minRopeLength;

        theta = 0f;
        omega = 0f;
        currentTension = 0f;
    }

    void FixedUpdate()
    {
        if (player == null) return;

        float dt = Time.fixedDeltaTime;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / MaxSubstep), 1, MaxSubsteps);
        float subDt = dt / steps;

        for (int i = 0; i < steps; i++)
        {
            SimulateStep(subDt);
        }
    }

    void SimulateStep(float dt)
    {
        if (!isAttached || currentAnchor == null)
        {
            SimulateFree(dt);
        }
        else
        {
            SimulateAttached(dt);
        }
    }

    void SimulateFree(float dt)
    {
        // Basic ballistic motion with drag
        velocity += Vector2.down * gravity * dt;
        ApplyAirDrag(dt);

        Vector2 pos = player.position;
        pos += velocity * dt;
        player.position = pos;

        // Rope is conceptually at rest length while detached
        currentRopeLength = baseRopeLength;
        currentTension = 0f;
    }

    void ApplyAirDrag(float dt)
    {
        if (airFriction <= 0f || mass <= 0f) return;

        float speed = velocity.magnitude;
        if (speed < 0.01f) return;

        float dragMagnitude =
            0.5f * airDensity * dragCoefficient * crossSectionArea * speed * speed * airFriction;

        Vector2 dragForce = -dragMagnitude * (velocity / speed);
        Vector2 dragAcc = dragForce / Mathf.Max(mass, 0.0001f);

        velocity += dragAcc * dt;
    }

    void SimulateAttached(float dt)
    {
        if (currentAnchor == null)
        {
            isAttached = false;
            return;
        }

        Vector2 anchorPos = currentAnchor.transform.position;

        // 1) Rate-limit base rope length toward target (player input)
        float diff = targetBaseRopeLength - baseRopeLength;
        float maxDelta = (diff > 0f ? extendSpeed : retractSpeed) * dt;
        float clamped = Mathf.Clamp(diff, -Mathf.Abs(maxDelta), Mathf.Abs(maxDelta));
        baseRopeLength = Mathf.Clamp(baseRopeLength + clamped, minRopeLength, maxRopeLength);

        // 2) Centrifugal stretch
        float vTheta = omega * baseRopeLength;
        float stretch = 0f;
        if (baseRopeLength > 0.001f && gravity > 0.001f)
        {
            stretch = 0.15f * baseRopeLength *
                      (vTheta * vTheta / (gravity * baseRopeLength + 0.0001f));
        }

        currentRopeLength = Mathf.Clamp(baseRopeLength + stretch, minRopeLength, maxRopeLength);

        // 3) Angular acceleration from gravity with simple damping
        float alpha = 0f;
        if (currentRopeLength > 0.001f)
        {
            alpha = -(gravity / currentRopeLength) * Mathf.Sin(theta);
        }

        alpha -= angularDamping * omega;

        // 4) Integrate angular motion
        omega += alpha * dt;
        theta += omega * dt;

        // 5) Compute new position relative to anchor
        Vector2 oldPos = player.position;

        Vector2 offset;
        offset.x = currentRopeLength * Mathf.Sin(theta);
        offset.y = -currentRopeLength * Mathf.Cos(theta);

        Vector2 newPos = anchorPos + offset;

        // 6) Derive velocity from displacement
        if (dt > 0f)
        {
            velocity = (newPos - oldPos) / dt;
        }

        player.position = newPos;

        // 7) Tension calculation and break check
        float lengthRate = dt > 0f ? (currentRopeLength - lastRopeLength) / dt : 0f;
        float cosTheta = Mathf.Cos(theta);
        float vTangential = omega * currentRopeLength;

        float tension = 0f;
        if (currentRopeLength > 0.001f)
        {
            tension =
                mass * (gravity * cosTheta + (vTangential * vTangential) / currentRopeLength) +
                springK * (currentRopeLength - baseRopeLength) +
                springDamping * lengthRate;
        }

        currentTension = tension;
        lastRopeLength = currentRopeLength;

        if (breakTension > 0f && tension > breakTension)
        {
            Detach();
        }
    }

    /// <summary>
    /// Called when the player begins a hold.
    /// Finds the best anchor and attaches if possible.
    /// </summary>
    public void TryAttachBestAnchor()
    {
        if (player == null) return;

        AnchorPoint[] anchors = FindObjectsOfType<AnchorPoint>();
        if (anchors == null || anchors.Length == 0) return;

        Vector2 playerPos = player.position;
        Vector2 vel = velocity;
        float speed = vel.magnitude;
        Vector2 forward = speed > 0.01f ? vel / speed : Vector2.right;

        // Simple gravity-only prediction
        Vector2 approxAccel = Vector2.down * gravity;
        float tPredict = Mathf.Max(0f, predictionTime);
        float t2 = tPredict * tPredict;
        Vector2 futurePos = playerPos + vel * tPredict + 0.5f * approxAccel * t2;

        float bestScore = float.NegativeInfinity;
        AnchorPoint best = null;

        foreach (var anchor in anchors)
        {
            if (anchor == null) continue;

            Vector2 anchorPos = anchor.transform.position;

            // Distance gating from current position (for sanity/perf)
            Vector2 toAnchorNow = anchorPos - playerPos;
            float distNow = toAnchorNow.magnitude;
            if (distNow > searchRadius) continue;

            float attachRadius = anchor.AttachRadius;
            if (attachRadius > 0f && distNow > attachRadius) continue;

            // Use predicted future position for scoring geometry
            Vector2 toAnchor = anchorPos - futurePos;
            float dist = toAnchor.magnitude;
            if (dist < 0.001f) continue;

            Vector2 dir = toAnchor / dist;

            // Momentum alignment score: map [-1,1] to [0,1]
            float scoreMomentum = 0.5f;
            if (speed > 0.1f)
            {
                float dot = Vector2.Dot(forward, dir);
                if (dot < -0.5f) continue; // strongly behind us
                scoreMomentum = 0.5f * (dot + 1f);
            }

            // Distance score: peak around 2.75 units, range ~[2.0, 3.5]
            float scoreDistance =
                1f - Mathf.Clamp01(Mathf.Abs(dist - 2.75f) / 1.75f);

            // Angular position score: prefer within ±60°
            float angleDeg = speed > 0.1f ? Vector2.Angle(forward, dir) : 0f;
            float scoreAngle = angleDeg <= 60f ? 1f - (angleDeg / 60f) : 0f;

            // Anchor type multiplier placeholder (1.0 for now; plug in when AnchorPoint exposes type)
            float typeMultiplier = 1f;

            // Obstacle avoidance penalty via raycast
            float obstacleScore = 1f;
            if (obstacleLayers.value != 0)
            {
                Vector2 rayDir = toAnchorNow.sqrMagnitude > 0.0001f
                    ? toAnchorNow.normalized
                    : dir;

                RaycastHit2D hit = Physics2D.Raycast(playerPos, rayDir, distNow, obstacleLayers);
                if (hit.collider != null)
                {
                    float tHit = hit.distance / Mathf.Max(distNow, 0.0001f);
                    obstacleScore = tHit < 0.9f ? 0f : 0.5f;
                }
            }

            float weightedBase =
                0.35f * scoreMomentum +
                0.25f * scoreDistance +
                0.20f * scoreAngle +
                0.20f * typeMultiplier;

            float totalScore = weightedBase * obstacleScore + anchor.PriorityWeight;

            if (totalScore > bestScore)
            {
                bestScore = totalScore;
                best = anchor;
            }
        }

        if (best != null)
        {
            Attach(best);
        }
    }

    void Attach(AnchorPoint anchor)
    {
        currentAnchor = anchor;
        isAttached = true;

        Vector2 anchorPos = currentAnchor.transform.position;
        Vector2 rel = (Vector2)player.position - anchorPos;

        if (rel.sqrMagnitude < 0.0001f)
        {
            rel = Vector2.down * minRopeLength;
        }

        float r = Mathf.Clamp(rel.magnitude, minRopeLength, maxRopeLength);

        currentRopeLength = r;
        baseRopeLength = r;
        targetBaseRopeLength = r;
        lastRopeLength = r;

        // Angle from downward vertical; θ=0 when player is directly below anchor
        theta = Mathf.Atan2(rel.x, -rel.y);

        // Decompose velocity into radial/tangential; discard radial for taut rope
        Vector2 radialDir = rel.normalized;
        Vector2 tangentDir = new Vector2(-radialDir.y, radialDir.x);

        float v_r = Vector2.Dot(velocity, radialDir);
        float v_t = Vector2.Dot(velocity, tangentDir);

        v_r = 0f;
        velocity = v_t * tangentDir;

        omega = r > 0.001f ? v_t / r : 0f;
    }

    /// <summary>
    /// Called while the player keeps holding.
    /// normalizedHold is 0..1 and maps to min→max rope length via easeOutQuad.
    /// </summary>
    public void UpdateRopeLengthFromHold(float normalizedHold)
    {
        normalizedHold = Mathf.Clamp01(normalizedHold);

        // easeOutQuad(x) = x * (2 - x)
        float eased = normalizedHold * (2f - normalizedHold);
        float target = Mathf.Lerp(minRopeLength, maxRopeLength, eased);

        targetBaseRopeLength = target;
    }

    /// <summary>
    /// Called on release; we just drop the anchor and keep velocity.
    /// </summary>
    public void Detach()
    {
        isAttached = false;
        currentAnchor = null;
    }

    /// <summary>
    /// Branch 3: allow external systems (CycleManager) to change gravity at runtime.
    /// </summary>
    public void SetGravity(float newGravity)
    {
        gravity = newGravity;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!drawRopeGizmo) return;
        if (player == null || !isAttached || currentAnchor == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(player.position, currentAnchor.transform.position);
    }
#endif
}
