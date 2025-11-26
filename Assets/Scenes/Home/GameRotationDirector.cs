using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // CanvasScaler, GraphicRaycaster

public class GameRotationDirector : MonoBehaviour
{
    [SerializeField]
    private string[] pool = { "UpAndAway", "Swing", "Labyrinth" };

    [Header("Debug Testing (temporary)")]
    [Tooltip("If true, first mini after Home will always be Swing.")]
    public bool debugForceFirstSceneSwing = true;

    [Tooltip("If true, after countdown Swing will reload itself instead of shuffling.")]
    public bool debugLoopSwing = true;

    [Tooltip("Legacy UA debug: force first scene to UpAndAway.")]
    public bool debugForceFirstSceneUpAndAway = false;

    [Tooltip("Legacy UA debug: loop UpAndAway instead of shuffling.")]
    public bool debugLoopUpAndAway = false;

    private static GameRotationDirector _inst;
    private readonly System.Random rng = new System.Random();

    private bool running = false;
    private bool transitioning = false;
    private string last = "";
    private Coroutine timerCo;
    private float cooldownUntil = 0f;

    private CountdownOverlay globalOverlay; // persistent overlay

    void Awake()
    {
        if (_inst != null && _inst != this)
        {
            Destroy(gameObject);
            return;
        }
        _inst = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (_inst == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Home → TapToPlay
    public void StartRunFromHome()
    {
        running = true;
        transitioning = false;
        StopTimer();
        Debug.Log("[Rotation] START");

        // --- Debug: force first scene to Swing or UA for iteration speed ---
        if (debugForceFirstSceneSwing)
        {
            last = ""; // allow Swing even if it was last
            SceneManager.LoadScene("Swing", LoadSceneMode.Single);
            return;
        }

        if (debugForceFirstSceneUpAndAway)
        {
            last = ""; // allow UA even if it was last
            SceneManager.LoadScene("UpAndAway", LoadSceneMode.Single);
            return;
        }
        // -------------------------------------------------------------------

        LoadRandomNext("Home");
    }

    // Called by timer or Labyrinth exit
    public void TriggerCountdownToNext(string excludeCurrent)
    {
        if (!running || transitioning || Time.unscaledTime < cooldownUntil)
            return;
        transitioning = true;

        var overlay = EnsureGlobalOverlay();
        StartCoroutine(
            overlay.Play(() =>
            {
                var current = SceneManager.GetActiveScene().name;

                // --- Debug: stay inside Swing for development ---
                if (debugLoopSwing && current == "Swing")
                {
                    last = "Swing";
                    SceneManager.LoadScene("Swing", LoadSceneMode.Single);
                    return;
                }

                // --- Legacy debug: stay inside UpAndAway ---
                if (debugLoopUpAndAway && current == "UpAndAway")
                {
                    last = "UpAndAway";
                    SceneManager.LoadScene("UpAndAway", LoadSceneMode.Single);
                    return;
                }
                // -------------------------------------------------

                LoadRandomNext(excludeCurrent);
            })
        );
    }

    // Scene callbacks
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        StopTimer();

        cooldownUntil = Time.unscaledTime + 1.25f; // anti double-trigger
        transitioning = false;

        if (scene.name == "Home")
        {
            running = false;
            Debug.Log("[Rotation] At Home — disarmed.");
            return;
        }
        if (!running)
            return;

        if (scene.name == "UpAndAway" || scene.name == "Swing")
        {
            float wait = 30f + (float)rng.NextDouble() * 30f;
            timerCo = StartCoroutine(AdvanceAfter(wait));
        }
        // Labyrinth has no timer
    }

    private IEnumerator AdvanceAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (!running || transitioning || Time.unscaledTime < cooldownUntil)
            yield break;
        TriggerCountdownToNext(SceneManager.GetActiveScene().name);
    }

    private void LoadRandomNext(string exclude)
    {
        if (!running)
        {
            transitioning = false;
            return;
        }

        for (int i = 0; i < 10; i++)
        {
            string pick = pool[rng.Next(pool.Length)];
            if (pick != exclude && pick != last)
            {
                last = pick;
                SceneManager.LoadScene(pick, LoadSceneMode.Single);
                return;
            }
        }

        string fb = pool[rng.Next(pool.Length)];
        last = fb;
        SceneManager.LoadScene(fb, LoadSceneMode.Single);
    }

    private void StopTimer()
    {
        if (timerCo != null)
        {
            StopCoroutine(timerCo);
            timerCo = null;
        }
    }

    // Global, always-on-top overlay (DDOL)
    private CountdownOverlay EnsureGlobalOverlay()
    {
        if (globalOverlay != null)
            return globalOverlay;

        // try find existing
        globalOverlay = FindObjectOfType<CountdownOverlay>(true);
        if (globalOverlay != null)
        {
            DontDestroyOnLoad(globalOverlay.gameObject);
            return globalOverlay;
        }

        // create fresh
        var root = new GameObject(
            "GlobalTransitionOverlay",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        DontDestroyOnLoad(root);

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60000;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        globalOverlay = root.AddComponent<CountdownOverlay>(); // will self-wire

        return globalOverlay;
    }
}
