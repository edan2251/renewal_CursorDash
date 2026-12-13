using TMPro;
using UnityEngine;
using Kit = CursorDashUiKit;

/// <summary>
/// Code-built tutorial presentation under the HUD: chapter badges (top left), the hold-and-drag hand loop,
/// the instruction line with progress, and the ghost's caption. No input, rules or completion state.
/// </summary>
public sealed class CursorDashTutorialOverlay : System.IDisposable
{
    public enum Chapter { Move, Circle, Hex, Ready }

    private const float HandLoop = 2.4f, HandPress = .35f, HandRelease = 1.55f, HandFade = 1.9f, HandTravel = 56f;
    private const float PillHeight = 26f, PillGap = 8f, BadgeTop = 312f, LineY = -258f, HandY = -192f;
    private static readonly Color GhostInk = new Color32(0xC9, 0xCD, 0xD6, 0xFF);

    private sealed class Pill
    {
        public RectTransform rect; public CursorDashBox fill, edge; public TextMeshProUGUI label; public CursorDashLineIcon check;
        public float done, on, width;
    }

    private readonly RectTransform parent, safe, design;
    private readonly CanvasGroup group, badges, readyGroup, handGroup;
    private readonly CursorDashViewFonts fonts = new CursorDashViewFonts();
    private readonly Pill[] pills = new Pill[3];
    private readonly TextMeshProUGUI ready;
    private readonly TextMeshProUGUI line, caption;
    private readonly RectTransform dots, meter, hand, handRing, handTrail;
    private readonly CursorDashBox[] dotCells = new CursorDashBox[2];
    private readonly CursorDashBox meterFill, trailFill, captionBack;
    private Canvas canvas;
    private readonly CursorDashLineIcon handIcon, ringIcon;
    private Rect previousSafe; private Vector2 previousSize; private string language;
    private float handClock, handShown, readyBlend, readyAge, captionAlpha, lineAlpha = 1f;
    private Chapter shownChapter = (Chapter)(-1);
    private CursorDashGhostDemonstration.Action shownAction = (CursorDashGhostDemonstration.Action)(-1), pendingAction;
    private float pendingAge;

    public CursorDashTutorialOverlay(RectTransform layer)
    {
        parent = layer;
        if (parent == null) return;
        safe = Kit.Rect("Tutorial overlay", parent, Vector2.zero, Vector2.zero, Vector2.zero);
        group = safe.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
        design = Kit.Rect("Frame", safe, new Vector2(.5f, .5f), Vector2.zero, new Vector2(Kit.FrameWidth, Kit.FrameHeight));

        var badgeRoot = Kit.Rect("Chapters", design, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        badges = badgeRoot.gameObject.AddComponent<CanvasGroup>();
        for (int i = 0; i < pills.Length; i++) pills[i] = NewPill("Chapter " + i, badgeRoot);
        var readyRoot = Kit.Rect("Ready", design, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        readyGroup = readyRoot.gameObject.AddComponent<CanvasGroup>(); readyGroup.alpha = 0;
        // Plain text, no box: "Ready!" slides in where the chapters were, then swishes away.
        ready = Kit.Label("Ready", readyRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 30), 20, TextAlignmentOptions.MidlineLeft, Kit.Ink, fonts, CursorDashTypography.Bold);
        ready.fontStyle = FontStyles.Italic; ready.overflowMode = TextOverflowModes.Overflow;

        line = Label("Instruction", new Vector2(0, LineY), new Vector2(340, 30), 17, Kit.Ink);
        dots = Kit.Rect("Progress dots", design, new Vector2(.5f, .5f), new Vector2(0, LineY), new Vector2(22, 8));
        for (int i = 0; i < dotCells.Length; i++)
        {
            dotCells[i] = Kit.Rect("Dot", dots, new Vector2(.5f, .5f), new Vector2(-7 + 14 * i, 0), new Vector2(8, 8)).gameObject.AddComponent<CursorDashBox>();
            dotCells[i].raycastTarget = false;
        }
        meter = Kit.Rect("Move meter", design, new Vector2(.5f, .5f), new Vector2(0, LineY - 26), new Vector2(120, 4));
        Kit.Fill(meter, Kit.Faint, "Track");
        meterFill = Kit.Fill(meter, Kit.Ink, "Fill");
        meterFill.rectTransform.anchorMax = new Vector2(0, 1);

        var handRoot = Kit.Rect("Hold and drag", design, new Vector2(.5f, .5f), new Vector2(0, HandY), new Vector2(200, 80));
        handGroup = handRoot.gameObject.AddComponent<CanvasGroup>(); handGroup.alpha = 0;
        handTrail = Kit.Rect("Drag trail", handRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(0, 4));
        trailFill = Kit.Fill(handTrail, new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .35f), "Line");
        ringIcon = Kit.Icon("Press ring", handRoot, new Vector2(.5f, .5f), Vector2.zero, 40, CursorDashLineIcon.Glyph.Ring, Kit.Ink);
        handRing = ringIcon.rectTransform;
        handIcon = Kit.Icon("Hand", handRoot, new Vector2(.5f, .5f), Vector2.zero, 48, CursorDashLineIcon.Glyph.Hand, Kit.Ink);
        hand = handIcon.rectTransform;

        // A dark plate keeps the caption readable over nodes and trails.
        var plate = Kit.Rect("Ghost caption plate", design, new Vector2(.5f, .5f), Vector2.zero, new Vector2(100, 24));
        captionBack = plate.gameObject.AddComponent<CursorDashBox>(); captionBack.raycastTarget = false; captionBack.color = Color.clear;
        caption = Label("Ghost caption", Vector2.zero, new Vector2(220, 24), 14, GhostInk);
        caption.alpha = 0;
        Fit();
    }

