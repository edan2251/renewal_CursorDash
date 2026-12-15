using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// One look for the lobby, sheets, pause and result line: a single ink color, square corners, line icons
/// drawn at the weight of the game's own icon art. Layout units are a 390 × 693 portrait frame.
/// </summary>
internal static class CursorDashUiKit
{
    internal const float FrameWidth = 390f, FrameHeight = 693f;
    internal static readonly Color Ink = new Color32(0xF4, 0xF2, 0xFA, 0xFF);
    internal static readonly Color Dim = new Color(.957f, .949f, .98f, .64f);
    internal static readonly Color Muted = new Color(.957f, .949f, .98f, .36f);
    internal static readonly Color Faint = new Color(.957f, .949f, .98f, .12f);
    internal static readonly Color Dark = new Color32(0x17, 0x12, 0x1F, 0xFF);
    internal static readonly Color Sheet = new Color32(0x12, 0x0D, 0x22, 0xFF);
    internal static readonly Color Scrim = new Color(.047f, .031f, .086f, .74f);
    internal static readonly Color Gold = new Color32(0xFF, 0xD1, 0x66, 0xFF);

    // Six type sizes in frame units. Every menu label uses one of them; the logo is artwork and keeps its own.
    internal const float TypeCaption = 11f, TypeLabel = 13f, TypeBody = 16f, TypeTitle = 20f, TypeNumber = 24f, TypeDisplay = 44f;
    /// <summary>Sheet prefab units (540 × 960 reference, matched on height) per frame unit.</summary>
    internal const float SheetUnit = 960f / FrameHeight;
    /// <summary>Lowest ink alpha that still reads at 4.5:1 on the sheet and lobby backgrounds.</summary>
    internal const float ReadableAlpha = .55f;
    /// <summary>One left edge for every screen: where the authored settings / ranking sheet starts its 460-unit column in 540.</summary>
    internal const float EdgeMargin = (540f - 460f) * .5f / SheetUnit;

    internal enum ButtonStyle { Fill, Line, Text }

    internal static string T(string ko, string en, string ja, string zh)
    {
        switch (CursorDashTuning.MenuLanguage)
        {
            case "en": return en;
            case "ja": return ja;
            case "zh-Hans": return zh;
            default: return ko;
        }
    }

    internal static TMP_FontAsset RegionalFont(string language) =>
        language == "ja" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI J Menu SDF") :
        language == "zh-Hans" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI SC Menu SDF") : null;

    /// <summary>Scale that fits the design frame into the safe rectangle (both in the same parent units).</summary>
    internal static float FitScale(Vector2 safe) => Mathf.Max(.001f, Mathf.Min(safe.x / FrameWidth, safe.y / FrameHeight));

    /// <summary>Places <paramref name="safe"/> on the screen safe area and sizes <paramref name="design"/> in frame units.</summary>
    internal static float FitSafeArea(RectTransform canvas, RectTransform safe, RectTransform design)
    {
        var area = Screen.safeArea;
        Vector2 pixels = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        safe.anchorMin = area.min / pixels; safe.anchorMax = area.max / pixels;
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        Vector2 size = Vector2.Scale(canvas.rect.size, safe.anchorMax - safe.anchorMin);
        float scale = FitScale(size);
        design.anchorMin = design.anchorMax = design.pivot = new Vector2(.5f, .5f);
        design.anchoredPosition = Vector2.zero;
        design.sizeDelta = size / scale; design.localScale = Vector3.one * scale;
        return scale;
    }

