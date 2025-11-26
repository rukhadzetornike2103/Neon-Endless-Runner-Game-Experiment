using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Converts tap & hold input into calls to SwingController:
/// - Press/Touch start  → OnHoldStarted()
/// - While holding      → OnHoldProgress(holdTime, maxChargeSeconds)
/// - Release            → OnHoldEnded()
/// Supports mouse in editor and single-touch on device.
/// </summary>
[DisallowMultipleComponent]
public class SwingInputHandler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] SwingController controller;
    [SerializeField] PlayerPatternAnalyzer patternAnalyzer;

    [Header("Hold Charge Settings")]
    [Tooltip("Seconds of continuous hold to reach max rope length.")]
    [SerializeField] float maxChargeSeconds = 1.0f;

    [Header("Input Settings")]
    [Tooltip("If true, ignores touches that start over UI.")]
    [SerializeField] bool ignoreUI = true;

    bool isHolding;
    float holdTimer;

    void Reset()
    {
        // Auto-wire controller if possible
        if (controller == null)
            controller = FindObjectOfType<SwingController>();
        if (patternAnalyzer == null)
            patternAnalyzer = FindObjectOfType<PlayerPatternAnalyzer>();
    }

    void Update()
    {
        if (controller == null) return;
        if (controller.State != SwingController.RunState.Playing)
        {
            // If the run isn't active, we don't process input
            isHolding = false;
            holdTimer = 0f;
            return;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouseInput();
#else
        HandleTouchInput();
#endif

        // While holding, feed progress every frame
        if (isHolding)
        {
            holdTimer += Time.deltaTime;
            controller.OnHoldProgress(holdTimer, maxChargeSeconds);
        }
    }

    void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (ignoreUI && EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
                return;

            BeginHold();
        }

        if (Input.GetMouseButtonUp(0))
        {
            EndHold();
        }
    }

    void HandleTouchInput()
    {
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase == TouchPhase.Began)
        {
            if (ignoreUI && EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                return;

            BeginHold();
        }
        else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        {
            EndHold();
        }
    }

    void BeginHold()
    {
        if (isHolding) return;

        isHolding = true;
        holdTimer = 0f;
        controller.OnHoldStarted();
        patternAnalyzer?.OnHoldStarted();
    }

    void EndHold()
    {
        if (!isHolding) return;

        isHolding = false;
        controller.OnHoldEnded();
        patternAnalyzer?.OnHoldEnded(holdTimer);
        holdTimer = 0f;
    }
}
