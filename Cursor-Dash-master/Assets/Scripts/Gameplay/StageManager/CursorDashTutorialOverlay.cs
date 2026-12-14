using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Kit = CursorDashUiKit;

/// <summary>
/// Code-built tutorial presentation under the HUD: the checklist (top left), the hold-and-drag hand loop, the ghost's
/// halo, the hex laser path and the freeze-frame call ("직접 파괴" + a check button that plays the strike in slow motion).
/// No rules or completion state; the practice component decides when each piece appears.
/// </summary>
public sealed class CursorDashTutorialOverlay : System.IDisposable
{
    public enum Chapter { Move, Circle, Hex, Ready }

    private const float HandLoop = 2.7f, HandPress = .35f, HandRelease = 1.8f, HandFade = 2.15f;
    private const float BadgeTop = 312f, RowGap = 28f, HandY = -192f, CheckSize = 44f;
    private const int HandSamples = 48;
    private const int DashCount = 44;

    // One checklist row: two square cells that merge into one checked square, the name, and a strike line.
    private sealed class Row
    {
        public RectTransform rect, merged, strike; public CursorDashBox[] cellEdge = new CursorDashBox[2], cellFill = new CursorDashBox[2];
        public RectTransform[] cell = new RectTransform[2]; public CursorDashBox mergedFill; public CursorDashLineIcon check;
        public TextMeshProUGUI label; public float[] filled = new float[2]; public float doneAge = -1, cur, nudge = -1;
    }


    private readonly RectTransform parent, safe, design;
    private readonly CanvasGroup group, list, readyGroup, handGroup, moment;
    private readonly CursorDashViewFonts fonts = new CursorDashViewFonts();
    private readonly Row[] rows = new Row[3];
    private readonly TextMeshProUGUI ready, callTitle;
    private readonly RectTransform hand, handRing, call, checkRect, checkFill;
    private readonly CursorDashBox checkFillBox; private readonly CursorDashLineIcon checkIcon;
    private readonly RectTransform[] handTrail = new RectTransform[HandSamples - 1];
    private readonly CursorDashBox[] handTrailFill = new CursorDashBox[HandSamples - 1];
    private readonly Vector2[] handPath = new Vector2[HandSamples]; private readonly float[] handAlong = new float[HandSamples];
    private readonly CursorDashLineIcon handIcon, ringIcon;
    private readonly CursorDashRingLine ghostHalo, crossRing;
    private readonly CursorDashRingLine[] turnRings = new CursorDashRingLine[2];
    private readonly RectTransform[] dashes = new RectTransform[DashCount];
    private readonly CursorDashBox[] dashBoxes = new CursorDashBox[DashCount];
    private readonly Button okButton;
    private Canvas canvas;
    private Rect previousSafe; private Vector2 previousSize; private string language;
    private float handClock, handShown, readyBlend, readyAge, listShown, momentBlend, turnAge = -1, clock;
    private bool momentOn; private UnityAction momentTap; private Vector2 momentWorld; private float momentWorldRadius, tapAge = -1;
    private readonly CursorDashRingLine tapRing;
    private Chapter shownChapter = (Chapter)(-1);

