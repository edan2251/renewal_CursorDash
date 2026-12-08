using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

using static CursorDashOptionStyle;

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

public sealed partial class CursorDashMenuEconomy
{
    private static readonly Vector2 Center = new Vector2(.5f, .5f);
    private static readonly Vector2 Top = new Vector2(.5f, 1f);
    private readonly List<TMP_Text> labels = new List<TMP_Text>();

    private void ApplyLanguageFonts(string language)
    {
        var regional = language == "ja" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI J Menu SDF") :
            language == "zh-Hans" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI SC Menu SDF") : null;
        foreach (var label in labels) fonts.Bind(label, regional != null ? regional : menu.MenuFont);
        menu.SetEconomyFont(regional);
    }

    private void Build()
    {
        safeArea = Box("Cursor UI safe area", (RectTransform)menu.Canvas.transform);
        design = Box("Cursor UI layout", safeArea);
        selector = Box("Cursor selection", design);
        Stretch(selector);
        var controlsCanvas = selector.gameObject.AddComponent<Canvas>();
        controlsCanvas.overrideSorting = true;
        controlsCanvas.sortingOrder = menu.Canvas.sortingOrder + 120;
        selector.gameObject.AddComponent<GraphicRaycaster>();
        selectorFade = selector.gameObject.AddComponent<CanvasGroup>();

        walletButton = Hit("Wallet", selector, new Vector2(0,1), new Vector2(25,-42), new Vector2(128,64), OpenSheet);
        var walletRect = (RectTransform)walletButton.transform;
        walletRect.pivot = new Vector2(0,.5f);
        Icon("currency", walletRect, new Vector2(0,.5f), new Vector2(22,0), 24, Ink);
        balance = Label("Balance", walletRect, new Vector2(0,.5f), new Vector2(85,0), new Vector2(80,40), 18, TextAlignmentOptions.MidlineLeft, Ink);
        Label("Open wallet", walletRect, new Vector2(1,.5f), new Vector2(-17,0), new Vector2(22,36), 18, TextAlignmentOptions.Center, Quiet).text = "+";

        var previewRect = Box("Cursor path", selector);
        previewRect.anchorMin = new Vector2(.16f,.39f); previewRect.anchorMax = new Vector2(.84f,.65f);
        previewRect.offsetMin = previewRect.offsetMax = Vector2.zero;
        preview = previewRect.gameObject.AddComponent<CursorPathPreview>();
        var head = Box("Preview cursor", previewRect);
        var artwork = head.gameObject.AddComponent<Image>(); artwork.raycastTarget = false;
        preview.Initialize(artwork);
        for (int direction = -1; direction <= 1; direction += 2)
        {
            int change = direction;
            var arrow = Hit(change < 0 ? "Previous cursor" : "Next cursor", selector,
                new Vector2(change < 0 ? .095f : .905f,.52f), Vector2.zero, new Vector2(80,80), () => Browse(change));
            var glyph = Icon("previous", (RectTransform)arrow.transform, Center, Vector2.zero, 24, Quiet);
            if (change > 0) glyph.rectTransform.localScale = new Vector3(-1,1,1);
        }
        statRow = Box("Improved stat", selector, new Vector2(.5f,.32f), Vector2.zero, new Vector2(66,42));
        trailIcon = Icon("trail", statRow, Center, new Vector2(-17,0), 23, Quiet);
        turnIcon = Icon("turn", statRow, Center, new Vector2(-17,0), 23, Quiet);
        statValue = Label("Bonus", statRow, Center, new Vector2(16,0), new Vector2(36,32), 18, TextAlignmentOptions.MidlineLeft, Ink);
        unlockButton = Hit("Unlock cursor", selector, new Vector2(.5f,.19f), Vector2.zero, new Vector2(448,80), Unlock);

        result = Box("Round cursor award", design, new Vector2(.5f,.245f), Vector2.zero, new Vector2(400,42));
        var group = result.gameObject.AddComponent<HorizontalLayoutGroup>();
        group.childAlignment = TextAnchor.MiddleCenter; group.spacing = 8;
        group.childControlWidth = group.childControlHeight = false; group.childForceExpandWidth = group.childForceExpandHeight = false;
        Icon("currency", result, Center, Vector2.zero, 22, Quiet);
        resultAmount = Label("Earned currency", result, Center, Vector2.zero, new Vector2(156,34), 18, TextAlignmentOptions.MidlineLeft, Ink);
        resultAmount.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        BuildWallet();
        result.gameObject.SetActive(false);
        selector.gameObject.SetActive(false);
    }