    internal static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    internal static RectTransform Stretch(string name, Transform parent)
    {
        var rect = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(rect);
        return rect;
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static CursorDashBox Fill(Transform parent, Color color, string name = "Fill")
    {
        var box = Stretch(name, parent).gameObject.AddComponent<CursorDashBox>();
        box.color = color; box.raycastTarget = false;
        return box;
    }

    internal static CursorDashBox Border(Transform parent, Color color, float thickness, string name = "Border")
    {
        var box = Fill(parent, color, name);
        box.Thickness = thickness;
        return box;
    }

    internal static CursorDashLineIcon Icon(string name, Transform parent, Vector2 anchor, Vector2 position, float size, CursorDashLineIcon.Glyph glyph, Color color)
    {
        var icon = Rect(name, parent, anchor, position, Vector2.one * size).gameObject.AddComponent<CursorDashLineIcon>();
        icon.Kind = glyph; icon.color = color; icon.raycastTarget = false;
        return icon;
    }

    /// <summary>One of the game's own icon images in Resources/CursorDash/Cursors.</summary>
    internal static Image Art(string resource, Transform parent, Vector2 anchor, Vector2 position, float size, Color color)
    {
        var image = Rect(resource, parent, anchor, position, Vector2.one * size).gameObject.AddComponent<Image>();
        image.sprite = Resources.Load<Sprite>("CursorDash/Cursors/" + resource);
        image.preserveAspect = true; image.color = color; image.raycastTarget = false;
        return image;
    }

    internal static TextMeshProUGUI Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
        float fontSize, TextAlignmentOptions align, Color color, CursorDashViewFonts fonts, TMP_FontAsset font, List<TMP_Text> registry = null)
    {
        var label = Rect(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        fonts.Bind(label, font);
        label.fontSize = label.fontSizeMax = fontSize; label.fontSizeMin = Mathf.Min(12f, fontSize);
        label.enableAutoSizing = true; label.alignment = align; label.color = color;
        label.raycastTarget = false; label.richText = false; label.parseCtrlCharacters = false;
        label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = Vector4.zero;
        registry?.Add(label);
        return label;
    }

    /// <summary>Transparent hit area. Pressed state dims the content instead of drawing a highlight box.</summary>
    internal static Button Hit(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, UnityAction tap)
    {
        var rect = Rect(name, parent, anchor, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image; button.transition = Selectable.Transition.None;
        if (tap != null) button.onClick.AddListener(tap);
        rect.gameObject.AddComponent<CanvasGroup>();
        rect.gameObject.AddComponent<CursorDashPressFeedback>();
        return button;
    }

    /// <summary>Square button: white fill with dark text, 2-unit white line, or dim text only.</summary>
    internal static Button TextButton(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, ButtonStyle style,
        UnityAction tap, CursorDashViewFonts fonts, TMP_FontAsset font, List<TMP_Text> registry, out TextMeshProUGUI label)
    {
        var button = Hit(name, parent, anchor, position, size, tap);
        if (style == ButtonStyle.Fill) Fill(button.transform, Ink);
        else if (style == ButtonStyle.Line) Border(button.transform, Ink, 2f);
        Color tint = style == ButtonStyle.Fill ? Dark : style == ButtonStyle.Line ? Ink : Dim;
        label = Label("Label", button.transform, new Vector2(.5f, .5f), Vector2.zero, size - new Vector2(16, 8), TypeBody, TextAlignmentOptions.Center, tint, fonts, font, registry);
        Stretch(label.rectTransform); label.rectTransform.offsetMin = new Vector2(8, 2); label.rectTransform.offsetMax = new Vector2(-8, -2);
        return button;
    }

    /// <summary>Converts a screen point into the local space of a rectangle on an overlay canvas.</summary>
    internal static Vector2 Local(RectTransform target, Vector2 screen, Canvas canvas)
    {
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(target, screen, camera, out var local);
        return local;
    }

    internal static bool Contains(RectTransform rect, Vector2 screen, Canvas canvas)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return false;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screen, camera);
    }

    internal static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }
    internal static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
}

/// <summary>Square filled rectangle, or a square outline when <see cref="Thickness"/> is positive.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CursorDashBox : MaskableGraphic
{
    [SerializeField] private float thickness;
    public float Thickness { get => thickness; set { thickness = Mathf.Max(0, value); SetVerticesDirty(); } }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var r = GetPixelAdjustedRect();
        if (thickness <= 0) { Quad(mesh, r.xMin, r.yMin, r.xMax, r.yMax); return; }
        float t = Mathf.Min(thickness, Mathf.Min(r.width, r.height) * .5f);
        Quad(mesh, r.xMin, r.yMax - t, r.xMax, r.yMax);
        Quad(mesh, r.xMin, r.yMin, r.xMax, r.yMin + t);
        Quad(mesh, r.xMin, r.yMin + t, r.xMin + t, r.yMax - t);
        Quad(mesh, r.xMax - t, r.yMin + t, r.xMax, r.yMax - t);
    }

    private void Quad(VertexHelper mesh, float x0, float y0, float x1, float y1)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x0, y0), color, Vector2.zero);
        mesh.AddVert(new Vector3(x0, y1), color, Vector2.zero);
        mesh.AddVert(new Vector3(x1, y1), color, Vector2.zero);
        mesh.AddVert(new Vector3(x1, y0), color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start + 2, start + 3, start);
    }
}

