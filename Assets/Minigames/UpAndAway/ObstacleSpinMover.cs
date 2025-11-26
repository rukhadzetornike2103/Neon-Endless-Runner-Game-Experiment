using UnityEngine;

public class ObstacleSpinMover : MonoBehaviour
{
    [Header("Inspector defaults (until UA_Ramp writes)")]
    [SerializeField] float initialDownSpeed = 180f;
    [SerializeField] float initialSpinSpeed = 180f; // deg/sec

    RectTransform rt;
    RectTransform bounds;

    // Baselines written by UA_Ramp (field/property name must be "downSpeed"/"spinSpeed")
    float downSpeedBase, spinSpeedBase;
    public float downSpeed { get => downSpeedBase; set => downSpeedBase = value; }
    public float spinSpeed  { get => spinSpeedBase; set => spinSpeedBase = value; }

    // Per-instance variance
    float downVariance = 1f; // 1.00 → 1.10  (0–10% faster drop)
    float sizeMult    = 1f;  // 1.00 → 1.20  (0–20% larger)

    void Awake()
    {
        rt     = GetComponent<RectTransform>();
        bounds = transform.parent as RectTransform ?? rt;

        // seed baselines in case UA_Ramp hasn’t written yet
        downSpeedBase = initialDownSpeed;
        spinSpeedBase = initialSpinSpeed;

        // randomize per-instance variance
        downVariance = 1f + Random.Range(0f, 0.10f); // +0–10%
        sizeMult     = 1f + Random.Range(0f, 0.20f); // +0–20%

        // apply size variance uniformly
        rt.sizeDelta = rt.sizeDelta * sizeMult;
    }

    void Update()
    {
        // drop straight down (no lateral drift)
        float effectiveDown = downSpeedBase * downVariance;
        rt.anchoredPosition -= new Vector2(0f, effectiveDown * Time.deltaTime);

        // keep inside play area horizontally (in case spawn was near edge)
        var p = rt.anchoredPosition;
        float halfW = bounds.rect.width * 0.48f;
        p.x = Mathf.Clamp(p.x, -halfW, halfW);
        rt.anchoredPosition = p;

        // spin (visual should be an X-shaped prefab)
        rt.Rotate(0f, 0f, spinSpeedBase * Time.deltaTime);

        // despawn
        float offY = -(bounds.rect.height * 0.6f);
        if (rt.anchoredPosition.y < offY) Destroy(gameObject);
    }
}
