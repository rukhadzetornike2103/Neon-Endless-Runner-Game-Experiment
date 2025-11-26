using UnityEngine;

public class ObstacleHMover : MonoBehaviour
{
    [Header("Inspector defaults (until UA_Ramp writes)")]
    [SerializeField] float initialDownSpeed = 160f;
    [SerializeField] float initialSwayWidth = 220f;
    [SerializeField] float initialSwaySpeed = 1.2f;  // cycles/sec

    RectTransform rt;
    RectTransform bounds;
    float t0, phaseOffset;

    // Baselines written by UA_Ramp (via reflection to these PROPERTIES)
    float downSpeedBase, swaySpeedBase, swayWidthBase;
    public float downSpeed { get => downSpeedBase; set => downSpeedBase = value; }
    public float swaySpeed  { get => swaySpeedBase; set => swaySpeedBase = value; }
    public float swayWidth  { get => swayWidthBase; set => swayWidthBase = value; }

    // Per-instance variance
    float downVariance = 1f; // 1.00 → 0.80  (0–20% slower fall)
    float swayVariance = 1f; // 1.00 → 1.12  (0–12% faster sway)

    void Awake()
    {
        rt     = GetComponent<RectTransform>();
        bounds = transform.parent as RectTransform ?? rt;
        t0     = Time.time;

        // seed baselines (in case UA_Ramp hasn't written yet)
        downSpeedBase = initialDownSpeed;
        swaySpeedBase = initialSwaySpeed;
        swayWidthBase = initialSwayWidth;

        // randomize phase to start at a side (±edge) with tiny jitter
        bool startRight = Random.value < 0.5f;
        phaseOffset = (startRight ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f) + Random.Range(-0.08f, 0.08f);

        // per-instance variance
        downVariance = 1f - Random.Range(0f, 0.20f);
        swayVariance = 1f + Random.Range(0f, 0.12f);
    }

    void Update()
    {
        // baselines with variance
        float effectiveDown = downSpeedBase * downVariance;
        float effectiveSway = swaySpeedBase  * swayVariance;

        // fall
        rt.anchoredPosition -= new Vector2(0f, effectiveDown * Time.deltaTime);

        // horizontal sweep centered at 0 so it can traverse full width
        float halfWBounds = bounds.rect.width * 0.48f;            // clamp radius
        float amp = Mathf.Min(swayWidthBase * 0.5f, halfWBounds * 0.98f); // never saturate
        float dx  = Mathf.Sin((Time.time - t0) * 2f * Mathf.PI * effectiveSway + phaseOffset) * amp;

        var p = rt.anchoredPosition;
        p.x = dx; // center at mid, not near edges
        p.x = Mathf.Clamp(p.x, -halfWBounds, halfWBounds);
        rt.anchoredPosition = p;

        // despawn
        float offY = -(bounds.rect.height * 0.6f);
        if (rt.anchoredPosition.y < offY) Destroy(gameObject);
    }
}
