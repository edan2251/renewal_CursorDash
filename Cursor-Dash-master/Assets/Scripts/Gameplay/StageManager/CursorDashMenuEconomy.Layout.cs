using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;
using Glyph = CursorDashLineIcon.Glyph;

internal static class CursorDashOptionStyle
{
    internal const float ContentWidth = 460f;
    internal static readonly Color Ink = new Color(.92f, .96f, .98f);
    internal static readonly Color Quiet = new Color(.57f, .66f, .73f);
    internal static readonly Color Accent = new Color(.24f, .88f, .81f);
    internal static readonly Color Surface = new Color(.022f, .035f, .066f);

    internal static float ContentScale(float canvasHeight, Vector2 safeSize)
    {
        // SettingsView uses a 960-high CanvasScaler and fits its 460 × 790 content
        // after the 48-unit horizontal margin, 95-unit header and 72-unit navigation.
        float unit = Mathf.Max(.001f, canvasHeight / 960f);
        Vector2 area = safeSize / unit;
        float fit = Mathf.Min((area.x - 48f) / ContentWidth, (area.y - 95f - 72f) / 790f);
        float scale = unit * Mathf.Clamp(fit, .4f, 1f);
        return Mathf.Max(.001f, Mathf.Min(scale, safeSize.x / (ContentWidth + 24f)));
    }
}

/// <summary>
/// Lobby, shop sheet, purchase confirmation and the round award line, in the 390 × 693 frame of <see cref="CursorDashUiKit"/>.
/// The cursor sits where the Nexus will appear; BEST (the world score) sits above it.
/// </summary>
public sealed partial class CursorDashMenuEconomy
{
    private const float FloatHeight = 5f, FloatLean = 1.5f, FloatSeconds = 2.6f;
    private const float BrowseSeconds = .34f, BrowseSlide = 90f, SwipeDistance = 48f, SwipeSpeed = 700f;
    private Vector2 showcaseCenter, showcaseDrift, showcaseOffset, nexusLocal;
    private float lobbyLift = -1f;
    private Image showcaseOut;
    private float browseAge = 1f, outFrom, dragX, swipeStart, swipeVelocity;
    private int browseDir = 1;
    private bool swiping;
    private float tailTarget, turnTarget, shownTail, shownTurn;
    private const float ShowcaseSize = 96f, ShowcaseTilt = -25f, StatY = -124f, StatHalf = 12f, StartGap = 8f, SheetHeight = 493f;
    private static readonly Vector2 Mid = new Vector2(.5f, .5f);
    private readonly List<KeyValuePair<TMP_Text, bool>> labels = new List<KeyValuePair<TMP_Text, bool>>();

    private RectTransform sheetSafe, sheetFrame, confirmLayer, shopList, walletGroup, awardGroup, rewardRect, priceGroup;
    private Image showcase, priceIcon, confirmCurrency;
    private CursorDashLineIcon walletPlus;
    private RectTransform confirmBlock;
    private CursorDashBox[] tailSegments, turnSegments;
    private Button priceButton, rewardButton;
    private CursorDashBox priceFill;
    private CursorDashBox priceLine;
    private TMP_Text priceLabel, unlockNote, rewardLabel, confirmAmount, confirmPrice, confirmCancel, shopNotice, adsLabel, adsPriceLabel;
    private CanvasGroup rewardFade, confirmFade;
    private Image walletIcon, awardIcon, sheetIcon;
    private Button adsButton;
    private CursorDashBox adsButtonLine;
    private readonly List<BundleRow> bundleRows = new List<BundleRow>();

    private sealed class BundleRow
    {
        public DummyProduct product;
        public Button button;
        public TMP_Text amount, bonus, price;
        public RectTransform amountRect;
        public Image icon;
        public CursorDashBox fill, line;
    }

    private TMP_FontAsset BoldFont => CursorDashTypography.Bold != null ? CursorDashTypography.Bold : menu.MenuFont;
    private TMP_FontAsset BodyFont => menu.MenuFont != null ? menu.MenuFont : CursorDashTypography.Medium;

