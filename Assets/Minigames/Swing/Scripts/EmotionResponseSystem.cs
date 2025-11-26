using UnityEngine;

/// <summary>
/// Centralized read-only view of player input patterns for advanced obstacles.
/// Reads PlayerPatternAnalyzer each frame and exposes cached metrics.
/// </summary>
[DisallowMultipleComponent]
public class EmotionResponseSystem : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] PlayerPatternAnalyzer patternAnalyzer;

    public float CurrentTapFrequency { get; private set; }
    public float CurrentHoldDutyCycle { get; private set; }
    public PlayerPatternAnalyzer.PlayStyle CurrentPlayStyle { get; private set; } =
        PlayerPatternAnalyzer.PlayStyle.Neutral;

    void Awake()
    {
        if (patternAnalyzer == null)
            patternAnalyzer = FindObjectOfType<PlayerPatternAnalyzer>();
    }

    void Update()
    {
        if (patternAnalyzer == null) return;

        CurrentTapFrequency = patternAnalyzer.CurrentTapFrequency;
        CurrentHoldDutyCycle = patternAnalyzer.CurrentHoldDutyCycle;
        CurrentPlayStyle = patternAnalyzer.CurrentPlayStyle;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (patternAnalyzer == null)
            patternAnalyzer = FindObjectOfType<PlayerPatternAnalyzer>();
    }
#endif
}
