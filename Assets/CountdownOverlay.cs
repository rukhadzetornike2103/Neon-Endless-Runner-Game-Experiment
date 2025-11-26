// <copyright file="CountdownOverlay.cs" company="Neon Mini-Arcade">
// Copyright (c) Neon Mini-Arcade. All rights reserved.
// </copyright>

using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(CanvasScaler))]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(GraphicRaycaster))]
public class CountdownOverlay : MonoBehaviour
{
    [Header("Auto-wired")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image black;
    [SerializeField] private TMP_Text label;

    [Header("Timings")]
    [SerializeField] private float fadeIn = 0.35f;
    [SerializeField] private float numberHold = 0.7f;
    [SerializeField] private float numberGap = 0.15f;
    [SerializeField] private float fadeOut = 0.35f;

    [Header("Number Style (Extra Bold)")]
    [SerializeField] private bool forceHeavyBold = true;
    [SerializeField, Range(-1f, 1f)] private float faceDilate = 0.5f;   // thicker glyphs (0.5 ≈ very bold)
    [SerializeField, Range(0f, 1f)]  private float outlineWidth = 0.1f;  // subtle outline to amplify weight
    [SerializeField, Range(0f, 1f)]  private float outlineSoftness = 0.05f;
    [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.75f);

    private static IEnumerator WaitUnscaled(float t)
    {
        float end = Time.unscaledTime + t;
        while (Time.unscaledTime < end) { yield return null; }
    }

    private void Awake()
    {
        // Canvas
        Canvas canvas = this.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60000;

        CanvasScaler scaler = this.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        // Group
        this.group = this.GetComponent<CanvasGroup>();

        // Black
        if (this.black == null)
        {
            GameObject go = new GameObject("Black", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(this.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            this.black = go.GetComponent<Image>();
            this.black.color = new Color(0f, 0f, 0f, 0f);
            this.black.raycastTarget = false;
        }

        // Label
        if (this.label == null)
        {
            GameObject go = new GameObject("CountdownText", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(this.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = string.Empty;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 280f;
            tmp.color = Color.white;
            this.label = tmp;
        }

        ApplyWeightStyle();
        this.HideImmediate();
    }

    private void ApplyWeightStyle()
    {
        if (this.label == null) return;

        // Logical bold
        if (this.forceHeavyBold)
        {
            this.label.fontStyle |= FontStyles.Bold;
            this.label.fontWeight = FontWeight.Heavy;
        }

        // Material-based “extra bold”
        // Use an instanced material so we don't affect other TMP texts.
        this.label.fontMaterial = Instantiate(this.label.fontMaterial);
        var mat = this.label.fontMaterial;

        // IDs from TMPro.ShaderUtilities (avoid reflection by using property names)
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, this.faceDilate);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, this.outlineWidth);
        mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, this.outlineSoftness);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, this.outlineColor);
    }

    public void HideImmediate()
    {
        this.group.alpha = 0f;
        SetBlackAlpha(0f);
        this.label.text = string.Empty;
        this.gameObject.SetActive(false);
    }

    public IEnumerator Play(Action onDone)
    {
        // Fade IN to black
        Time.timeScale = 0f;
        this.gameObject.SetActive(true);
        yield return FadeToUnscaled(0f, 1f, this.fadeIn);

        // 3-2-1
        yield return RunNumber("3");
        yield return RunNumber("2");
        yield return RunNumber("1");
        this.label.text = string.Empty;

        // Load next scene
        Time.timeScale = 1f;
        onDone?.Invoke();

        // Let next scene render a frame, then fade OUT and hide
        yield return null;
        yield return FadeToUnscaled(1f, 0f, this.fadeOut);
        HideImmediate();
    }

    private IEnumerator RunNumber(string s)
    {
        this.label.enabled = true;
        this.label.text = s;
        yield return WaitUnscaled(this.numberHold);
        this.label.text = string.Empty;
        yield return WaitUnscaled(this.numberGap);
    }

    private void SetBlackAlpha(float a)
    {
        Color c = this.black.color; c.a = a; this.black.color = c;
    }

    private IEnumerator FadeToUnscaled(float from, float to, float dur)
    {
        float start = Time.unscaledTime;
        dur = Mathf.Max(0.01f, dur);
        while (Time.unscaledTime < start + dur)
        {
            float t = (Time.unscaledTime - start) / dur;
            float a = Mathf.Lerp(from, to, t);
            this.group.alpha = a;
            SetBlackAlpha(a);
            yield return null;
        }
        this.group.alpha = to;
        SetBlackAlpha(to);
    }
}
