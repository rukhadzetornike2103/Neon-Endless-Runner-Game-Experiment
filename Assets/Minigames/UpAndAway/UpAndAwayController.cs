using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Reflection;

public class UpAndAwayController : MinigameBase
{
    [Header("Refs")]
    public RectTransform Player, PlayArea;
    public RectTransform Obstacles;
    public RectTransform ObstaclePrefab;      // V (30×100)
    public RectTransform ObstacleHPrefab;     // H (100×30)
    public RectTransform ObstacleSpinPrefab;  // Spin (use X-shaped visual)

    public Button MenuButton, ResumeBtn, RestartBtn, QuitBtn;
    public GameObject DeathOverlay;

    [Header("Spawn Tuning")]
    [SerializeField] public float spawnInterval = 1.5f;

    [Header("Collision")]
    [Tooltip("Optional: assign a child RectTransform that represents the circle hitbox (recommended). If left empty, the Player rect is used.")]
    public RectTransform PlayerHitbox;
    [Tooltip("Percent of the chosen rect’s radius used as the circle hitbox. 0.70–0.85 hugs the inner neon.")]
    [Range(0.2f, 1.0f)] public float hitboxScale = 0.80f;

    Vector2 dragOffset;
    bool dragging;
    float spawnTimer;

    enum OType { V, H, S }
    readonly List<OType> allowed = new List<OType>();
    int allowedIndex;

    Canvas rootCanvas;
    Camera uiCam;

    void Start()
    {
        rootCanvas = PlayArea.GetComponentInParent<Canvas>();
        uiCam = rootCanvas ? rootCanvas.worldCamera : null;

        if (MenuButton) MenuButton.onClick.AddListener(() => PauseGame(true));
        if (ResumeBtn)  ResumeBtn.onClick.AddListener(() => PauseGame(false));
        if (RestartBtn) RestartBtn.onClick.AddListener(() =>
        {
            EndGame(false);
            ResetUpAndAwayCycle();
            SessionDirector.I.Restart();
        });
        if (QuitBtn)    QuitBtn.onClick.AddListener(() =>
        {
            EndGame(false);
            ResetUpAndAwayCycle();
            SessionDirector.I.QuitToHome();
        });

        if (DeathOverlay) DeathOverlay.SetActive(false);
        if (ResumeBtn)    ResumeBtn.gameObject.SetActive(false);

        RefreshAllowed();
        StartGame();
    }