/// <summary>Line icons on a 24-unit grid with square stroke ends, the same weight as the cursor icon art.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CursorDashLineIcon : MaskableGraphic
{
    public enum Glyph { Settings, Ranking, Shop, Close, Replay, Home, Lock, Volume, VolumeOff, Effects, Reset, Person, Globe, Plus, Ad, Play, Block, Down, Hand, Offline, Google, Check, Ring, User, LockOpen, LogOut }

    [SerializeField] private Glyph kind;
    [SerializeField] private float stroke = 2.4f;
    public Glyph Kind { get => kind; set { if (kind == value) return; kind = value; SetVerticesDirty(); SetMaterialDirty(); } }

    private VertexHelper mesh;
    private Rect box;
    // Each glyph prefers its Lucide artwork (Resources/CursorDash/Icons/<Glyph>.png); the line drawing is the fallback.
    private Texture2D art;
    private int artKind = -1;
    private Texture2D Art
    {
        get
        {
            if (artKind != (int)kind) { artKind = (int)kind; art = Resources.Load<Texture2D>("CursorDash/Icons/" + kind); }
            return art;
        }
    }
    public override Texture mainTexture => Art != null ? Art : s_WhiteTexture;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); mesh = vh; box = GetPixelAdjustedRect();
        if (Art != null)
        {
            float side = Mathf.Min(box.width, box.height);
            var r = new Rect(box.center - Vector2.one * side * .5f, Vector2.one * side);
            vh.AddVert(new Vector2(r.xMin, r.yMin), color, new Vector2(0, 0));
            vh.AddVert(new Vector2(r.xMin, r.yMax), color, new Vector2(0, 1));
            vh.AddVert(new Vector2(r.xMax, r.yMax), color, new Vector2(1, 1));
            vh.AddVert(new Vector2(r.xMax, r.yMin), color, new Vector2(1, 0));
            vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
            mesh = null; return;
        }
        switch (kind)
        {
            case Glyph.Settings:
                Line(3, 7, 14, 7); Line(19, 7, 21, 7); Line(3, 17, 6, 17); Line(11, 17, 21, 17);
                Rect(14, 4, 19, 10); Rect(6, 14, 11, 20); break;
            case Glyph.Ranking:
                Poly(false, 3, 21, 3, 13, 9, 13, 9, 21); Poly(false, 9, 21, 9, 6, 15, 6, 15, 21); Poly(false, 15, 21, 15, 10, 21, 10, 21, 21); Line(2, 21, 22, 21); break;
            case Glyph.Shop:
                Poly(true, 4, 8, 20, 8, 18.5f, 21, 5.5f, 21); Poly(false, 9, 8, 9, 4, 15, 4, 15, 8); break;
            case Glyph.Close:
                Line(5, 5, 19, 19); Line(19, 5, 5, 19); break;
            case Glyph.Replay:
                Arc(12, 12, 8, 35, 335, 20); Poly(false, 20, 3, 20, 9, 14, 9); break;
            case Glyph.Reset:
                Arc(12, 12, 8, 205, 505, 20); Poly(false, 4, 3, 4, 9, 10, 9); break;
            case Glyph.Home:
                Poly(false, 3, 11, 12, 3, 21, 11); Poly(false, 6, 9, 6, 21, 18, 21, 18, 9); break;
            case Glyph.Lock:
                Rect(5, 11, 19, 21); Poly(false, 8, 11, 8, 3, 16, 3, 16, 11); Line(12, 15, 12, 17); break;
            case Glyph.Volume:
                Poly(true, 3, 9, 7, 9, 13, 4, 13, 20, 7, 15, 3, 15); Line(16, 9, 16, 15); Line(19, 6, 19, 18); break;
            case Glyph.VolumeOff:
                Poly(true, 3, 9, 7, 9, 13, 4, 13, 20, 7, 15, 3, 15); Line(16, 9, 22, 15); Line(22, 9, 16, 15); break;
            case Glyph.Effects:
                Line(12, 2, 12, 9); Line(12, 15, 12, 22); Line(2, 12, 9, 12); Line(15, 12, 22, 12); break;
            case Glyph.Person:
                Rect(8, 4, 16, 12); Poly(false, 4, 21, 4, 16, 20, 16, 20, 21); break;
            case Glyph.Globe:
                Arc(12, 12, 9, 0, 360, 28); Line(3, 12, 21, 12); Arc(12, 12, 9, 0, 0, 1);
                Ellipse(12, 12, 4, 9, 20); break;
            case Glyph.Plus:
                Line(12, 4, 12, 20); Line(4, 12, 20, 12); break;
            case Glyph.Ad:
                Rect(3, 5, 21, 19); Triangle(10, 9, 10, 15, 15, 12); break;
            case Glyph.Play:
                Triangle(6, 3, 6, 21, 21, 12); break;
            case Glyph.Block:
                Arc(12, 12, 9, 0, 360, 28); Line(6, 6, 18, 18); break;
            case Glyph.Down:
                Poly(false, 6, 9, 12, 15, 18, 9); break;
            case Glyph.Hand:
                // Pointing hand: index finger up, three folded fingers, palm and thumb.
                Poly(true, 9, 3, 12, 3, 12, 10, 21, 10, 21, 16, 18, 21, 11, 21, 5, 15, 7, 13, 9, 15); Line(15, 10, 15, 13); Line(18, 10, 18, 13); break;
            case Glyph.Offline:
                Arc(12, 21, 15, 52, 128, 10); Arc(12, 21, 10, 50, 130, 8); Arc(12, 21, 5, 45, 135, 6); Rect(11.5f, 20.5f, 12.5f, 21.5f); Line(4, 4, 20, 20); break;
            case Glyph.Google:
                Arc(12, 12, 8, 45, 360, 26); Line(20, 12, 13, 12); break;
            case Glyph.Check:
                Poly(false, 4, 12, 10, 18, 20, 6); break;
            case Glyph.Ring:
                Arc(12, 12, 10, 0, 360, 36); break;
            case Glyph.User:
                Arc(12, 8, 4, 0, 360, 20); Arc(12, 22, 8, 0, 180, 18); break;
        }
        mesh = null;
    }

    private Vector2 P(float x, float y) => new Vector2(box.xMin + box.width * x / 24f, box.yMax - box.height * y / 24f);
    private float W => stroke * Mathf.Min(box.width, box.height) / 24f;

    private void Line(float x0, float y0, float x1, float y1)
    {
        Vector2 a = P(x0, y0), b = P(x1, y1), d = b - a;
        if (d.sqrMagnitude < 1e-6f) return;
        d.Normalize();
        float h = W * .5f;
        Vector2 n = new Vector2(-d.y, d.x) * h;
        a -= d * h; b += d * h;
        Quad(a - n, a + n, b + n, b - n);
    }

    private void Poly(bool closed, params float[] xy)
    {
        for (int i = 0; i + 3 < xy.Length; i += 2) Line(xy[i], xy[i + 1], xy[i + 2], xy[i + 3]);
        if (closed && xy.Length >= 4) Line(xy[xy.Length - 2], xy[xy.Length - 1], xy[0], xy[1]);
    }

    private void Rect(float x0, float y0, float x1, float y1) => Poly(true, x0, y0, x1, y0, x1, y1, x0, y1);

    private void Arc(float cx, float cy, float r, float from, float to, int steps)
    {
        if (steps < 2 || Mathf.Approximately(from, to)) return;
        float px = cx + r * Mathf.Cos(from * Mathf.Deg2Rad), py = cy - r * Mathf.Sin(from * Mathf.Deg2Rad);
        for (int i = 1; i <= steps; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
            float x = cx + r * Mathf.Cos(a), y = cy - r * Mathf.Sin(a);
            Line(px, py, x, y); px = x; py = y;
        }
    }

    private void Ellipse(float cx, float cy, float rx, float ry, int steps)
    {
        float px = cx + rx, py = cy;
        for (int i = 1; i <= steps; i++)
        {
            float a = 2f * Mathf.PI * i / steps;
            float x = cx + rx * Mathf.Cos(a), y = cy - ry * Mathf.Sin(a);
            Line(px, py, x, y); px = x; py = y;
        }
    }

    private void Triangle(float x0, float y0, float x1, float y1, float x2, float y2)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(P(x0, y0), color, Vector2.zero);
        mesh.AddVert(P(x1, y1), color, Vector2.zero);
        mesh.AddVert(P(x2, y2), color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero); mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start + 2, start + 3, start);
    }
}

/// <summary>Dims a button's graphics while it is held. No highlight boxes.</summary>
public sealed class CursorDashPressFeedback : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    private CanvasGroup group;
    private float rest = 1f;
    private bool held;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData data)
    {
        var selectable = GetComponent<Selectable>();
        if (held || selectable != null && !selectable.IsInteractable()) return;
        CursorDashAudio.Play(SoundCue.Tap);
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group == null) return;
        rest = group.alpha; group.alpha = rest * .55f; held = true;
    }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData data) => Release();
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData data) => Release();
    private void OnDisable() => Release();
    private void Release() { if (!held) return; held = false; if (group != null) group.alpha = rest; }
}
