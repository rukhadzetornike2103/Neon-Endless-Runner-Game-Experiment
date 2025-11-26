using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UA_NeonStyler : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] Image target;
    [SerializeField] RectTransform moveRT;

    [Header("Sparkles (optional)")]
    [SerializeField] Sprite sparkleSprite;
    [SerializeField] int sparklePool = 24;
    [SerializeField] float sparkleEvery = 0.06f;
    [SerializeField] Vector2 sparkleDriftY = new Vector2(30f, 70f);
    [SerializeField] Vector2 sparkleLife = new Vector2(0.35f, 0.6f);
    [SerializeField] Vector2 sparkleSize = new Vector2(2f, 5f);
    [SerializeField] float sparkleAlpha = 0.55f;

    [Header("Neon / HDR")]
    [SerializeField] Material baseNeonMaterial;   // optional
    [SerializeField] float hdrIntensity = 2.6f;
    [SerializeField] bool twoToneSweeper = true;  // H outline/rim
    [SerializeField] bool twoToneSpinner = true;  // S inner/outer two-tone

    // ---------- Palette (ARGB hex) ----------
    // Warm (V)
    static readonly Color NeonOrange  = FromHex(0xFF9100FF);
    static readonly Color NeonYellow  = FromHex(0xFFE400FF);
    static readonly Color NeonRed     = FromHex(0xFF1744FF);

    // Cool/Citrus (H) — contrasts against warm V and still pops over your video
    static readonly Color NeonCyan    = FromHex(0x00E5FFFF);
    static readonly Color NeonBlue    = FromHex(0x40C9FFFF); // electric blue
    static readonly Color NeonAqua    = FromHex(0x00FFD5FF); // aqua/turquoise
    static readonly Color NeonLime    = FromHex(0xB6FF00FF); // acid green

    // Magenta/Violet (S) — distinct from both V and H
    static readonly Color NeonMagenta = FromHex(0xFF00F5FF);
    static readonly Color NeonPink    = FromHex(0xFF4DFFFF);
    static readonly Color NeonViolet  = FromHex(0xA64DFFFF);

    static readonly Color[] VPalette = { NeonOrange, NeonYellow, NeonRed };
    static readonly Color[] HPalette = { NeonCyan, NeonBlue, NeonAqua, NeonLime };
    static readonly Color[] SPalette = { NeonMagenta, NeonPink, NeonViolet };

    RectTransform rt, bounds;
    Material instMat;
    Vector2 prevPos;
    float sparkleT;
    readonly List<_Spark> sparks = new();

    struct _Spark { public RectTransform rt; public Image img; public float t, life, vy; }

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        moveRT = moveRT ? moveRT : rt;
        bounds = moveRT.parent as RectTransform ?? moveRT;

        if (!target) target = GetComponent<Image>();
        if (!target) return;

        var srcMat = baseNeonMaterial ? baseNeonMaterial : target.material;
        instMat = srcMat ? new Material(srcMat) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        target.material = instMat;
        target.raycastTarget = false;

        // Select distinct palette by obstacle type
        bool isH = GetComponent<ObstacleHMover>();
        bool isS = GetComponent<ObstacleSpinMover>();
        Color[] palette = isS ? SPalette : (isH ? HPalette : VPalette);

        // Pick primary & (optional) secondary for two-tone
        int p = Random.Range(0, palette.Length);
        int q = (p + Random.Range(1, palette.Length)) % palette.Length;
        Color primary = ScaleHDR(palette[p], hdrIntensity);
        Color secondary = ScaleHDR(palette[q], hdrIntensity * 0.9f);

        SetMatColor(instMat, primary);
        MaybeBuildTwoTone(isH, isS, secondary);

        // Sparkle pool (inherits material hue)
        if (sparkleSprite && sparklePool > 0)
        {
            for (int i = 0; i < sparklePool; i++)
            {
                var sgo = new GameObject("Sparkle", typeof(RectTransform), typeof(Image));
                sgo.transform.SetParent(moveRT.parent, false);
                var srt = sgo.GetComponent<RectTransform>();
                var simg = sgo.GetComponent<Image>();
                simg.sprite = sparkleSprite;
                simg.material = new Material(instMat);
                simg.raycastTarget = false;
                sgo.SetActive(false);
                sparks.Add(new _Spark { rt = srt, img = simg, t = 0f, life = 0f, vy = 0f });
            }
        }

        prevPos = moveRT.anchoredPosition;
    }

    void Update()
    {
        if (!moveRT) return;

        if (sparklesEnabled)
        {
            sparkleT -= Time.deltaTime;
            if (sparkleT <= 0f) { sparkleT = sparkleEvery; EmitSparkle(moveRT.anchoredPosition); }
            TickSparkles();
        }
        prevPos = moveRT.anchoredPosition;
    }

    // ---------- Two-tone overlays ----------
    void MaybeBuildTwoTone(bool isH, bool isS, Color secondaryHDR)
    {
        // H: subtle rim/outline so it never visually merges with V
        if (isH && twoToneSweeper)
            AddOverlayLayer(scale: 1.02f, alpha: 0.9f, colorHDR: secondaryHDR);

        // S: brighter outer rim to read as a “danger wheel”
        if (isS && twoToneSpinner)
            AddOverlayLayer(scale: 1.10f, alpha: 0.85f, colorHDR: secondaryHDR);
    }

    void AddOverlayLayer(float scale, float alpha, Color colorHDR)
    {
        var go = new GameObject("NeonRim", typeof(RectTransform), typeof(Image));
        var rim = go.GetComponent<RectTransform>();
        rim.SetParent(target.transform, false);
        rim.anchorMin = rim.anchorMax = new Vector2(0.5f, 0.5f);
        rim.sizeDelta = target.rectTransform.sizeDelta * scale;
        rim.localScale = Vector3.one;
        var img = go.GetComponent<Image>();
        img.sprite = target.sprite;
        img.material = new Material(instMat);
        var c = colorHDR; c.a = alpha;
        SetMatColor(img.material, c);
        img.raycastTarget = false;
        go.transform.SetAsFirstSibling(); // put under main so it glows around
    }

    // ---------- Sparkles ----------
    bool sparklesEnabled => sparkleSprite && sparks.Count > 0;

    void EmitSparkle(Vector2 at)
    {
        for (int i = 0; i < sparks.Count; i++)
        {
            if (sparks[i].life > 0f) continue;
            var s = sparks[i];
            s.rt.anchoredPosition = at + new Vector2(Random.Range(-6f, 6f), -4f);
            float sz = Random.Range(sparkleSize.x, sparkleSize.y);
            s.rt.sizeDelta = new Vector2(sz, sz);
            s.life = Random.Range(sparkleLife.x, sparkleLife.y);
            s.t = 0f; s.vy = Random.Range(sparkleDriftY.x, sparkleDriftY.y);
            var c = GetMatColor(instMat); c.a = sparkleAlpha * Random.Range(0.6f, 1f);
            s.img.color = c; s.rt.gameObject.SetActive(true); sparks[i] = s; break;
        }
    }

    void TickSparkles()
    {
        for (int i = 0; i < sparks.Count; i++)
        {
            var s = sparks[i];
            if (s.life <= 0f) continue;
            s.t += Time.deltaTime;
            float k = Mathf.Clamp01(s.t / s.life);
            var p = s.rt.anchoredPosition; p.y -= s.vy * Time.deltaTime; s.rt.anchoredPosition = p;
            var col = s.img.color; col.a = (1f - k) * col.a; s.img.color = col;
            if (s.t >= s.life) { s.life = 0f; s.rt.gameObject.SetActive(false); }
            sparks[i] = s;
        }
    }

    // ---------- Color helpers ----------
    static Color ScaleHDR(Color c, float intensity) { c *= intensity; c.a = 1f; return c; }

    static void SetMatColor(Material m, Color c)
    {
        if (!m) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }
    static Color GetMatColor(Material m)
    {
        if (!m) return Color.white;
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        if (m.HasProperty("_Color")) return m.GetColor("_Color");
        return Color.white;
    }

    static Color FromHex(uint rgba)
    {
        float r=((rgba>>24)&0xFF)/255f, g=((rgba>>16)&0xFF)/255f, b=((rgba>>8)&0xFF)/255f, a=(rgba&0xFF)/255f;
        return new Color(r,g,b,a);
    }
}