    private void BuildWallet()
    {
        dimmer = Box("Wallet overlay", design); Stretch(dimmer);
        var overlay = dimmer.gameObject.AddComponent<Canvas>(); overlay.overrideSorting = true; overlay.sortingOrder = menu.Canvas.sortingOrder + 180;
        dimmer.gameObject.AddComponent<GraphicRaycaster>();
        sheetFade = dimmer.gameObject.AddComponent<CanvasGroup>();
        var shade = dimmer.gameObject.AddComponent<Image>(); shade.color = new Color(.01f,.02f,.045f,.32f);
        var dismiss = dimmer.gameObject.AddComponent<Button>(); dismiss.targetGraphic = shade; dismiss.transition = Selectable.Transition.None; dismiss.onClick.AddListener(CloseSheet);

        sheet = Box("Wallet panel", dimmer);
        sheet.anchorMin = Vector2.zero; sheet.anchorMax = Vector2.right; sheet.pivot = new Vector2(.5f,0);
        sheet.anchoredPosition = Vector2.zero; sheet.sizeDelta = new Vector2(0,378);
        var surface = sheet.gameObject.AddComponent<Image>(); surface.color = Surface;
        var catchTap = sheet.gameObject.AddComponent<Button>(); catchTap.targetGraphic = surface; catchTap.transition = Selectable.Transition.None;
        var content = Box("Wallet content", sheet);
        content.anchorMin = new Vector2(.5f,0); content.anchorMax = Top; content.sizeDelta = new Vector2(ContentWidth,0);

        sheetTitle = Label("Wallet title", content, Top, new Vector2(-75,-39), new Vector2(310,44), 22, TextAlignmentOptions.MidlineLeft, Ink);
        var close = Hit("Close wallet", content, Top, new Vector2(182,-39), new Vector2(96,60), CloseSheet);
        closeLabel = Label("Close", (RectTransform)close.transform, Center, Vector2.zero, new Vector2(96,40), 18, TextAlignmentOptions.MidlineRight, Quiet);
        detailLabel = Label("Detail caption", content, Top, new Vector2(-150,-98), new Vector2(160,38), 15, TextAlignmentOptions.MidlineLeft, Quiet);
        sheetBalance = Label("Wallet balance or item", content, Top, new Vector2(85,-98), new Vector2(290,44), 18, TextAlignmentOptions.MidlineRight, Ink);

        packButton = ProductRow(content, 160, DummyIAP.PackId, out packTitle, out packPrice);
        removeButton = ProductRow(content, 234, DummyIAP.NoAdsId, out adsTitle, out adsPrice);
        cancelButton = Hit("Cancel purchase", content, Top, new Vector2(-115,-185), new Vector2(230,64), () => Confirm(false));
        yesButton = Hit("Confirm purchase", content, Top, new Vector2(115,-185), new Vector2(230,64), () => Confirm(true));
        cancelText = Label("Cancel", (RectTransform)cancelButton.transform, Center, Vector2.zero, new Vector2(210,42), 18, TextAlignmentOptions.Center, Quiet);
        yesText = Label("Confirm", (RectTransform)yesButton.transform, Center, Vector2.zero, new Vector2(210,42), 18, TextAlignmentOptions.Center, Accent);
        notice = Label("Payment status", content, Top, new Vector2(0,-287), new Vector2(ContentWidth,40), 15, TextAlignmentOptions.MidlineLeft, Quiet);
        notice.textWrappingMode = TextWrappingModes.Normal;
        modeButton = Hit("Switch test wallet", content, Top, new Vector2(0,-340), new Vector2(ContentWidth,60), ChangeWallet);
        modeLabel = Label("Test wallet action", (RectTransform)modeButton.transform, Center, Vector2.zero, new Vector2(ContentWidth,42), 18, TextAlignmentOptions.Center, Ink);
        dimmer.gameObject.SetActive(false);
    }

