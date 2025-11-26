using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Collects recent player input patterns (tap/hold) to classify play style.
/// - Tracks hold start/end events within a rolling time window.
/// - Exposes frequency, duty cycle, and a simple Calm/Neutral/Aggressive enum.
/// </summary>
[DisallowMultipleComponent]
public class PlayerPatternAnalyzer : MonoBehaviour
{
    public enum PlayStyle
    {
        Calm,
        Neutral,
        Aggressive
    }

    [Header("Window")]
    [Tooltip("Seconds of recent input to consider when computing metrics.")]
    [SerializeField] float windowSeconds = 4f;

    [Header("Style Thresholds")]
    [Tooltip("Tap/hold events per second at or below this are considered Calm.")]
    [SerializeField] float calmThreshold = 0.7f;

    [Tooltip("Tap/hold events per second at or above this are considered Aggressive.")]
    [SerializeField] float aggressiveThreshold = 1.4f;

    struct HoldSample
    {
        public float start;
        public float end;
        public bool ended;
    }

    readonly List<HoldSample> holds = new();

    public float CurrentTapFrequency { get; private set; }
    public float CurrentHoldDutyCycle { get; private set; }
    public PlayStyle CurrentPlayStyle { get; private set; } = PlayStyle.Neutral;

    void Update()
    {
        Recompute(Time.time);
    }

    public void OnHoldStarted()
    {
        float now = Time.time;
        holds.Add(new HoldSample { start = now, end = now, ended = false });
        Recompute(now);
    }

    public void OnHoldEnded(float holdDurationSeconds = 0f)
    {
        float now = Time.time;

        for (int i = holds.Count - 1; i >= 0; i--)
        {
            if (!holds[i].ended)
            {
                HoldSample sample = holds[i];
                sample.end = now;
                sample.ended = true;
                holds[i] = sample;
                break;
            }
        }

        Recompute(now);
    }

    void Recompute(float now)
    {
        float window = Mathf.Max(0.0001f, windowSeconds);
        float windowStart = now - window;

        // Prune fully out-of-window samples.
        for (int i = holds.Count - 1; i >= 0; i--)
        {
            if (holds[i].ended && holds[i].end < windowStart)
            {
                holds.RemoveAt(i);
            }
        }

        int tapCount = 0;
        float heldTime = 0f;

        for (int i = 0; i < holds.Count; i++)
        {
            HoldSample h = holds[i];

            if (h.start >= windowStart)
                tapCount++;

            float sampleStart = Mathf.Max(h.start, windowStart);
            float sampleEnd = h.ended ? h.end : now;
            if (sampleEnd <= sampleStart) continue;

            heldTime += sampleEnd - sampleStart;
        }

        CurrentTapFrequency = tapCount / window;
        CurrentHoldDutyCycle = Mathf.Clamp01(heldTime / window);

        if (CurrentTapFrequency <= calmThreshold)
            CurrentPlayStyle = PlayStyle.Calm;
        else if (CurrentTapFrequency >= aggressiveThreshold)
            CurrentPlayStyle = PlayStyle.Aggressive;
        else
            CurrentPlayStyle = PlayStyle.Neutral;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (windowSeconds < 0.1f) windowSeconds = 0.1f;
        if (calmThreshold < 0f) calmThreshold = 0f;
        if (aggressiveThreshold < calmThreshold)
            aggressiveThreshold = calmThreshold;
    }
#endif
}