    private Pill NewPill(string name, RectTransform root)
    {
        var pill = new Pill { rect = Kit.Rect(name, root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, PillHeight)) };
        pill.fill = Kit.Fill(pill.rect, Kit.Ink, "Fill");
        pill.edge = Kit.Border(pill.rect, Kit.Ink, 1.5f, "Edge");
        pill.check = Kit.Icon("Check", pill.rect, new Vector2(0, .5f), new Vector2(15, 0), 12, CursorDashLineIcon.Glyph.Check, Kit.Dark);
        pill.label = Kit.Label("Name", pill.rect, new Vector2(.5f, .5f), Vector2.zero, new Vector2(120, PillHeight), 13, TextAlignmentOptions.Center, Kit.Ink, fonts, CursorDashTypography.Bold);
        return pill;
    }

    private TextMeshProUGUI Label(string name, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var label = Kit.Label(name, design, new Vector2(.5f, .5f), position, size, fontSize, TextAlignmentOptions.Center, color, fonts, CursorDashTypography.Bold);
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    // The new tutorial copy is Korean/English; the bundled Japanese/Chinese menu fonts hold only menu glyphs.
    private static string L(string ko, string en) => CursorDashTuning.MenuLanguage == "ko" ? ko : en;

    private void Fit()
    {
        var area = Screen.safeArea;
        if (area == previousSafe && parent.rect.size == previousSize) return;
        previousSafe = area; previousSize = parent.rect.size;
        Kit.FitSafeArea(parent, safe, design);
    }

    /// <summary>Per frame. <paramref name="pressed"/> hides the hand; <paramref name="moved"/> is 0..1 of the move goal.</summary>
    public void Present(Chapter chapter, float moved, int circleWins, int hexWins, bool pressed, bool playing,
        CursorDashGhostDemonstration ghost, float fade, float dt)
    {
        if (safe == null) return;
        Fit();
        group.alpha = Mathf.Clamp01(fade);
        if (language != CursorDashTuning.MenuLanguage || shownChapter != chapter) Relabel(chapter);

        // Chapter badges: done = filled with a check, current = white line, next = faint.
        for (int i = 0; i < pills.Length; i++)
        {
            var pill = pills[i];
            float doneTarget = (int)chapter > i ? 1 : 0, onTarget = (int)chapter == i ? 1 : 0;
            pill.done = Mathf.MoveTowards(pill.done, doneTarget, dt / .25f);
            pill.on = Mathf.MoveTowards(pill.on, onTarget, dt / .25f);
            PaintPill(pill, pill.done, pill.on);
        }
        // Ready: the chapter badges step back, "Ready!" slides in (0.25 s), holds, then swishes off to the right (0.3 s).
        readyBlend = Mathf.MoveTowards(readyBlend, chapter == Chapter.Ready ? 1 : 0, dt / .25f);
        readyAge = chapter == Chapter.Ready ? readyAge + dt : 0f;
        float r = Kit.Smooth(readyBlend), swish = Kit.Smooth((readyAge - 1.2f) / .3f);
        badges.alpha = 1 - r; readyGroup.alpha = r * (1 - swish);
        ready.rectTransform.anchoredPosition = new Vector2(-Kit.FrameWidth * .5f + 20 + 100 - 12 * (1 - r) + 46 * swish * swish, BadgeTop);

        // Instruction with progress: a meter while moving, two dots for circles and hexes.
        bool lineShown = chapter != Chapter.Ready && playing;
        lineAlpha = Mathf.MoveTowards(lineAlpha, lineShown ? 1 : 0, dt / .25f);
        line.alpha = lineAlpha;
        int wins = chapter == Chapter.Circle ? circleWins : hexWins;
        bool showDots = chapter == Chapter.Circle || chapter == Chapter.Hex;
        dots.gameObject.SetActive(showDots && lineAlpha > 0);
        for (int i = 0; i < dotCells.Length; i++)
        {
            var c = i < wins ? Kit.Ink : new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .24f);
            c.a *= lineAlpha; dotCells[i].color = c;
        }
        float width = line.preferredWidth;
        line.rectTransform.anchoredPosition = new Vector2(showDots ? -16 : 0, LineY);
        dots.anchoredPosition = new Vector2(width * .5f - 16 + 10 + 11, LineY);
        meter.gameObject.SetActive(chapter == Chapter.Move && lineAlpha > 0);
        meterFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(moved), 1);
        meterFill.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, lineAlpha);

        PresentHand(chapter == Chapter.Move && playing && !pressed, dt);
        PresentCaption(chapter, ghost, dt);
    }

    private void Relabel(Chapter chapter)
    {
        language = CursorDashTuning.MenuLanguage; shownChapter = chapter; shownAction = (CursorDashGhostDemonstration.Action)(-1);
        string[] names = { L("이동", "Move"), L("원형", "Circle"), L("육각", "Hex") };
        float x = -Kit.FrameWidth * .5f + 20;
        for (int i = 0; i < pills.Length; i++)
        {
            pills[i].label.text = names[i];
            x = PlacePill(pills[i], x, true) + PillGap;
        }
        ready.text = L("준비 완료!", "Ready!");
        line.text = chapter == Chapter.Move ? L("누른 채 끌어서 이동", "Hold and drag to move") :
            chapter == Chapter.Circle ? L("원형 노드 파괴하기", "Destroy circle nodes") :
            chapter == Chapter.Hex ? L("커서 꼬리로 레이저 막기", "Block the laser with your tail") : "";
    }

    // Every pill reserves room for the check, so a finished chapter does not change width.
    private static float PlacePill(Pill pill, float left, bool withCheck)
    {
        float text = Mathf.Ceil(pill.label.GetPreferredValues(pill.label.text, 200, PillHeight).x);
        pill.width = text + 20 + (withCheck ? 16 : 0);
        pill.rect.sizeDelta = new Vector2(pill.width, PillHeight);
        pill.rect.anchoredPosition = new Vector2(left + pill.width * .5f, BadgeTop);
        pill.label.rectTransform.sizeDelta = new Vector2(text + 4, PillHeight);
        pill.label.rectTransform.anchoredPosition = Vector2.zero;
        pill.check.rectTransform.anchoredPosition = new Vector2(16, 0);
        return left + pill.width;
    }

    private static void PaintPill(Pill pill, float done, float on)
    {
        var faint = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .24f);
        var quiet = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .4f);
        pill.fill.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, done);
        pill.edge.color = Color.Lerp(faint, Kit.Ink, Mathf.Max(done, on));
        pill.label.color = Color.Lerp(Color.Lerp(quiet, Kit.Ink, on), Kit.Dark, done);
        pill.check.color = new Color(Kit.Dark.r, Kit.Dark.g, Kit.Dark.b, done);
        // Centered until finished; then the check slides in and the name makes room for it.
        pill.label.rectTransform.anchoredPosition = new Vector2(8 * Kit.Smooth(done), 0);
    }

    private string CircleCaption(CursorDashGhostDemonstration.Action action) =>
        action == CursorDashGhostDemonstration.Action.Strike || action == CursorDashGhostDemonstration.Action.Kill ? L("파괴!", "Destroy!") :
        L("원 노드로 이동", "Move to the circle");

    private string HexCaption(CursorDashGhostDemonstration.Action action) =>
        action == CursorDashGhostDemonstration.Action.Cross ? L("꼬리로 가로막기", "Block with your tail") :
        action == CursorDashGhostDemonstration.Action.Blocked || action == CursorDashGhostDemonstration.Action.Kill ? L("반사!", "Reflect!") :
        L("육각 노드 확인", "Spot the hex");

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
        float x = Mathf.Lerp(-HandTravel, HandTravel, drag);
        // The fingertip sits at (10.5, 3) of the 24-unit hand glyph.
        Vector2 tip = new Vector2(x, 0), handOffset = new Vector2(3f, -18f);
        hand.anchoredPosition = tip + handOffset + new Vector2(0, -4 * press);
        hand.localScale = Vector3.one * Mathf.Lerp(1f, .9f, press);
        handIcon.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, appear * leave);
        float ripple = Mathf.Clamp01((t - HandPress * .6f) / .5f);
        handRing.anchoredPosition = new Vector2(-HandTravel, 0);
        handRing.localScale = Vector3.one * Mathf.Lerp(.4f, 1.3f, ripple);
        ringIcon.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, t < HandPress * .6f ? 0 : .7f * (1 - ripple));
        handTrail.anchoredPosition = new Vector2((-HandTravel + x) * .5f, 0);
        handTrail.sizeDelta = new Vector2(Mathf.Max(0, x + HandTravel), 4);
        trailFill.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .35f * leave * Mathf.Min(1, press * 2));
    }

    private void PresentCaption(Chapter chapter, CursorDashGhostDemonstration ghost, float dt)
    {
        var board = Camera.main;
        var seen = ghost == null ? CursorDashGhostDemonstration.Action.Idle : ghost.Current;
        // Moments (strike, block, kill) change the caption at once; slower states must hold briefly so it never flickers.
        if (seen != pendingAction) { pendingAction = seen; pendingAge = 0; } else pendingAge += dt;
        bool moment = seen == CursorDashGhostDemonstration.Action.Strike || seen == CursorDashGhostDemonstration.Action.Cross ||
            seen == CursorDashGhostDemonstration.Action.Blocked || seen == CursorDashGhostDemonstration.Action.Kill;
        var action = moment || pendingAge >= .3f || shownAction == (CursorDashGhostDemonstration.Action)(-1) ? seen : shownAction;
        if (action != shownAction)
        {
            shownAction = action;
            bool hex = chapter == Chapter.Hex;
            // Circle: move to it → destroy. Hex: spot it → block with the tail → reflect.
            caption.text = hex ? HexCaption(action) : CircleCaption(action);
        }
        bool show = ghost != null && board != null && action != CursorDashGhostDemonstration.Action.Idle && (chapter == Chapter.Circle || chapter == Chapter.Hex);
        captionAlpha = Mathf.MoveTowards(captionAlpha, show ? 1 : 0, dt / .18f);
        caption.alpha = captionAlpha * (ghost == null ? 0 : Mathf.Clamp01(ghost.Opacity));
        captionBack.color = new Color(.03f, .02f, .07f, .72f * caption.alpha);
        if (ghost == null || board == null || captionAlpha <= 0) return;
        if (canvas == null) canvas = design.GetComponentInParent<Canvas>();
        Vector2 screen = board.WorldToScreenPoint(ghost.Head + new Vector2(0, .62f));
        Vector2 local = Kit.Local(design, screen, canvas) - design.rect.center;
        float half = Kit.FrameWidth * .5f - caption.preferredWidth * .5f - 8;
        local.x = Mathf.Clamp(local.x, -half, half);
        local.y = Mathf.Clamp(local.y, -Kit.FrameHeight * .5f + 120, BadgeTop - 34);
        caption.rectTransform.anchoredPosition = local;
        captionBack.rectTransform.anchoredPosition = local;
        captionBack.rectTransform.sizeDelta = new Vector2(caption.preferredWidth + 16, 24);
    }

    public void Dispose()
    {
        if (safe != null) Object.Destroy(safe.gameObject);
        fonts.Dispose();
    }
}