    private Button ProductRow(RectTransform parent, float y, string id, out TMP_Text name, out TMP_Text price)
    {
        var button = Hit(id, parent, Top, new Vector2(0,-y), new Vector2(ContentWidth,74), () => ChooseProduct(id));
        var rect = (RectTransform)button.transform;
        name = Label("Product", rect, Center, new Vector2(-80,0), new Vector2(300,54), 21, TextAlignmentOptions.MidlineLeft, Ink);
        price = Label("Price", rect, Center, new Vector2(158,0), new Vector2(144,46), 18, TextAlignmentOptions.MidlineRight, Quiet);
        return button;
    }

    private void DisplayBalance(string amount)
    {
        balance.text = amount;
        float width = Mathf.Ceil(balance.GetPreferredValues(amount).x) + 2f;
        balance.rectTransform.sizeDelta = new Vector2(width,40);
        balance.rectTransform.anchoredPosition = new Vector2(42f + width * .5f,0);
        ((RectTransform)walletButton.transform).sizeDelta = new Vector2(78f + width,64);
    }

    private void UpdateLayout()
    {
        var screen = Screen.safeArea;
        var canvas = (RectTransform)menu.Canvas.transform;
        if (previousSafe == screen && previousCanvas == canvas.rect.size) return;
        previousSafe = screen; previousCanvas = canvas.rect.size;
        if (screen.width <= 0f || screen.height <= 0f) return;
        Vector2 pixels = new Vector2(Mathf.Max(1,Screen.width), Mathf.Max(1,Screen.height));
        safeArea.anchorMin = screen.min / pixels; safeArea.anchorMax = screen.max / pixels;
        safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        var size = Vector2.Scale(canvas.rect.size, safeArea.anchorMax - safeArea.anchorMin);
        float scale = ContentScale(canvas.rect.height, size);
        design.sizeDelta = size/scale; design.localScale = Vector3.one * scale;
        menu.SizeEconomyActions(scale);
        var prompt = menu.PromptPlacement; var parent = (RectTransform)prompt.parent;
        Vector3 world = design.TransformPoint(new Vector3(0, design.rect.height * (-.31f), 0));
        Vector2 local = parent.InverseTransformPoint(world);
        prompt.anchorMin = prompt.anchorMax = Center;
        prompt.anchoredPosition = local - parent.rect.center;
    }

    private static RectTransform Box(string name, RectTransform parent) => Box(name,parent,Center,Vector2.zero,Vector2.zero);
    private static RectTransform Box(string name, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = offset; rect.sizeDelta = size; return rect;
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static Button Hit(string name, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size, UnityAction onTap)
    {
        var rect = Box(name,parent,anchor,offset,size);
        var image = rect.gameObject.AddComponent<Image>();
        image.canvasRenderer.cullTransparentMesh = false;
        image.canvasRenderer.SetColor(Color.clear);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(onTap);
        var colors = button.colors;
        colors.normalColor = colors.disabledColor = Color.clear;
        colors.highlightedColor = colors.selectedColor = new Color(Accent.r,Accent.g,Accent.b,.08f);
        colors.pressedColor = new Color(Accent.r,Accent.g,Accent.b,.14f);
        colors.fadeDuration = .08f; button.colors = colors;
        return button;
    }

    private TMP_Text Label(string name, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size, float fontSize, TextAlignmentOptions align, Color tint)
    {
        var rect = Box(name,parent,anchor,offset,size);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        fonts.Bind(label, menu.MenuFont); labels.Add(label);
        label.fontSize = label.fontSizeMax = fontSize; label.fontSizeMin = Mathf.Min(15f,fontSize);
        label.enableAutoSizing = true; label.alignment = align; label.color = tint;
        label.raycastTarget = false; label.richText = false; label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }
    private static Image Icon(string id, RectTransform parent, Vector2 anchor, Vector2 offset, float size, Color tint)
    {
        var rect = Box(id, parent, anchor, offset, Vector2.one*size);
        var image = rect.gameObject.AddComponent<Image>(); image.raycastTarget = false; image.preserveAspect = true;
        image.sprite = Resources.Load<Sprite>("CursorDash/Cursors/" + id); image.color = tint; return image;
    }
}
