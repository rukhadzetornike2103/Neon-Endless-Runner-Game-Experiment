using UnityEngine;

/// <summary>
/// Boots and drives Swing's difficulty cycles.
/// - Asks CycleManager to apply the correct cycle (1–8 for now).
/// - Optionally advances cycles automatically after a survival time.
/// - Provides hooks to advance/reset cycles from other systems.
/// 
/// Attach this to SwingRoot in the Swing scene.
/// </summary>
[DisallowMultipleComponent]
public class Swing_CycleBootstrap : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] CycleManager cycleManager;
    [SerializeField] SwingController controller;

    [Header("Progression Mode")]
    [Tooltip("If true, cycle advances after SurviveSecondsPerCycle while the run is alive.")]
    [SerializeField] bool useTimeBasedProgression = false;

    [Tooltip("Survival time required to trigger a cycle advance (seconds).")]
    [SerializeField] float surviveSecondsPerCycle = 60f;

    [Header("Transition Phases (spec)")]
    [SerializeField] float preparationDuration = 2f;   // stop spawning, show UI
    [SerializeField] float transitionDuration = 1.5f;  // fade out / apply new params
    [SerializeField] float startupDuration = 1f;       // safe start before full chaos

    enum BootstrapState
    {
        Running,       // normal gameplay in current cycle
        Preparation,   // finishing current patterns, no new spawns
        Transition,    // params switching, visual FX
        Startup        // brief grace window before full spawn density
    }

    int currentCycle = 1;
    float cycleTimer;           // time spent in current cycle while Running
    float stateTimer;           // time spent in current state
    BootstrapState state = BootstrapState.Running;

    void Start()
    {
        if (cycleManager == null)
        {
            Debug.LogError("[Swing_CycleBootstrap] Missing CycleManager reference.");
            enabled = false;
            return;
        }

        if (controller == null)
        {
            Debug.LogWarning("[Swing_CycleBootstrap] SwingController not assigned. " +
                             "Time-based progression will still work, but external hooks are recommended.");
        }

        // Sync to whatever CycleManager thinks is current, defaulting to 1.
        currentCycle = Mathf.Max(1, cycleManager.CurrentCycle);
        ApplyCurrentCycle();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        stateTimer += dt;

        switch (state)
        {
            case BootstrapState.Running:
                UpdateRunning(dt);
                break;

            case BootstrapState.Preparation:
                if (stateTimer >= preparationDuration)
                    BeginTransition();
                break;

            case BootstrapState.Transition:
                if (stateTimer >= transitionDuration)
                    BeginStartup();
                break;

            case BootstrapState.Startup:
                if (stateTimer >= startupDuration)
                    BeginRunning();
                break;
        }
    }

    void UpdateRunning(float dt)
    {
        cycleTimer += dt;

        if (useTimeBasedProgression && cycleTimer >= surviveSecondsPerCycle)
        {
            BeginPreparation();
        }
    }

    void BeginPreparation()
    {
        state = BootstrapState.Preparation;
        stateTimer = 0f;

        // Here another branch can:
        // - Ask ObstacleSpawner to stop new spawns.
        // - Trigger "Cycle Complete" UI, slow motion, etc.
    }

    void BeginTransition()
    {
        // Advance cycle index (1–8 for now).
        currentCycle++;
        if (currentCycle > 8)
            currentCycle = 8; // clamp for Branch 3

        // Apply new cycle parameters + layout.
        ApplyCurrentCycle();

        state = BootstrapState.Transition;
        stateTimer = 0f;
    }

    void BeginStartup()
    {
        state = BootstrapState.Startup;
        stateTimer = 0f;

        // Safe window after transition; controller can reset player position,
        // fade in, etc. in another branch if needed.
    }

    void BeginRunning()
    {
        state = BootstrapState.Running;
        stateTimer = 0f;
        cycleTimer = 0f;
    }

    void ApplyCurrentCycle()
    {
        cycleManager.ApplyCycle(currentCycle);
    }

    public int CurrentCycle => currentCycle;

    // -------- External hooks for other systems --------

    /// <summary>
    /// Called by run management when the player dies.
    /// Resets back to Cycle 1 as per design ("die → back to Cycle 1").
    /// </summary>
    public void ResetToCycle1()
    {
        currentCycle = 1;
        ApplyCurrentCycle();
        state = BootstrapState.Running;
        stateTimer = 0f;
        cycleTimer = 0f;
    }

    /// <summary>
    /// Manual trigger to advance to the next cycle (e.g., score-based or mixed conditions).
    /// Other systems can call this when their own criteria are met.
    /// </summary>
    public void AdvanceCycleExternal()
    {
        if (state != BootstrapState.Running)
            return;

        BeginPreparation();
    }
}