    void Update()
    {
        if (!IsRunning || InputRouter.Paused) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(PlayArea, Input.mousePosition, uiCam, out var lpStart))
            { dragging = true; dragOffset = Player.anchoredPosition - lpStart; }
        }
        if (dragging && Input.GetMouseButton(0))
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(PlayArea, Input.mousePosition, uiCam, out var lp))
            {
                var target = lp + dragOffset;
                Player.anchoredPosition = ClampToRect(target, PlayArea.rect);
            }
        }
        if (Input.GetMouseButtonUp(0)) dragging = false;

        CheckCollision();
    }

    void LateUpdate()
    {
        if (!IsRunning || InputRouter.Paused) return;

        RefreshAllowed();

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnNextAllowed();
        }
    }

    // ---------- Gating ----------
    int Cycle()
    {
        int c = RunMeta.GetVisit("UpAndAway");
        return Mathf.Max(1, c == 0 ? 1 : c);
    }

    bool AllowV(int c) => true;
    bool AllowH(int c) => c >= 2;
    bool AllowS(int c) => c >= 3;

    void RefreshAllowed()
    {
        int c = Cycle();
        allowed.Clear();
        if (AllowV(c)) allowed.Add(OType.V);
        if (AllowH(c)) allowed.Add(OType.H);
        if (AllowS(c)) allowed.Add(OType.S);
        if (allowed.Count == 0) allowed.Add(OType.V);
        allowedIndex %= allowed.Count;
    }

    void SpawnNextAllowed()
    {
        if (!Obstacles || allowed.Count == 0) return;
        var t = allowed[allowedIndex];
        allowedIndex = (allowedIndex + 1) % allowed.Count;

        switch (t)
        {
            case OType.V: SpawnV(); break;
            case OType.H: SpawnH(); break;
            case OType.S: SpawnSpin(); break;
        }
    }

    // ---------- Spawners ----------
    void SpawnV()
    {
        if (!ObstaclePrefab) return;
        var o = Instantiate(ObstaclePrefab, Obstacles);
        float y = PlayArea.rect.height * 0.60f;
        float x = Random.Range(-PlayArea.rect.width * 0.40f, PlayArea.rect.width * 0.40f);
        o.anchoredPosition = new Vector2(x, y);
        ResolveSpawnOverlap(o);
    }

    void SpawnH()
    {
        if (!ObstacleHPrefab) { SpawnV(); return; }
        var o = Instantiate(ObstacleHPrefab, Obstacles);
        float y = PlayArea.rect.height * 0.80f;
        float x = Random.Range(-PlayArea.rect.width * 0.30f, PlayArea.rect.width * 0.30f);
        o.anchoredPosition = new Vector2(x, y);
        ResolveSpawnOverlap(o);
    }

    void SpawnSpin()
    {
        if (!ObstacleSpinPrefab) { SpawnV(); return; }
        var o = Instantiate(ObstacleSpinPrefab, Obstacles);
        float y = PlayArea.rect.height * 0.70f;
        float x = Random.Range(-PlayArea.rect.width * 0.25f, PlayArea.rect.width * 0.25f);
        o.anchoredPosition = new Vector2(x, y);

        // X shape: random, reasonable size
        float size = Random.Range(64f, 128f);
        o.sizeDelta = new Vector2(size, size);

        ResolveSpawnOverlap(o);
    }

    // ---------- Overlap handling ----------
    void ResolveSpawnOverlap(RectTransform o)
    {
        const int maxTries = 10;
        for (int i = 0; i < maxTries; i++)
        {
            if (!OverlapsAny(o)) return;
            float nx = Random.Range(-PlayArea.rect.width * 0.35f, PlayArea.rect.width * 0.35f);
            float ny = o.anchoredPosition.y + PlayArea.rect.height * 0.06f;
            o.anchoredPosition = new Vector2(nx, ny);
        }
        o.anchoredPosition += new Vector2(0f, PlayArea.rect.height * 0.10f);
    }

    bool OverlapsAny(RectTransform candidate)
    {
        var cr = WorldRect(candidate);
        for (int i = 0; i < Obstacles.childCount; i++)
        {
            var rt = Obstacles.GetChild(i) as RectTransform;
            if (!rt || rt == candidate) continue;
            var or = WorldRect(rt);
            if (cr.Overlaps(or)) return true;
        }
        return false;
    }

    // --------- Collision & Death (circle vs rect) ----------
    void CheckCollision()
    {
        if (!Obstacles || Obstacles.childCount == 0) return;

        // Use PlayerHitbox if assigned; else use Player rect
        var src = PlayerHitbox ? PlayerHitbox : Player;

        // circle from chosen rect’s world bounds
        Vector3[] pc = new Vector3[4];
        src.GetWorldCorners(pc);
        float pw = pc[2].x - pc[0].x;
        float ph = pc[2].y - pc[0].y;
        Vector2 pCenter = new Vector2((pc[0].x + pc[2].x) * 0.5f, (pc[0].y + pc[2].y) * 0.5f);
        float pRadius = 0.5f * Mathf.Min(pw, ph) * Mathf.Clamp01(hitboxScale);

        for (int i = 0; i < Obstacles.childCount; i++)
        {
            var child = Obstacles.GetChild(i) as RectTransform;
            if (!child) continue;
            var or = WorldRect(child);
            if (CircleIntersectsRect(pCenter, pRadius, or))
            {
                OnPlayerHit();
                break;
            }
        }
    }

    static bool CircleIntersectsRect(Vector2 c, float r, Rect rect)
    {
        float cx = Mathf.Clamp(c.x, rect.xMin, rect.xMax);
        float cy = Mathf.Clamp(c.y, rect.yMin, rect.yMax);
        float dx = c.x - cx;
        float dy = c.y - cy;
        return (dx * dx + dy * dy) <= (r * r);
    }

    void OnPlayerHit()
    {
        if (!IsRunning) return;
        EndGame(false);
        if (DeathOverlay) DeathOverlay.SetActive(true);
        if (MenuButton)   MenuButton.gameObject.SetActive(false);
        if (ResumeBtn)    ResumeBtn.gameObject.SetActive(false);
    }

    public override void PauseGame(bool paused)
    {
        base.PauseGame(paused);
        if (DeathOverlay) DeathOverlay.SetActive(paused);
        if (MenuButton)   MenuButton.gameObject.SetActive(!paused);
        if (ResumeBtn)    ResumeBtn.gameObject.SetActive(paused && IsRunning);
    }

    // --- helpers ---
    void ResetUpAndAwayCycle()
    {
        RunMeta.Reset("UpAndAway");
        var rampStatic = typeof(UA_Ramp).GetField("_firstSeenCycle",
            BindingFlags.NonPublic | BindingFlags.Static);
        if (rampStatic != null)
        {
            if (rampStatic.GetValue(null) is System.Collections.IDictionary dict)
                dict.Clear();
        }
    }

    static Rect WorldRect(RectTransform rt)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
    }
    static Vector2 ClampToRect(Vector2 p, Rect r)
    {
        float halfW = r.width * 0.5f;
        float halfH = r.height * 0.5f;
        p.x = Mathf.Clamp(p.x, -halfW, halfW);
        p.y = Mathf.Clamp(p.y, -halfH, halfH);
        return p;
    }
}
