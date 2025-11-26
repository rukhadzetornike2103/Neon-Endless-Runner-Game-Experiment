using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Echo player obstacle:
/// - Sits in space as a detector.
/// - When the player enters its radius, it records their movement for up to recordDuration seconds.
/// - Then it replays that movement as a lethal ghost with a fixed delay (echoDelay).
/// - Collision with the ghost is lethal via base.ShouldKillOnContact().
///
/// Visuals:
/// - Use this object's transform or assign ghostRoot for separate visuals.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class EchoPlayerObstacle : SwingObstacle
{
    [Header("Player Reference")]
    [Tooltip("Player transform used for recording movement.")]
    [SerializeField] Transform playerTransform;

    [Header("Echo Settings")]
    [Tooltip("Radius around the spawner within which recording is triggered.")]
    [SerializeField] float detectionRadius = 2.0f;

    [Tooltip("Maximum time to record the player's movement (seconds).")]
    [SerializeField] float recordDuration = 5.0f;

    [Tooltip("Delay between recorded motion and playback (seconds).")]
    [SerializeField] float echoDelay = 1.5f;

    [Tooltip("Total lifetime of the echo ghost after playback starts (seconds).")]
    [SerializeField] float echoLifetime = 7.5f;

    [Header("Sampling")]
    [Tooltip("Time step between recorded samples (seconds).")]
    [SerializeField] float sampleInterval = 0.05f;

    [Header("Visuals (optional)")]
    [Tooltip("Optional separate transform for the echo ghost visuals. If null, uses this transform.")]
    [SerializeField] Transform ghostRoot;

    struct RecordedFrame
    {
        public float time;       // seconds since recording began
        public Vector2 position;
        public Vector2 velocity;
    }

    readonly List<RecordedFrame> frames = new();

    bool isRecording;
    bool isPlaying;

    float localTime;          // local timeline since first activation
    float recordTimer;        // for sampleInterval
    float recordingTime;      // how long we've been recording
    float playbackTime;       // how long we've been playing back

    Vector2 lastPlayerPos;
    bool hasLastPlayerPos;

    Transform GhostTransform => ghostRoot != null ? ghostRoot : transform;

    public override void Initialize(Vector2 spawnPosition, int currentCycle, float difficulty = 1f)
    {
        base.Initialize(spawnPosition, currentCycle, difficulty);

        frames.Clear();
        isRecording = false;
        isPlaying = false;

        localTime = 0f;
        recordTimer = 0f;
        recordingTime = 0f;
        playbackTime = 0f;

        hasLastPlayerPos = false;

        // Ensure ghost starts at spawner position.
        GhostTransform.position = spawnPosition;
        GhostTransform.gameObject.SetActive(true);
    }

    void Update()
    {
        if (!IsActive) return;

        // Derive player position; if missing, we can't do much.
        Vector2 playerPos = playerTransform != null
            ? (Vector2)playerTransform.position
            : GhostTransform.position;

        base.UpdateObstacle(Time.deltaTime, playerPos);

        float dt = Time.deltaTime;
        localTime += dt;

        // Phase 1: trigger & record
        if (!isRecording && !isPlaying)
        {
            TryStartRecording(playerPos);
        }

        if (isRecording)
        {
            UpdateRecording(dt, playerPos);
        }

        // Phase 2: playback
        if (isPlaying)
        {
            UpdatePlayback(dt);
        }
    }

    void TryStartRecording(Vector2 playerPos)
    {
        Vector2 toPlayer = playerPos - Position;
        float sqDist = toPlayer.sqrMagnitude;
        float triggerSq = detectionRadius * detectionRadius;

        if (sqDist <= triggerSq)
        {
            isRecording = true;
            recordingTime = 0f;
            recordTimer = 0f;
            frames.Clear();
            hasLastPlayerPos = false;
        }
    }

    void UpdateRecording(float dt, Vector2 playerPos)
    {
        recordingTime += dt;
        recordTimer += dt;

        if (!hasLastPlayerPos)
        {
            lastPlayerPos = playerPos;
            hasLastPlayerPos = true;
        }

        while (recordTimer >= sampleInterval)
        {
            recordTimer -= sampleInterval;
            Vector2 velocity = (playerPos - lastPlayerPos) / sampleInterval;

            frames.Add(new RecordedFrame
            {
                time = recordingTime,
                position = playerPos,
                velocity = velocity
            });

            lastPlayerPos = playerPos;
        }

        // Stop recording after max duration, then begin playback.
        if (recordingTime >= recordDuration)
        {
            isRecording = false;
            StartPlayback();
        }
    }

    void StartPlayback()
    {
        if (frames.Count == 0)
        {
            // Nothing to play, just deactivate ghost.
            GhostTransform.gameObject.SetActive(false);
            isPlaying = false;
            return;
        }

        isPlaying = true;
        playbackTime = 0f;
    }

    void UpdatePlayback(float dt)
    {
        playbackTime += dt;

        // Echo lifetime guard.
        if (playbackTime >= echoLifetime)
        {
            GhostTransform.gameObject.SetActive(false);
            isPlaying = false;
            return;
        }

        // Compute which recorded time we want to sample, applying delay.
        float targetTime = playbackTime + echoDelay;

        // Clamp to recorded range.
        if (frames.Count == 0 || targetTime <= 0f)
        {
            // No valid data yet; keep ghost parked.
            return;
        }

        if (targetTime >= frames[frames.Count - 1].time)
        {
            // Past the end of the recording: clamp to last frame.
            var last = frames[frames.Count - 1];
            GhostTransform.position = last.position;
            return;
        }

        // Find the segment that spans targetTime.
        for (int i = 0; i < frames.Count - 1; i++)
        {
            var a = frames[i];
            var b = frames[i + 1];

            if (targetTime >= a.time && targetTime <= b.time)
            {
                float t = Mathf.InverseLerp(a.time, b.time, targetTime);
                Vector2 pos = Vector2.Lerp(a.position, b.position, t);
                GhostTransform.position = pos;
                return;
            }
        }
    }

    public override bool ShouldKillOnContact(SwingController controller)
    {
        // Echo is lethal whenever it has a visible ghost and is active.
        return IsActive;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (detectionRadius < 0f) detectionRadius = 0f;
        if (recordDuration < 0.1f) recordDuration = 0.1f;
        if (echoDelay < 0f) echoDelay = 0f;
        if (echoLifetime < 0.1f) echoLifetime = 0.1f;
        if (sampleInterval < 0.01f) sampleInterval = 0.01f;
    }
#endif
}