    private TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize,
        TextAlignmentOptions align, Color color, bool bold)
    {
        var label = Kit.Label(name, parent, anchor, position, size, fontSize, align, color, fonts, bold ? BoldFont : BodyFont);
        labels.Add(new KeyValuePair<TMP_Text, bool>(label, bold));
        return label;
    }

    private void ApplyLanguageFonts(string language)
    {
        var regional = Kit.RegionalFont(language);
        foreach (var entry in labels) fonts.Bind(entry.Key, regional != null ? regional : entry.Value ? BoldFont : BodyFont);
        menu.SetEconomyFont(regional);
    }

    private void Build()
    {
        var canvas = (RectTransform)menu.Canvas.transform;
        safeArea = Kit.Rect("Lobby safe area", canvas, Mid, Vector2.zero, Vector2.zero);
        design = Kit.Rect("Lobby frame", safeArea, Mid, Vector2.zero, Vector2.zero);
        selector = Kit.Stretch("Lobby", design);
        var controls = selector.gameObject.AddComponent<Canvas>();
        controls.overrideSorting = true; controls.sortingOrder = menu.Canvas.sortingOrder + 120;
        selector.gameObject.AddComponent<GraphicRaycaster>();
        selectorFade = selector.gameObject.AddComponent<CanvasGroup>();

        // Top: the balance opens the shop. Ranking, shop and settings live in the bottom bar.
        walletButton = Kit.Hit("Wallet", selector, new Vector2(0, 1), new Vector2(82, -34), new Vector2(140, 44), OpenSheet);
        walletGroup = (RectTransform)walletButton.transform; walletGroup.pivot = new Vector2(0, .5f);
        // The 28-unit icon starts 8 inside the group, so the group sits 8 left of the shared edge.
        walletGroup.anchoredPosition = new Vector2(Kit.EdgeMargin - 8f, -34);
        walletIcon = Kit.Art("currency", walletGroup, new Vector2(0, .5f), new Vector2(22, 0), 28, Kit.Ink);
        balance = Text("Balance", walletGroup, new Vector2(0, .5f), new Vector2(84, 0), new Vector2(80, 32), 20, TextAlignmentOptions.MidlineLeft, Kit.Ink, true);
        walletPlus = Kit.Icon("Top up", walletGroup, new Vector2(0, .5f), new Vector2(130, 0), 18, Glyph.Plus, Kit.Dim);

        // The cursor waits where the Nexus will appear. Its position follows the board in UpdateLayout.
        showcase = new GameObject("Lobby cursor", typeof(RectTransform)).AddComponent<Image>();
        showcase.rectTransform.SetParent(selector, false);
        showcase.rectTransform.anchorMin = showcase.rectTransform.anchorMax = Mid;
        showcase.rectTransform.sizeDelta = Vector2.one * ShowcaseSize;
        showcase.rectTransform.localEulerAngles = new Vector3(0, 0, ShowcaseTilt);
        showcase.preserveAspect = true; showcase.raycastTarget = false;
        // The outgoing cursor while browsing, drawn behind the incoming one.
        showcaseOut = Instantiate(showcase, selector, false);
        showcaseOut.name = "Leaving cursor"; showcaseOut.enabled = false;
        showcaseOut.transform.SetSiblingIndex(showcase.transform.GetSiblingIndex());

        for (int side = -1; side <= 1; side += 2)
        {
            int step = side;
            var arrow = Kit.Hit(step < 0 ? "Previous cursor" : "Next cursor", selector, Mid, new Vector2(157 * step, 0), new Vector2(44, 44), () => Browse(step));
            var art = Kit.Art("previous", arrow.transform, Mid, Vector2.zero, 32, Kit.Ink);
            if (step > 0) art.rectTransform.localScale = new Vector3(-1, 1, 1);
            if (step < 0) previousArrow = (RectTransform)arrow.transform; else nextArrow = (RectTransform)arrow.transform;
        }

        // One row: [trail icon ▮▮▮▮▮▮▯▯]   [turn icon ▮▮▮▮▯▯▯▯].
        statRow = Kit.Rect("Cursor stats", selector, Mid, new Vector2(0, StatY), new Vector2(StatGroup * 2 + StatSpacing, StatHalf * 2));
        tailSegments = StatLine("trail", -(StatGroup + StatSpacing) * .5f);
        turnSegments = StatLine("turn", (StatGroup + StatSpacing) * .5f);

        // Locked cursor: one price button where "tap to start" would be.
        // Just the price (currency + amount), no plate; a generous area around it buys.
        priceButton = Kit.Hit("Unlock cursor", selector, Mid, Vector2.zero, new Vector2(240, 64), Unlock);
        unlockButton = priceButton;
        priceFill = Kit.Fill(priceButton.transform, Kit.Ink);
        priceLine = Kit.Border(priceButton.transform, Kit.Ink, 2);
        priceGroup = Kit.Rect("Price", priceButton.transform, Mid, Vector2.zero, new Vector2(160, 32));
        priceIcon = Kit.Art("currency", priceGroup, new Vector2(0, .5f), new Vector2(12, 0), 24, Kit.Dark);
        priceLabel = Text("Amount", priceGroup, new Vector2(0, .5f), new Vector2(80, 0), new Vector2(120, 30), 20, TextAlignmentOptions.MidlineLeft, Kit.Dark, true);
        unlockNote = Text("Unlock status", selector, Mid, Vector2.zero, new Vector2(300, 24), 13, TextAlignmentOptions.Center, Kit.Dim, false);

        BuildAward();
        BuildWallet();
        BuildTabs();
        BuildCollect();
        BuildUnlock();
        BuildLogin();
        result.gameObject.SetActive(false);
        selector.gameObject.SetActive(false);
    }

    private RectTransform previousArrow, nextArrow;

    // Icon 24, gap 8, then 8 cells of 9 wide with 3 between: 125 per group, 28 between groups.
    private const float StatGroup = 125f, StatSpacing = 28f, StatCell = 9f, StatCellGap = 3f;

    private CursorDashBox[] StatLine(string icon, float x)
    {
        var line = Kit.Rect(icon, statRow, Mid, new Vector2(x, 0), new Vector2(StatGroup, StatHalf * 2));
        Kit.Art(icon, line, Mid, new Vector2(-StatGroup * .5f + 12f, 0), 24, Kit.Ink);
        var cells = new CursorDashBox[8];
        float first = -StatGroup * .5f + 32f + StatCell * .5f;
        for (int k = 0; k < cells.Length; k++)
        {
            var cell = Kit.Rect("Segment", line, Mid, new Vector2(first + (StatCell + StatCellGap) * k, 0), new Vector2(StatCell, 6)).gameObject.AddComponent<CursorDashBox>();
            cell.raycastTarget = false; cells[k] = cell;
        }
        return cells;
    }

    /// <summary>Round award: "[currency] +N" and, when an ad can double it, a highlighted "×2 [ad]".</summary>
    private void BuildAward()
    {
        result = Kit.Rect("Round award", design, Mid, Vector2.zero, Vector2.zero);
        awardGroup = Kit.Rect("Earned", result, Mid, Vector2.zero, new Vector2(120, 32));
        awardIcon = Kit.Art("currency", awardGroup, new Vector2(0, .5f), new Vector2(12, 0), 24, Kit.Ink);
        resultAmount = Text("Earned currency", awardGroup, new Vector2(0, .5f), new Vector2(80, 0), new Vector2(120, 30), 20, TextAlignmentOptions.MidlineLeft, Kit.Ink, true);

        rewardButton = Kit.Hit("Double with ad", result, Mid, Vector2.zero, new Vector2(84, 44), WatchReward);
        rewardRect = (RectTransform)rewardButton.transform;
        rewardFade = rewardButton.GetComponent<CanvasGroup>();
        // A dark plate keeps the gold readable while it sits over the score; it fades as the offer settles.
        // Drawn behind the award so it slides out from underneath it.
        rewardRect.SetSiblingIndex(0);
        rewardLabel = Text("Multiplier", rewardRect, new Vector2(0, .5f), new Vector2(24, 0), new Vector2(44, 30), 20, TextAlignmentOptions.MidlineLeft, Kit.Gold, true);
        Kit.Icon("Ad", rewardRect, new Vector2(1, .5f), new Vector2(-16, 0), 24, Glyph.Ad, Kit.Gold);
        rewardButton.gameObject.SetActive(false);
    }

    private void BuildWallet()
    {
        var canvas = (RectTransform)menu.Canvas.transform;
        dimmer = Kit.Stretch("Shop overlay", canvas);
        var overlay = dimmer.gameObject.AddComponent<Canvas>(); overlay.overrideSorting = true; overlay.sortingOrder = menu.Canvas.sortingOrder + 180;
        dimmer.gameObject.AddComponent<GraphicRaycaster>();
        sheetFade = dimmer.gameObject.AddComponent<CanvasGroup>();
        var scrim = dimmer.gameObject.AddComponent<Image>(); scrim.color = Kit.Scrim;
        var dismiss = dimmer.gameObject.AddComponent<Button>(); dismiss.targetGraphic = scrim; dismiss.transition = Selectable.Transition.None; dismiss.onClick.AddListener(CloseSheet);

        sheetSafe = Kit.Rect("Shop safe area", dimmer, Mid, Vector2.zero, Vector2.zero);
        sheetFrame = Kit.Rect("Shop frame", sheetSafe, Mid, Vector2.zero, Vector2.zero);
        sheet = Kit.Rect("Shop sheet", sheetFrame, new Vector2(.5f, 0), Vector2.zero, Vector2.zero);
        sheet.anchorMin = Vector2.zero; sheet.anchorMax = Vector2.right; sheet.pivot = new Vector2(.5f, 0);
        sheet.sizeDelta = new Vector2(0, SheetHeight);
        // The surface continues below the safe area to the screen edge.
        var surface = Kit.Fill(sheet, Kit.Sheet, "Surface");
        surface.rectTransform.offsetMin = new Vector2(-400, -600); surface.rectTransform.offsetMax = new Vector2(400, 0);
        surface.raycastTarget = true;
        var catchTap = surface.gameObject.AddComponent<Button>(); catchTap.targetGraphic = surface; catchTap.transition = Selectable.Transition.None;
        var edge = Kit.Fill(sheet, Kit.Ink, "Top line");
        edge.rectTransform.anchorMin = new Vector2(0, 1); edge.rectTransform.anchorMax = Vector2.one;
        edge.rectTransform.offsetMin = new Vector2(-400, -2); edge.rectTransform.offsetMax = new Vector2(400, 0);

        var top = new Vector2(.5f, 1);
        sheetBalance = Text("Balance", sheet, new Vector2(0, 1), new Vector2(Kit.EdgeMargin + 102, -34), new Vector2(140, 32), 20, TextAlignmentOptions.MidlineLeft, Kit.Ink, true);
        sheetIcon = Kit.Art("currency", sheet, new Vector2(0, 1), new Vector2(Kit.EdgeMargin + 12, -34), 24, Kit.Ink);

        shopList = Kit.Rect("Cursor bundles", sheet, top, Vector2.zero, Vector2.zero);
        shopList.anchorMin = new Vector2(0, 1); shopList.anchorMax = Vector2.one; shopList.pivot = new Vector2(.5f, 1);
        shopList.offsetMin = new Vector2(Kit.EdgeMargin, -416); shopList.offsetMax = new Vector2(-Kit.EdgeMargin, -72);
        var bundles = DummyIAP.Bundles;
        for (int i = 0; i < bundles.Count; i++) bundleRows.Add(BundleLine(bundles[i], i, i == bundles.Count - 1));

        var ads = Kit.Rect("Remove ads", shopList, top, new Vector2(0, -312), Vector2.zero);
        ads.anchorMin = new Vector2(0, 1); ads.anchorMax = Vector2.one; ads.sizeDelta = new Vector2(0, 64);
        BuildNoAds(NoAdsMark("Glyph", ads, new Vector2(0, .5f), new Vector2(12, 0), 24));
        adsLabel = Text("Name", ads, new Vector2(0, .5f), new Vector2(128, 0), new Vector2(184, 30), 16, TextAlignmentOptions.MidlineLeft, Kit.Ink, true);
        adsButton = Kit.TextButton("Price", ads, new Vector2(1, .5f), new Vector2(-56, 0), new Vector2(112, 44), Kit.ButtonStyle.Line,
            () => ChooseProduct(DummyIAP.NoAdsId), fonts, BoldFont, null, out var adsPrice);
        adsPriceLabel = adsPrice; labels.Add(new KeyValuePair<TMP_Text, bool>(adsPrice, true));
        adsButtonLine = adsButton.GetComponentInChildren<CursorDashBox>();
        removeButton = adsButton;

        notice = Text("Payment status", sheet, top, new Vector2(0, -440), new Vector2(342, 40), 13, TextAlignmentOptions.Center, Kit.Dim, false);
        notice.textWrappingMode = TextWrappingModes.Normal;
        modeButton = Kit.TextButton("Switch test wallet", sheet, top, new Vector2(0, -470), new Vector2(240, 28), Kit.ButtonStyle.Text,
            ChangeWallet, fonts, BodyFont, null, out var mode);
        modeLabel = mode; mode.fontSize = mode.fontSizeMax = 13; labels.Add(new KeyValuePair<TMP_Text, bool>(mode, false));
        resetTestButton = Kit.TextButton("Reset test wallet", sheet, top, new Vector2(80, -470), new Vector2(150, 28), Kit.ButtonStyle.Text,
            ResetTestWallet, fonts, BodyFont, null, out var reset);
        resetTestLabel = reset; reset.fontSize = reset.fontSizeMax = 13; labels.Add(new KeyValuePair<TMP_Text, bool>(reset, false));

        BuildConfirm();
        dimmer.gameObject.SetActive(false);
    }

    private BundleRow BundleLine(DummyProduct product, int index, bool largest)
    {
        var row = new BundleRow { product = product };
        var line = Kit.Rect(product.id, shopList, new Vector2(.5f, 1), new Vector2(0, -32 - 64 * index), Vector2.zero);
        line.anchorMin = new Vector2(0, 1); line.anchorMax = Vector2.one; line.sizeDelta = new Vector2(0, 64);
        var rule = Kit.Fill(line, Kit.Faint, "Rule");
        rule.rectTransform.anchorMin = Vector2.zero; rule.rectTransform.anchorMax = Vector2.right;
        rule.rectTransform.offsetMin = Vector2.zero; rule.rectTransform.offsetMax = new Vector2(0, 1);
        row.icon = Kit.Art("currency", line, new Vector2(0, .5f), new Vector2(12, 0), 24, Kit.Ink);
        row.amount = Text("Amount", line, new Vector2(0, .5f), new Vector2(92, 0), new Vector2(120, 34), 24, TextAlignmentOptions.MidlineLeft, Kit.Ink, true);
        row.amountRect = row.amount.rectTransform;
        row.bonus = Text("Bonus", line, new Vector2(0, .5f), new Vector2(170, -2), new Vector2(60, 22), Kit.TypeLabel, TextAlignmentOptions.MidlineLeft, Kit.Dim, false);
        row.button = Kit.TextButton("Price", line, new Vector2(1, .5f), new Vector2(-56, 0), new Vector2(112, 44),
            Kit.ButtonStyle.Line, () => ChooseProduct(product.id), fonts, BoldFont, null, out var price);
        row.price = price; labels.Add(new KeyValuePair<TMP_Text, bool>(price, true));
        foreach (var box in row.button.GetComponentsInChildren<CursorDashBox>()) { if (box.Thickness > 0) row.line = box; else row.fill = box; }
        if (index == 0) packButton = row.button;
        return row;
    }

    private void BuildConfirm()
    {
        confirmLayer = Kit.Stretch("Purchase confirmation", dimmer);
        // The question covers the bottom bar too.
        var above = confirmLayer.gameObject.AddComponent<Canvas>(); above.overrideSorting = true; above.sortingOrder = menu.Canvas.sortingOrder + 240;
        confirmLayer.gameObject.AddComponent<GraphicRaycaster>();
        var shade = confirmLayer.gameObject.AddComponent<Image>(); shade.color = new Color(.047f, .031f, .086f, .94f);
        confirmFade = confirmLayer.gameObject.AddComponent<CanvasGroup>();
        var frameSafe = Kit.Rect("Safe area", confirmLayer, Mid, Vector2.zero, Vector2.zero);
        var frame = Kit.Rect("Frame", frameSafe, Mid, Vector2.zero, Vector2.zero);
        confirmFrames = new[] { frameSafe, frame };
        confirmCurrency = Kit.Art("currency", frame, Mid, new Vector2(0, 86.5f), 56, Kit.Ink);
        confirmBlock = NoAdsMark("Remove ads", frame, Mid, new Vector2(0, 86.5f), 56);
        confirmAmount = Text("Item", frame, Mid, new Vector2(0, 24), new Vector2(320, 44), Kit.TypeNumber, TextAlignmentOptions.Center, Kit.Ink, true);
        cancelButton = Kit.TextButton("Cancel", frame, Mid, new Vector2(-84, -49.5f), new Vector2(120, 48), Kit.ButtonStyle.Line,
            () => Confirm(false), fonts, BodyFont, null, out var cancel);
        confirmCancel = cancelText = cancel; labels.Add(new KeyValuePair<TMP_Text, bool>(cancel, false));
        yesButton = Kit.TextButton("Pay", frame, Mid, new Vector2(64, -49.5f), new Vector2(160, 48), Kit.ButtonStyle.Line,
            () => Confirm(true), fonts, BoldFont, null, out var pay);
        confirmPrice = yesText = pay; labels.Add(new KeyValuePair<TMP_Text, bool>(pay, true));
        confirmNotice = Text("Test purchase", frame, Mid, new Vector2(0, -100), new Vector2(320, 24), 13, TextAlignmentOptions.Center, Kit.Dim, false);
        confirmLayer.gameObject.SetActive(false);
    }

    private RectTransform[] confirmFrames;
    private Button resetTestButton;
    private TMP_Text resetTestLabel;
    private TMP_Text confirmNotice;

    private void DisplayBalance(string amount)
    {
        balance.text = amount;
        float width = Mathf.Ceil(balance.GetPreferredValues(amount).x) + 2f;
        balance.rectTransform.sizeDelta = new Vector2(width, 32);
        balance.rectTransform.anchoredPosition = new Vector2(44f + width * .5f, 0);
        walletPlus.rectTransform.anchoredPosition = new Vector2(44f + width + 16f, 0);
        walletGroup.sizeDelta = new Vector2(44f + width + 32f, 44);
        sheetBalance.text = amount;
    }

    private void UpdateLayout()
    {
        var screen = Screen.safeArea;
        var canvas = (RectTransform)menu.Canvas.transform;
        SizeTabBar();
        // The lobby sits in the middle of what the bottom bar leaves: everything rises by half the bar.
        float lift = barHeight * .5f;
        if (previousSafe != screen || previousCanvas != canvas.rect.size || !Mathf.Approximately(lift, lobbyLift))
        {
            previousSafe = screen; previousCanvas = canvas.rect.size; lobbyLift = lift;
            if (screen.width <= 0f || screen.height <= 0f) return;
            float scale = Kit.FitSafeArea(canvas, safeArea, design);
            Kit.FitSafeArea(canvas, sheetSafe, sheetFrame);
            Kit.FitSafeArea(canvas, confirmFrames[0], confirmFrames[1]);
            menu.SizeEconomyActions(scale);
            actionY = float.NaN;
        }
        // The cursor, arrows and stats follow the Nexus point on the board.
        var board = Camera.main;
        if (board == null || flow == null) return;
        Vector2 nexus = board.WorldToScreenPoint(StageManager.instance != null ? (Vector3)StageManager.instance.NexusPosition : Vector3.zero);
        nexusLocal = Kit.Local(design, nexus, menu.Canvas) - design.rect.center;
        Vector2 center = nexusLocal + new Vector2(0, lobbyLift);
        showcaseCenter = center;
        showcase.rectTransform.anchoredPosition = center + showcaseOffset;
        previousArrow.anchoredPosition = new Vector2(center.x - 157, center.y);
        nextArrow.anchoredPosition = new Vector2(center.x + 157, center.y);
        statRow.anchoredPosition = new Vector2(center.x, center.y + StatY);
        // Start area: from just under the stats down to the top of the bottom bar. "Tap to start" (or the price) sits in its middle.
        startTop = center.y + StatY - StatHalf - StartGap;
        tabBar.GetWorldCorners(corners);
        float barTop = design.InverseTransformPoint(corners[1]).y - design.rect.center.y;
        float action = (startTop + barTop) * .5f;
        if (!Mathf.Approximately(action, actionY))
        {
            actionY = action;
            var prompt = menu.PromptPlacement; var parent = (RectTransform)prompt.parent;
            Vector2 local = parent.InverseTransformPoint(design.TransformPoint(new Vector3(design.rect.center.x, design.rect.center.y + actionY, 0)));
            prompt.anchorMin = prompt.anchorMax = Mid;
            prompt.anchoredPosition = local - parent.rect.center;
            ((RectTransform)priceButton.transform).anchoredPosition = new Vector2(0, actionY);
            unlockNote.rectTransform.anchoredPosition = new Vector2(0, actionY - 42);
        }
    }

    /// <summary>
    /// Screen point for BEST's lower edge: mirrored from the stats, so BEST-to-cursor equals cursor-to-stats
    /// (the cursor artwork is centred on its point, so the cursor's own height cancels out).
    /// </summary>
    public bool LobbyBestBottomScreen(out Vector2 screen)
    {
        screen = Vector2.zero;
        if (design == null || float.IsNaN(showcaseCenter.y)) return false;
        // The cursor artwork's visible shape sits CursorArtDrop below its point, so BEST comes down twice that.
        Vector2 local = showcaseCenter + new Vector2(0, -(StatY + StatHalf) - 2f * CursorArtDrop) + design.rect.center;
        screen = RectTransformUtility.WorldToScreenPoint(null, design.TransformPoint(local));
        return true;
    }

    private const float CursorArtDrop = 6.5f;
    private readonly Vector3[] corners = new Vector3[4];
    private float startTop = float.NegativeInfinity, actionY = float.NaN;

    /// <summary>Screen height in pixels of the lobby cursor artwork, for the hand-off to the playable cursor.</summary>
    public float ShowcasePixels => showcase == null ? 0 : ShowcaseSize * Mathf.Abs(showcase.rectTransform.lossyScale.y);
    public float ShowcaseTiltDegrees => ShowcaseTilt;
    /// <summary>Current float offset of the lobby cursor in screen pixels, so the launch starts exactly where it is drawn.</summary>
    public Vector2 ShowcaseDriftPixels => showcase == null ? Vector2.zero : (showcaseCenter + showcaseOffset - nexusLocal) * Mathf.Abs(design.lossyScale.y);
    /// <summary>How far the lobby (cursor, BEST, prompt) sits above the Nexus point, in screen pixels.</summary>
    public float LobbyLiftPixels => design == null ? 0f : lobbyLift * Mathf.Abs(design.lossyScale.y);
}
