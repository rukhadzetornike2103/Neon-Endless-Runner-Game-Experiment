using UnityEngine;

/// <summary>
/// Main controller for the Swing minigame.
/// Handles run state, death, basic scoring, and talks to Rope + Input.
/// </summary>
[DisallowMultipleComponent]
public class SwingController : MonoBehaviour
{
    public enum RunState
    {
        WaitingToStart,
        Playing,
        Dead
    }

    [Header("Core References")]
    [SerializeField] Transform player;          // Player transform (icon/body)
    [SerializeField] RopePhysics rope;          // Rope + movement simulation
    [SerializeField] CameraFollow cameraFollow; // Simple follow camera
    [SerializeField] SwingObstacleAISystem obstacleAISystem;

    [Header("Cycle / Meta")]
    [SerializeField] Swing_CycleBootstrap cycleBootstrap; // Optional; used for die -> Cycle 1

    [Header("Gameplay Settings")]
    [SerializeField] float baseGravity = 10f;
    [SerializeField] float deathY = -20f;       // Fall threshold
    [SerializeField] float collisionRadius = 0.35f;
    [SerializeField] LayerMask obstacleMask;    // Set later for obstacles
    [SerializeField] Vector2 initialVelocity = new Vector2(5f, 0f);

    [Header("Debug")]
    [SerializeField] RunState state = RunState.WaitingToStart;
    [SerializeField] float runTime;             // Seconds survived
    [SerializeField] float maxForwardX;         // Farthest horizontal progress

    public RunState State => state;
    public float RunTime => runTime;
    public float MaxForwardX => maxForwardX;
    public int CurrentCycle => cycleBootstrap != null ? Mathf.Max(1, cycleBootstrap.CurrentCycle) : 1;

    bool isInitialized;

    void Start()
    {
        InitializeRun();
    }

    /// <summary>
    /// Called once when the scene starts or when we want to hard-reset.
    /// </summary>
    void InitializeRun()
    {
        if (player == null)
        {
            Debug.LogError("[SwingController] Player reference not set.");
            enabled = false;
            return;
        }

        if (rope == null)
        {
            Debug.LogError("[SwingController] RopePhysics reference not set.");
            enabled = false;
            return;
        }

        // Give rope its starting state
        rope.Configure(player, baseGravity);
        rope.ResetState(player.position, initialVelocity);

        // Hook camera
        if (cameraFollow != null)
        {
            cameraFollow.Target = player;
        }
        if (obstacleAISystem == null)
        {
            obstacleAISystem = FindObjectOfType<SwingObstacleAISystem>();
        }

        runTime = 0f;
        maxForwardX = player.position.x;
        state = RunState.Playing;
        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized) return;

        if (state == RunState.Playing)
        {
            runTime += Time.deltaTime;

            Vector3 pos = player.position;
            if (pos.x > maxForwardX) maxForwardX = pos.x;

            // Death: fell too low
            if (pos.y < deathY)
            {
                HandleDeath("Fell below deathY");
                return;
            }

            // Death: hit obstacle (Branch 2 will assign mask)
            if (obstacleMask.value != 0)
            {
                CheckObstacleCollision(pos);
            }
        }
    }

    void CheckObstacleCollision(Vector2 pos)
    {
        Collider2D hit = Physics2D.OverlapCircle(pos, collisionRadius, obstacleMask);
        if (hit == null) return;

        // Check if this collider belongs to a SwingObstacle.
        var obstacle = hit.GetComponent<SwingObstacle>();

        bool shouldKill = true;

        if (obstacle != null)
        {
            // Let the obstacle decide if this contact is lethal.
            shouldKill = obstacle.ShouldKillOnContact(this);
        }

        if (shouldKill)
        {
            HandleDeath("Hit obstacle: " + hit.name);
        }
    }

    void HandleDeath(string reason)
    {
        if (state == RunState.Dead) return;

        state = RunState.Dead;
        Debug.Log($"[SwingController] Player died: {reason}. RunTime={runTime:0.00}, X={maxForwardX:0.0}");

        // Inform the cycle bootstrap so it can obey "die -> back to Cycle 1".
        if (cycleBootstrap != null)
        {
            cycleBootstrap.ResetToCycle1();
        }

        // TODO: later branches will show UI, notify rotation system, etc.
        // For now, we simply freeze input by virtue of State == Dead.
    }

    /// <summary>
    /// Called by SwingInputHandler when the player begins holding the screen.
    /// </summary>
    public void OnHoldStarted()
    {
        if (state != RunState.Playing || rope == null) return;
        rope.TryAttachBestAnchor();
    }

    /// <summary>
    /// Called every frame while the player keeps holding.
    /// holdSeconds: how long the current hold has lasted.
    /// maxChargeSeconds: how long until we consider the rope "fully extended".
    /// </summary>
    public void OnHoldProgress(float holdSeconds, float maxChargeSeconds)
    {
        if (state != RunState.Playing || rope == null) return;

        float norm = Mathf.Clamp01(maxChargeSeconds > 0f
            ? holdSeconds / maxChargeSeconds
            : 1f);

        rope.UpdateRopeLengthFromHold(norm);
    }

    /// <summary>
    /// Called when the player releases their finger.
    /// </summary>
    public void OnHoldEnded()
    {
        if (state != RunState.Playing || rope == null) return;
        rope.Detach();
    }

    /// <summary>
    /// Hard reset for debug / future integration.
    /// </summary>
    public void RestartRun()
    {
        InitializeRun();
    }

    /// <summary>
    /// Branch 3: called by CycleManager to apply per-cycle movement + gravity.
    /// - playerSpeed: desired horizontal start speed (units/sec).
    /// - gravityStrength: gravity (m/s²) for RopePhysics.
    /// Does NOT restart the run; it updates gravity immediately and
    /// ensures the next restart uses the new speed and gravity.
    /// </summary>
    public void ApplyCycleParameters(float playerSpeed, float gravityStrength)
    {
        baseGravity = gravityStrength;

        // Update rope gravity immediately if we're already running.
        if (rope != null)
        {
            rope.SetGravity(gravityStrength);
        }

        // Treat playerSpeed as the base horizontal component for the run.
        initialVelocity = new Vector2(playerSpeed, initialVelocity.y);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (player == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(player.position, collisionRadius);
    }
#endif
}