    public CursorDashTutorialOverlay(RectTransform layer)
    {
        parent = layer;
        if (parent == null) return;
        safe = Kit.Rect("Tutorial overlay", parent, Vector2.zero, Vector2.zero, Vector2.zero);
        group = safe.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
        design = Kit.Rect("Frame", safe, new Vector2(.5f, .5f), Vector2.zero, new Vector2(Kit.FrameWidth, Kit.FrameHeight));

        // Board aids first (drawn under the checklist and the freeze call).
        var pathRoot = Kit.Rect("Laser path", design, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        for (int i = 0; i < DashCount; i++)
        {
            dashes[i] = Kit.Rect("Dash", pathRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 2.5f));
            dashBoxes[i] = dashes[i].gameObject.AddComponent<CursorDashBox>(); dashBoxes[i].raycastTarget = false; dashBoxes[i].color = Color.clear;
        }
        crossRing = Ring("Path crossing", pathRoot, 22, 2.5f);
        ghostHalo = Ring("Ghost halo", design, 44, 2f);
        for (int i = 0; i < turnRings.Length; i++) turnRings[i] = Ring("Your turn ring", design, 40, 2f);

        var listRoot = Kit.Rect("Checklist", design, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        list = listRoot.gameObject.AddComponent<CanvasGroup>(); list.alpha = 0;
        for (int i = 0; i < rows.Length; i++) rows[i] = NewRow(listRoot, i);
        var readyRoot = Kit.Rect("Ready", design, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        readyGroup = readyRoot.gameObject.AddComponent<CanvasGroup>(); readyGroup.alpha = 0;
        // Plain text, no box: "Ready!" slides in where the checklist was, then swishes away.
        ready = Kit.Label("Ready", readyRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 30), 20, TextAlignmentOptions.MidlineLeft, Kit.Ink, fonts, CursorDashTypography.Bold);
        ready.fontStyle = FontStyles.Italic; ready.overflowMode = TextOverflowModes.Overflow;

        var handRoot = Kit.Rect("Hold and drag", design, new Vector2(.5f, .5f), new Vector2(0, HandY), new Vector2(200, 80));
        handGroup = handRoot.gameObject.AddComponent<CanvasGroup>(); handGroup.alpha = 0;
        BuildHandPath();
        for (int i = 0; i < handTrail.Length; i++)
        {
            handTrail[i] = Kit.Rect("Drag trail", handRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(0, 4));
            handTrailFill[i] = Kit.Fill(handTrail[i], Color.clear, "Line");
        }
        ringIcon = Kit.Icon("Press ring", handRoot, new Vector2(.5f, .5f), Vector2.zero, 40, CursorDashLineIcon.Glyph.Ring, Kit.Ink);
        handRing = ringIcon.rectTransform;
        handIcon = Kit.Icon("Hand", handRoot, new Vector2(.5f, .5f), Vector2.zero, 48, CursorDashLineIcon.Glyph.Hand, Kit.Ink);
        hand = handIcon.rectTransform;

        // Freeze-frame: the board is darkened in the world (the ghost and its node stay lit); here only the call and a check button.
        var momentRoot = Kit.Stretch("Moment", design);
        moment = momentRoot.gameObject.AddComponent<CanvasGroup>(); moment.ignoreParentGroups = true; moment.alpha = 0; moment.blocksRaycasts = false; moment.interactable = false;
        call = Kit.Rect("Call", momentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, CheckSize));
        callTitle = Label("Title", call, Vector2.zero, new Vector2(200, 26), 18, Kit.Ink, CursorDashTypography.Bold, TextAlignmentOptions.MidlineLeft);
        callTitle.enableAutoSizing = false; callTitle.rectTransform.pivot = new Vector2(0, .5f);
        OutlineCall();
        // One tap: the square fills into the checklist's filled check with a small pop and a ring, then the call fades
        // while the strike plays in slow motion.
        okButton = Kit.Hit("Check", call, new Vector2(.5f, .5f), Vector2.zero, Vector2.one * (CheckSize + 12), TapMoment);
        checkRect = Kit.Rect("Square", okButton.transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.one * CheckSize);
        checkFill = Kit.Rect("Progress", checkRect, new Vector2(.5f, 0), Vector2.zero, new Vector2(CheckSize, 0));
        checkFill.pivot = new Vector2(.5f, 0);
        checkFillBox = Kit.Fill(checkFill, new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .32f), "Fill");
        Kit.Border(checkRect, Kit.Ink, 2f, "Edge");
        checkIcon = Kit.Icon("Check", checkRect, new Vector2(.5f, .5f), Vector2.zero, 26, CursorDashLineIcon.Glyph.Check, Kit.Ink);
        tapRing = Ring("Tap ring", okButton.transform, CheckSize, 2f); tapRing.color = Color.clear;
        Fit();
    }

    private static CursorDashRingLine Ring(string name, Transform root, float size, float thickness)
    {
        var rect = Kit.Rect(name, root, new Vector2(.5f, .5f), Vector2.zero, Vector2.one * size);
        rect.gameObject.AddComponent<CanvasRenderer>();
        var ring = rect.gameObject.AddComponent<CursorDashRingLine>(); ring.Thickness = thickness; ring.color = Color.clear; ring.raycastTarget = false;
        return ring;
    }

    private Row NewRow(RectTransform root, int index)
    {
        float left = -Kit.FrameWidth * .5f + Kit.EdgeMargin;
        var row = new Row { rect = Kit.Rect("Row " + index, root, new Vector2(.5f, .5f), new Vector2(left, BadgeTop - index * RowGap), new Vector2(0, RowGap)) };
        for (int i = 0; i < 2; i++)
        {
            row.cell[i] = Kit.Rect("Cell", row.rect, new Vector2(.5f, .5f), new Vector2(5 + 14 * i, 0), new Vector2(10, 10));
            row.cellFill[i] = Kit.Fill(row.cell[i], Color.clear, "Fill");
            row.cellEdge[i] = Kit.Border(row.cell[i], Kit.Ink, 1.5f, "Edge");
        }
        row.merged = Kit.Rect("Checked", row.rect, new Vector2(.5f, .5f), new Vector2(12, 0), new Vector2(14, 14));
        row.mergedFill = Kit.Fill(row.merged, Kit.Ink, "Fill");
        row.check = Kit.Icon("Check", row.merged, new Vector2(.5f, .5f), Vector2.zero, 12, CursorDashLineIcon.Glyph.Check, Kit.Dark);
        row.merged.localScale = Vector3.zero;
        row.label = Label("Name", row.rect, new Vector2(34 + 110, 0), new Vector2(220, RowGap), 13, Kit.Dim, CursorDashTypography.Bold, TextAlignmentOptions.MidlineLeft);
        row.label.enableAutoSizing = false; row.label.rectTransform.pivot = new Vector2(0, .5f);
        row.strike = Kit.Rect("Strike", row.label.rectTransform, new Vector2(0, .5f), Vector2.zero, new Vector2(0, 2));
        row.strike.pivot = new Vector2(0, .5f);
        Kit.Fill(row.strike, Kit.Ink, "Line");
        return row;
    }

    private TextMeshProUGUI Label(string name, Transform root, Vector2 position, Vector2 size, float fontSize, Color color, TMP_FontAsset font, TextAlignmentOptions align)
    {
        var label = Kit.Label(name, root, new Vector2(.5f, .5f), position, size, fontSize, align, color, fonts, font);
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    private static string L(string ko, string en, string ja, string zh) => Kit.T(ko, en, ja, zh);

    // The freeze call keeps a dark outline on its own material copy. TMP's outlineWidth would reuse the instance made from
    // the previous font (wrong atlas), so after a font swap the outline material is rebuilt from the bound font's material;
    // otherwise the call draws nothing once Japanese/Chinese copy is bound.
    private Material callMaterial;
    private int callKind;
    private void OutlineCall()
    {
        var source = callTitle.fontSharedMaterial;
        if (source == null || source == callMaterial) return;
        if (callMaterial != null) Object.Destroy(callMaterial);
        callMaterial = new Material(source) { hideFlags = HideFlags.HideAndDontSave, name = source.name + " (call outline)" };
        callMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, .16f);
        callMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(0x0C, 0x08, 0x16, 0xFF));
        callTitle.fontSharedMaterial = callMaterial;
    }
    private static string Smash => L("직접 파괴", "Smash it", "直接破壊", "直接击碎");
    private static string Reflect => L("잔상으로 반사", "Reflect it", "残像で反射", "用残影反射");

    private void Fit()
    {
        var area = Screen.safeArea;
        if (area == previousSafe && parent.rect.size == previousSize) return;
        previousSafe = area; previousSize = parent.rect.size;
        Kit.FitSafeArea(parent, safe, design);
    }

    /// <summary>Per frame (unscaled). <paramref name="pressed"/> hides the hand; <paramref name="moved"/> is 0..1 of the move goal.</summary>
    public void Present(Chapter chapter, float moved, int circleWins, int hexWins, bool pressed, bool playing,
        CursorDashGhostDemonstration ghost, float fade, float dt)
    {
        if (safe == null) return;
        Fit();
        clock += dt;
        group.alpha = Mathf.Clamp01(fade);
        if (canvas == null) canvas = design.GetComponentInParent<Canvas>();
        if (language != CursorDashTuning.MenuLanguage || shownChapter != chapter) Relabel(chapter);

        // Checklist: slides in once, then each row fills its cells; a finished row merges them into a check and is struck through.
        listShown = Mathf.MoveTowards(listShown, 1, dt / .3f);
        int[] progress = { moved >= 1 || chapter > Chapter.Move ? 2 : moved >= .5f ? 1 : 0, chapter > Chapter.Circle ? 2 : circleWins, chapter > Chapter.Hex ? 2 : hexWins };
        for (int i = 0; i < rows.Length; i++) PresentRow(rows[i], i, chapter, progress[i], dt);
        list.transform.localPosition = new Vector3(-16 * (1 - Kit.EaseOut(listShown)), 0, 0);

        // Ready: the checklist steps back, "Ready!" slides in (0.25 s), holds, then swishes off to the right (0.3 s).
        readyBlend = Mathf.MoveTowards(readyBlend, chapter == Chapter.Ready ? 1 : 0, dt / .25f);
        readyAge = chapter == Chapter.Ready ? readyAge + dt : 0f;
        float r = Kit.Smooth(readyBlend), swish = Kit.Smooth((readyAge - 1.2f) / .3f);
        list.alpha = listShown * (1 - r) * (1 - .65f * Kit.Smooth(momentBlend)); readyGroup.alpha = r * (1 - swish);
        ready.rectTransform.anchoredPosition = new Vector2(-Kit.FrameWidth * .5f + Kit.EdgeMargin + 100 - 12 * (1 - r) + 46 * swish * swish, BadgeTop);

        PresentHand(chapter == Chapter.Move && playing && !pressed, dt);
        PresentGhost(ghost);
        PresentPaths();
        PresentTurn(dt);
        PresentMoment(dt);
    }

    private void Relabel(Chapter chapter)
    {
        language = CursorDashTuning.MenuLanguage; shownChapter = chapter;
        // Japanese/Chinese copy uses the regional menu font; Korean/English keep the game font.
        var font = Kit.RegionalFont(language) ?? CursorDashTypography.Bold;
        string[] names = { L("끌어서 이동", "Drag to move", "ドラッグで移動", "拖动移动"), Smash, Reflect };
        for (int i = 0; i < rows.Length; i++) { fonts.Bind(rows[i].label, font); rows[i].label.text = names[i]; }
        fonts.Bind(ready, font); fonts.Bind(callTitle, font); OutlineCall();
        callTitle.text = callKind == 0 ? Smash : Reflect;
        ready.text = L("준비 완료!", "Ready!", "準備完了！", "准备完毕！");
    }

    private void PresentRow(Row row, int index, Chapter chapter, int filled, float dt)
    {
        bool done = (int)chapter > index, current = (int)chapter == index;
        row.cur = Mathf.MoveTowards(row.cur, current ? 1 : 0, dt / .2f);
        if (done && row.doneAge < 0) row.doneAge = 0; else if (!done) row.doneAge = -1;
        float t = row.doneAge < 0 ? -1 : row.doneAge += dt;
        // Fill → merge (cells slide together and fade) → the checked square pops in → strike line.
        float merge = t < 0 ? 0 : Kit.Smooth((t - .12f) / .18f), pop = t < 0 ? 0 : Mathf.Clamp01((t - .3f) / .2f);
        float strike = t < 0 ? 0 : Kit.EaseOut((t - .3f) / .25f), dim = t < 0 ? 0 : Kit.Smooth((t - .45f) / .2f);
        for (int i = 0; i < 2; i++)
        {
            float target = filled > i || done ? 1 : 0;
            row.filled[i] = Mathf.MoveTowards(row.filled[i], target, dt / .12f);
            float popScale = row.filled[i] > 0 && row.filled[i] < 1 ? 1 + .35f * Mathf.Sin(row.filled[i] * Mathf.PI) : 1;
            float edgeAlpha = current || done ? 1 : .4f;
            row.cellFill[i].color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, row.filled[i]);
            row.cellEdge[i].color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, edgeAlpha);
            row.cell[i].anchoredPosition = new Vector2(Mathf.Lerp(5 + 14 * i, 12, merge), 0);
            row.cell[i].localScale = Vector3.one * popScale * Mathf.Lerp(1, .6f, merge);
            row.cellFill[i].canvasRenderer.SetAlpha(1 - merge); row.cellEdge[i].canvasRenderer.SetAlpha(1 - merge);
        }
        float grow = pop <= 0 ? 0 : 1 + 1.6f * Mathf.Pow(pop - 1, 3) + .6f * Mathf.Pow(pop - 1, 2); // back-out overshoot
        row.merged.localScale = Vector3.one * grow;
        row.check.color = new Color(Kit.Dark.r, Kit.Dark.g, Kit.Dark.b, Mathf.Clamp01((t - .38f) / .16f));
        // Current row reads larger and brighter; the others stay small and quiet.
        float nudge = row.nudge < 0 ? 0 : Mathf.Sin(Mathf.Clamp01(row.nudge / .45f) * Mathf.PI);
        if (row.nudge >= 0) { row.nudge += dt; if (row.nudge > .45f) row.nudge = -1; }
        row.label.fontSize = Mathf.Lerp(13, 16, row.cur);
        float alpha = Mathf.Lerp(Mathf.Lerp(.62f, 1, row.cur), .5f, dim);
        row.label.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, alpha);
        row.label.rectTransform.localScale = Vector3.one * (1 + .1f * nudge);
        row.label.rectTransform.anchoredPosition = new Vector2(34, 0);
        float width = row.label.GetPreferredValues(row.label.text, 400, RowGap).x;
        row.strike.anchoredPosition = new Vector2(-2, -1);
        row.strike.sizeDelta = new Vector2((width + 4) * strike, 2);
        row.strike.gameObject.SetActive(strike > 0);
    }

    // Press, drag right, lift, rest. Shown only while the player is not touching; every new showing starts from the press.
    private void PresentHand(bool show, float dt)
    {
        if (show && handShown <= 0) handClock = 0;
        handShown = Mathf.MoveTowards(handShown, show ? 1 : 0, dt / (show ? .2f : .1f));
        handGroup.alpha = handShown;
        if (handShown <= 0) return;
        handClock = (handClock + dt) % HandLoop;
        float t = handClock;
        float appear = Kit.Smooth(t / .2f), leave = 1 - Kit.Smooth((t - HandRelease) / (HandFade - HandRelease));
        float press = t < HandPress ? Kit.Smooth(t / HandPress) : t < HandRelease ? 1 : 1 - Kit.Smooth((t - HandRelease) / .2f);
        float drag = Mathf.Clamp01((t - HandPress) / (HandRelease - HandPress));
        drag = drag < .5f ? 2 * drag * drag : 1 - Mathf.Pow(-2 * drag + 2, 2) * .5f;
        // The fingertip runs along a hooked curve: up and across, then curling back down (a "turn" gesture).
        float travelled = drag * handAlong[HandSamples - 1];
        Vector2 tip = HandPoint(travelled), handOffset = new Vector2(3f, -18f);
        hand.anchoredPosition = tip + handOffset + new Vector2(0, -4 * press);
        hand.localScale = Vector3.one * Mathf.Lerp(1f, .9f, press);
        handIcon.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, appear * leave);
        float ripple = Mathf.Clamp01((t - HandPress * .6f) / .5f);
        handRing.anchoredPosition = handPath[0];
        handRing.localScale = Vector3.one * Mathf.Lerp(.4f, 1.3f, ripple);
        ringIcon.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, t < HandPress * .6f ? 0 : .7f * (1 - ripple));
        float trailAlpha = .35f * leave * Mathf.Min(1, press * 2);
        for (int i = 0; i < handTrail.Length; i++)
        {
            float from = handAlong[i], to = Mathf.Min(handAlong[i + 1], travelled);
            if (to <= from) { handTrailFill[i].color = Color.clear; continue; }
            Vector2 a = handPath[i], b = HandPoint(to), d = b - a;
            handTrail[i].anchoredPosition = (a + b) * .5f; handTrail[i].sizeDelta = new Vector2(d.magnitude + 3, 4);
            handTrail[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            handTrailFill[i].color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, trailAlpha);
        }
    }

    // Catmull-Rom through hand-drawn points (from the reference sketch), resampled by arc length.
    private void BuildHandPath()
    {
        Vector2[] k = { new Vector2(-68, -12), new Vector2(-34, 6), new Vector2(4, 22), new Vector2(42, 30), new Vector2(62, 22), new Vector2(68, 4), new Vector2(62, -12), new Vector2(46, -30) };
        for (int i = 0; i < HandSamples; i++)
        {
            float u = i / (float)(HandSamples - 1) * (k.Length - 1); int s = Mathf.Min(k.Length - 2, (int)u); float f = u - s;
            Vector2 p0 = k[Mathf.Max(0, s - 1)], p1 = k[s], p2 = k[s + 1], p3 = k[Mathf.Min(k.Length - 1, s + 2)];
            handPath[i] = .5f * (2 * p1 + (-p0 + p2) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f + (-p0 + 3 * p1 - 3 * p2 + p3) * f * f * f);
            handAlong[i] = i == 0 ? 0 : handAlong[i - 1] + Vector2.Distance(handPath[i - 1], handPath[i]);
        }
    }

    private Vector2 HandPoint(float along)
    {
        for (int i = 1; i < HandSamples; i++)
            if (handAlong[i] >= along) return Vector2.Lerp(handPath[i - 1], handPath[i], Mathf.InverseLerp(handAlong[i - 1], handAlong[i], along));
        return handPath[HandSamples - 1];
    }

    private Vector2 ToLocal(Vector2 world)
    {
        var board = Camera.main;
        if (board == null || canvas == null) return Vector2.zero;
        return Kit.Local(design, board.WorldToScreenPoint(world), canvas) - design.rect.center;
    }
    private float ToLocalLength(Vector2 world, float length) => (ToLocal(world + Vector2.right * length) - ToLocal(world)).magnitude;

    // The ghost carries a pulsing halo and a small "예시" tag behind its heading, so it is never read as background.
    private void PresentGhost(CursorDashGhostDemonstration ghost)
    {
        float a = ghost == null || !ghost.Running ? 0 : Mathf.Clamp01(ghost.Opacity);
        var ink = CursorDashGhostDemonstration.GhostInk;
        if (LessonDone) a = 0;
        if (a <= 0) { ghostHalo.color = Color.clear; return; }
        Vector2 head = ToLocal(ghost.Head);
        float pulse = .5f + .5f * Mathf.Sin(clock * 7f);
        ghostHalo.rectTransform.anchoredPosition = head;
        ghostHalo.rectTransform.sizeDelta = Vector2.one * (44 + 6 * pulse);
        ghostHalo.color = new Color(ink.r, ink.g, ink.b, a * (.45f + .3f * pulse));
    }

    // Tutorial hexes show where their laser will go: a marching dashed line to the Nexus. Where the relevant trail
    // crosses it, a ring marks the spot and the path beyond it dims.
    private void PresentPaths()
    {
        int used = 0; bool ringShown = false;
        var stage = StageManager.instance;
        if (stage != null && stage.NodeCreator != null && stage.IsPlaying && !(stage.Practice?.Completing ?? true))
        {
            foreach (var node in stage.NodeCreator.TutorialPool)
            {
                if (!(node is ArrowNode hex) || !hex.gameObject.activeSelf || hex.Phase != Node.NodePhase.Preparing && hex.Phase != Node.NodePhase.Warning) continue;
                // After the lesson the ghost's own hexes drop their path: only the player's hexes show where to cross.
                if (hex.Demonstration != null && (!hex.Demonstration.Running || LessonDone)) continue;
                Vector2 origin = hex.transform.position, end = CursorDashGhostDemonstration.LaserEnd(hex);
                var trail = hex.Demonstration != null ? hex.Demonstration.Trail : PlayerCharacterAfterImage.instance;
                Vector2 contact = end; bool crossed = trail != null && trail.TryBlockBeam(origin, end, .05f, out contact);
                Vector2 a = ToLocal(origin), b = ToLocal(end), c = crossed ? ToLocal(contact) : b;
                Vector2 dir = b - a; float length = dir.magnitude; if (length < 1) continue; dir /= length;
                float start = ToLocalLength(origin, hex.TutorialFootprint) + 4, cross = crossed ? Vector2.Dot(c - a, dir) : length;
                float soon = Mathf.Clamp01(1 - CursorDashGhostDemonstration.SecondsToFire(hex) / 1f);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, offset = Time.time * 30f % 15f;
                for (float s = start + offset - 15; s < length && used < DashCount; s += 15)
                {
                    float from = Mathf.Max(s, start), to = Mathf.Min(s + 8, length);
                    if (to <= from) continue;
                    var dash = dashes[used]; var box = dashBoxes[used++];
                    dash.anchoredPosition = a + dir * ((from + to) * .5f);
                    dash.sizeDelta = new Vector2(to - from, 2.5f); dash.localRotation = Quaternion.Euler(0, 0, angle);
                    float alpha = crossed ? ((from + to) * .5f < cross ? .95f : .2f) : .5f + .45f * soon;
                    box.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, alpha);
                }
                if (crossed && !ringShown) { ringShown = true; crossRing.rectTransform.anchoredPosition = c; crossRing.color = Kit.Ink; }
            }
        }
        for (int i = used; i < DashCount; i++) dashBoxes[i].color = Color.clear;
        if (!ringShown) crossRing.color = Color.clear;
    }

    /// <summary>The player's turn, without a banner: two rings pulse from the player's cursor and the current row flashes once.</summary>
    public void YourTurn()
    {
        if (safe == null) return;
        turnAge = 0;
        foreach (var row in rows) if (row.cur > .5f) row.nudge = 0;
    }

    private void PresentTurn(float dt)
    {
        var player = PlayerCharacterController.instance;
        for (int i = 0; i < turnRings.Length; i++)
        {
            float t = turnAge < 0 ? -1 : (turnAge - .3f * i) / .5f;
            if (t < 0 || t > 1 || player == null) { turnRings[i].color = Color.clear; continue; }
            turnRings[i].rectTransform.anchoredPosition = ToLocal(player.transform.position);
            turnRings[i].rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(28, 80, Kit.EaseOut(t));
            turnRings[i].color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, 1 - t);
        }
        if (turnAge >= 0) { turnAge += dt; if (turnAge > 1) turnAge = -1; }
    }

    /// <summary>True once this chapter's explained moment is finished: the ghost loses its halo and its hexes their path.</summary>
    public bool LessonDone { get; set; }

    /// <summary>Freeze-frame call: the world is already easing to a stop; <paramref name="tap"/> runs once on the check.</summary>
    public void ShowMoment(int kind, Vector2 focusWorld, float focusWorldRadius, UnityAction tap)
    {
        if (safe == null) { tap?.Invoke(); return; }
        momentOn = true; momentTap = tap; tapAge = -1;
        momentWorld = focusWorld; momentWorldRadius = focusWorldRadius;
        callKind = kind; callTitle.text = kind == 0 ? Smash : Reflect;
        moment.blocksRaycasts = true; moment.interactable = true;
        EventSystem.current?.SetSelectedGameObject(null);
    }

    /// <summary>The check: feedback here, then the caller plays the strike.</summary>
    public void TapMoment()
    {
        if (safe == null || !momentOn || tapAge >= 0) return;
        tapAge = 0; moment.blocksRaycasts = false; moment.interactable = false;
        var tap = momentTap; momentTap = null; tap?.Invoke();
    }

    public void HideMoment()
    {
        if (safe == null) return;
        momentOn = false; momentTap = null; moment.blocksRaycasts = false; moment.interactable = false;
    }

    public bool MomentShown => momentOn;

    private void PresentMoment(float dt)
    {
        momentBlend = Mathf.MoveTowards(momentBlend, momentOn ? 1 : 0, dt / .2f);
        moment.alpha = Kit.Smooth(momentBlend) * group.alpha;
        if (momentBlend <= 0) return;
        Vector2 focus = ToLocal(momentWorld); float radius = Mathf.Max(36, ToLocalLength(momentWorld, momentWorldRadius));
        // The call sits beside the lit ghost and node, on the side with more room: text, then the check button.
        float textWidth = Mathf.Ceil(callTitle.GetPreferredValues(callTitle.text, 400, 34).x), gap = 12, width = textWidth + gap + CheckSize;
        float side = focus.x < 0 ? 1 : -1;
        float left = side > 0 ? focus.x + radius + 14 : focus.x - radius - 14 - width;
        left = Mathf.Clamp(left, -Kit.FrameWidth * .5f + 14, Kit.FrameWidth * .5f - 14 - width);
        float y = Mathf.Clamp(focus.y, -Kit.FrameHeight * .5f + 90, BadgeTop - RowGap * 3 - 30);
        call.sizeDelta = new Vector2(width, CheckSize);
        call.anchoredPosition = new Vector2(left + width * .5f, y - 8 * (1 - Kit.EaseOut(momentBlend)));
        callTitle.rectTransform.anchoredPosition = new Vector2(-width * .5f, 0);
        okButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(width * .5f - CheckSize * .5f, 0);
        // Waiting: a slow breath. Tapped: fills to the solid check in 0.12 s with a pop and a ring, then the call fades out
        // (0.35-0.7 s) while the strike plays.
        float fill = 0, pop = 0, leave = 0;
        if (tapAge >= 0)
        {
            tapAge += dt;
            fill = Kit.EaseOut(Mathf.Clamp01(tapAge / .12f));
            pop = Mathf.Sin(Mathf.Clamp01(tapAge / .28f) * Mathf.PI);
            leave = Kit.Smooth((tapAge - .35f) / .35f);
            if (leave >= 1) momentOn = false;
            float ring = Mathf.Clamp01(tapAge / .45f);
            tapRing.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(CheckSize, CheckSize * 2.1f, Kit.EaseOut(ring));
            tapRing.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, ring >= 1 ? 0 : .8f * (1 - ring));
        }
        else tapRing.color = Color.clear;
        moment.alpha *= 1 - leave;
        checkFill.sizeDelta = new Vector2(CheckSize, CheckSize * fill);
        checkFillBox.color = Kit.Ink;
        checkIcon.color = Color.Lerp(Kit.Ink, Kit.Dark, fill);
        float breath = tapAge >= 0 ? 0 : .5f + .5f * Mathf.Sin(clock * 4f);
        checkRect.localScale = Vector3.one * (1 + .05f * breath + .14f * pop);
    }

    public void Dispose()
    {
        if (safe != null) Object.Destroy(safe.gameObject);
        if (callMaterial != null) Object.Destroy(callMaterial);
        callMaterial = null;
        fonts.Dispose();
    }
}
