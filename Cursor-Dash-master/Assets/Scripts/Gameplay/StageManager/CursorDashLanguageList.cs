using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;

/// <summary>
/// The language drop-down shared by login and the settings sheet: a dark panel that unrolls from its button,
/// one row per language (flag + code), the current one lit with a check. A tap outside rolls it back up.
/// </summary>
public sealed class CursorDashLanguageList : MonoBehaviour
{
    private const float OpenSeconds = .2f, CloseSeconds = .12f, RowDelay = .035f;
    private static readonly string[] Codes = { "KO", "EN", "JP", "CN" };
    private static readonly CursorDashMenuIcon.Symbol[] Flags =
        { CursorDashMenuIcon.Symbol.Korea, CursorDashMenuIcon.Symbol.English, CursorDashMenuIcon.Symbol.Japan, CursorDashMenuIcon.Symbol.China };

    private RectTransform panel, catcher;
    private CanvasGroup fade;
    private float height, open, target;
    private Action<string> choose;
    private readonly List<Row> rows = new List<Row>();

    private sealed class Row
    {
        public string language;
        public CanvasGroup fade;
        public TMP_Text label;
        public Graphic lit;
        public CursorDashLineIcon check;
    }

    /// <summary>0..1 while the list unrolls (for a chevron beside the button).</summary>
    public float Openness => open;
    public bool IsOpen => target > 0f;

    /// <param name="edge">Where the panel meets its button, in <paramref name="parent"/>'s anchor space.</param>
    /// <param name="downward">True: the list hangs below the edge; false: it rises above it.</param>
    public static CursorDashLanguageList Create(RectTransform parent, Vector2 anchor, Vector2 edge, float width, float row, float fontSize,
        bool downward, CursorDashViewFonts fonts, TMP_FontAsset font, Action<string> choose)
    {
        // A tap anywhere else closes the list.
        var catcher = Kit.Stretch("Language list catcher", parent);
        catcher.offsetMin = new Vector2(-3000, -3000); catcher.offsetMax = new Vector2(3000, 3000);
        var catchImage = catcher.gameObject.AddComponent<Image>(); catchImage.color = Color.clear;
        var catchTap = catcher.gameObject.AddComponent<Button>(); catchTap.targetGraphic = catchImage; catchTap.transition = Selectable.Transition.None;

        float height = row * Codes.Length;
        var panel = Kit.Rect("Language list", parent, anchor, edge, new Vector2(width, 0));
        panel.pivot = new Vector2(.5f, downward ? 1f : 0f);
        panel.anchoredPosition = edge;
        var list = panel.gameObject.AddComponent<CursorDashLanguageList>();
        list.panel = panel; list.catcher = catcher; list.height = height; list.choose = choose;
        list.fade = panel.gameObject.AddComponent<CanvasGroup>();
        panel.gameObject.AddComponent<RectMask2D>();
        catchTap.onClick.AddListener(() => list.Show(false));

        var surface = Kit.Fill(panel, Kit.Sheet, "Surface"); surface.raycastTarget = true;
        Kit.Border(panel, Kit.Faint, 1f);
        // Rows sit on a full-height sheet pinned to the button's edge, so the panel reveals them as it grows.
        var content = Kit.Rect("Rows", panel, new Vector2(.5f, downward ? 1f : 0f), Vector2.zero, new Vector2(width, height));
        content.pivot = panel.pivot;
        for (int i = 0; i < Codes.Length; i++)
        {
            string language = CursorDashTuning.MenuLanguages[i];
            // The row's own fade sits on a holder: the hit area's group belongs to its press feedback.
            var holder = Kit.Rect(language, content, new Vector2(.5f, 1), new Vector2(0, -row * (i + .5f)), new Vector2(width - 8, row - 4));
            var entry = new Row { language = language, fade = holder.gameObject.AddComponent<CanvasGroup>() };
            var hit = Kit.Hit("Choose", holder, new Vector2(.5f, .5f), Vector2.zero, new Vector2(width - 8, row - 4), () => list.Pick(language));
            entry.lit = Kit.Fill(hit.transform, new Color(1, 1, 1, .07f), "Current");
            float flagHeight = Mathf.Round(fontSize * .8f);
            var flag = Kit.Rect("Flag", hit.transform, new Vector2(0, .5f), new Vector2(12 + flagHeight * .67f, 0), new Vector2(flagHeight * 4f / 3f, flagHeight))
                .gameObject.AddComponent<CursorDashMenuIcon>();
            flag.Kind = Flags[i]; flag.color = Color.white; flag.raycastTarget = false;
            float textX = 20 + flagHeight * 4f / 3f;
            entry.label = Kit.Label("Code", hit.transform, new Vector2(0, .5f), new Vector2(textX + 30, 0), new Vector2(60, row), fontSize,
                TextAlignmentOptions.MidlineLeft, Kit.Dim, fonts, font);
            entry.label.text = Codes[i];
            entry.check = Kit.Icon("Check", hit.transform, new Vector2(1, .5f), new Vector2(-6 - fontSize * .5f, 0), fontSize * .9f, CursorDashLineIcon.Glyph.Check, Kit.Ink);
            list.rows.Add(entry);
        }
        list.Apply(true);
        return list;
    }

    public void Show(bool show)
    {
        target = show ? 1f : 0f;
        if (!show) return;
        string current = CursorDashTuning.MenuLanguage;
        foreach (var row in rows)
        {
            bool on = row.language == current;
            row.label.color = on ? Kit.Ink : Kit.Dim;
            row.lit.enabled = on; row.check.enabled = on;
        }
        catcher.SetAsLastSibling(); panel.SetAsLastSibling();
        Apply(false);
    }

    public void Toggle() => Show(!IsOpen);

    private void Pick(string language)
    {
        if (open < .9f) return;
        Show(false);
        choose?.Invoke(language);
    }

    private void Update()
    {
        if (Mathf.Approximately(open, target)) return;
        open = Mathf.MoveTowards(open, target, Time.unscaledDeltaTime / (target > open ? OpenSeconds : CloseSeconds));
        Apply(false);
    }

    private void Apply(bool instant)
    {
        if (instant) open = target;
        bool visible = open > 0f || target > 0f;
        if (panel.gameObject.activeSelf != visible) { panel.gameObject.SetActive(visible); catcher.gameObject.SetActive(visible); }
        float eased = Kit.EaseOut(open);
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, Mathf.Max(1f, height * eased));
        fade.alpha = Mathf.Clamp01(open * 3f);
        fade.interactable = fade.blocksRaycasts = target > 0f;
        // Rows arrive one after another, each sliding a few units from the button.
        for (int i = 0; i < rows.Count; i++)
        {
            float k = Mathf.Clamp01((open * OpenSeconds - i * RowDelay) / (OpenSeconds * .6f));
            rows[i].fade.alpha = target > 0f ? Kit.Smooth(k) : open;
        }
    }
}
