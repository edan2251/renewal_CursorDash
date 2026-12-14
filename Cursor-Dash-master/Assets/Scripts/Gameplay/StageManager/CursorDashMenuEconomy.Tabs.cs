using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;
using Glyph = CursorDashLineIcon.Glyph;
using Panel = CursorDashSettingsView.MenuPanel;

/// <summary>
/// The original game's bottom bar, now with three tabs: ranking, shop and settings. It stays above every sheet:
/// the open tab is lit and shows ⌄, tapping it again closes the sheet, and another tab switches straight across.
/// Its height is the strip the ranking and settings panels already keep free at the bottom.
/// </summary>
public sealed partial class CursorDashMenuEconomy
{
    private enum Tab { None = -1, Ranking, Shop, Settings }

    private sealed class TabCell
    {
        public Button button;
        public CursorDashLineIcon icon, chevron;
        public TMP_Text label;
        public float open, width;
    }

    private const float DefaultBarHeight = 56f, TabIcon = 24f, TabGap = 8f, ChevronGap = 6f, ChevronSize = 16f, TabFont = 16f, TabSlideSeconds = .2f;
    private RectTransform tabLayer, tabBar;
    private CanvasGroup tabsFade;
    private readonly TabCell[] tabs = new TabCell[3];
    private float barHeight = DefaultBarHeight;
    private Tab litTab = (Tab)(-2);

    private void BuildTabs()
    {
        tabLayer = Kit.Stretch("Lobby tabs", design);
        var layer = tabLayer.gameObject.AddComponent<Canvas>();
        layer.overrideSorting = true; layer.sortingOrder = menu.Canvas.sortingOrder + 200;
        tabLayer.gameObject.AddComponent<GraphicRaycaster>();
        tabsFade = tabLayer.gameObject.AddComponent<CanvasGroup>();
        tabsFade.alpha = 0f;

        tabBar = Kit.Rect("Bottom bar", tabLayer, new Vector2(.5f, 0), Vector2.zero, Vector2.zero);
        tabBar.anchorMin = Vector2.zero; tabBar.anchorMax = Vector2.right; tabBar.pivot = new Vector2(.5f, 0);
        tabBar.sizeDelta = new Vector2(0, barHeight);
        // The surface continues below the safe area to the screen edge and keeps taps there off the board.
        var surface = Kit.Fill(tabBar, Kit.Sheet, "Surface");
        surface.rectTransform.offsetMin = new Vector2(-400, -600); surface.rectTransform.offsetMax = new Vector2(400, 0);
        surface.raycastTarget = true;
        var catchTap = surface.gameObject.AddComponent<Button>(); catchTap.targetGraphic = surface; catchTap.transition = Selectable.Transition.None;
        var rule = Kit.Fill(tabBar, Kit.Faint, "Rule");
        rule.rectTransform.anchorMin = new Vector2(0, 1); rule.rectTransform.anchorMax = Vector2.one;
        rule.rectTransform.offsetMin = new Vector2(-400, -1); rule.rectTransform.offsetMax = new Vector2(400, 0);

        tabs[(int)Tab.Ranking] = TabButton(Tab.Ranking, Glyph.Ranking);
        tabs[(int)Tab.Shop] = TabButton(Tab.Shop, Glyph.Shop);
        tabs[(int)Tab.Settings] = TabButton(Tab.Settings, Glyph.Settings);
        tabLayer.gameObject.SetActive(false);
    }

    private TabCell TabButton(Tab tab, Glyph glyph)
    {
        int k = (int)tab;
        var button = Kit.Hit(tab.ToString(), tabBar, Mid, Vector2.zero, Vector2.zero, () => PressTab(tab));
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(k / 3f, 0); rect.anchorMax = new Vector2((k + 1) / 3f, 1);
        rect.pivot = Mid; rect.offsetMin = rect.offsetMax = Vector2.zero;
        return new TabCell
        {
            button = button,
            icon = Kit.Icon("Glyph", rect, Mid, Vector2.zero, TabIcon, glyph, Kit.Ink),
            label = Text("Label", rect, Mid, Vector2.zero, new Vector2(120, 30), 16, TextAlignmentOptions.MidlineLeft, Kit.Ink, true),
            chevron = Kit.Icon("Close", rect, Mid, Vector2.zero, ChevronSize, Glyph.Down, Kit.Ink)
        };
    }

    private Tab OpenTab
    {
        get
        {
            if (ShopOpen && !closingSheet) return Tab.Shop;
            var settings = CursorDashSettingsUI.Instance;
            var view = StageManager.instance != null ? StageManager.instance.SettingsView : null;
            if (settings != null && settings.SheetOpen && view != null)
                return view.SelectedPanel == Panel.Ranking ? Tab.Ranking : Tab.Settings;
            return Tab.None;
        }
    }

    private void PressTab(Tab tab)
    {
        if (!flow.IsMenu || confirming != null) return;
        var settings = CursorDashSettingsUI.Instance;
        Tab open = OpenTab;
        SuppressTap();
        if (tab == open)
        {
            if (tab == Tab.Shop) CloseSheet(); else settings?.SetSheet(false);
            return;
        }
        if (tab == Tab.Shop) { OpenSheet(); return; }
        if (settings == null) return;
        if (ShopOpen) HideSheetNow();
        settings.RisePanel(tab == Tab.Ranking ? Panel.Ranking : Panel.Settings);
    }

    /// <summary>Switching from the shop to another tab: the shop steps aside at once and the panel rises.</summary>
    private void HideSheetNow()
    {
        message = null; closingSheet = false; sheetProgress = 0f;
        dimmer.gameObject.SetActive(false); dirty = true;
    }

    private void PresentTabs()
    {
        bool menuShown = flow.IsMenu || flow.RevealingLobby;
        bool leaving = flow.IsStarting && !flow.QuickStart;
        float dt = Time.unscaledDeltaTime;
        float alpha = menuShown ? Mathf.MoveTowards(tabsFade.alpha, 1f, dt / (flow.IsMenu ? .2f : .45f)) : leaving ? Mathf.MoveTowards(tabsFade.alpha, 0f, dt / .22f) : 0f;
        // Login keeps the bar away; it returns with the rest of the lobby chrome.
        alpha = Mathf.Min(alpha, ChromeAlpha);
        tabsFade.alpha = alpha;
        tabsFade.interactable = tabsFade.blocksRaycasts = flow.IsMenu && ChromeAlpha >= 1f;
        if (tabLayer.gameObject.activeSelf != alpha > 0f) tabLayer.gameObject.SetActive(alpha > 0f);
        if (alpha <= 0f) return;

        Tab open = OpenTab;
        if (open != litTab)
        {
            litTab = open;
            Color quiet = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .5f);
            for (int k = 0; k < tabs.Length; k++)
                tabs[k].icon.color = tabs[k].label.color = open == Tab.None || (Tab)k == open ? Kit.Ink : quiet;
        }
        // The ⌄ grows in beside the open tab while its icon and label glide aside to make room (and back).
        for (int k = 0; k < tabs.Length; k++)
        {
            var cell = tabs[k];
            float target = (Tab)k == open ? 1f : 0f;
            if (Mathf.Approximately(cell.open, target)) continue;
            cell.open = Mathf.MoveTowards(cell.open, target, dt / TabSlideSeconds);
            PlaceTab(cell);
        }
    }

    private void SetTabText()
    {
        tabs[(int)Tab.Ranking].label.text = T("랭킹", "Ranking", "ランキング", "排行榜");
        tabs[(int)Tab.Shop].label.text = T("상점", "Shop", "ショップ", "商店");
        tabs[(int)Tab.Settings].label.text = T("설정", "Settings", "設定", "设置");
        LayoutTabs();
    }

    /// <summary>Icon, label and the ⌄ slot, centred as one group in each third of the bar.</summary>
    private void LayoutTabs()
    {
        foreach (var cell in tabs)
        {
            // Long labels (English "Settings" with its chevron) shrink to stay inside their third of the bar.
            float extras = TabIcon + TabGap + ChevronGap + ChevronSize;
            float room = ((RectTransform)cell.button.transform).rect.width - 10f;
            cell.label.fontSize = cell.label.fontSizeMax = TabFont;
            float width = Mathf.Ceil(cell.label.GetPreferredValues(cell.label.text).x) + 2f;
            if (room > 0f && extras + width > room)
            {
                cell.label.fontSize = cell.label.fontSizeMax = Mathf.Max(11f, TabFont * (room - extras) / width);
                width = Mathf.Ceil(cell.label.GetPreferredValues(cell.label.text).x) + 2f;
            }
            cell.width = width;
            cell.label.rectTransform.sizeDelta = new Vector2(width, 30);
            PlaceTab(cell);
        }
    }

    private void PlaceTab(TabCell cell)
    {
        float e = Kit.Smooth(cell.open);
        // The ⌄ slot is always reserved, so opening a tab fades the chevron in without sliding the label.
        float group = TabIcon + TabGap + cell.width + ChevronGap + ChevronSize;
        float left = -group * .5f;
        cell.icon.rectTransform.anchoredPosition = new Vector2(left + TabIcon * .5f, 0);
        cell.label.rectTransform.anchoredPosition = new Vector2(left + TabIcon + TabGap + cell.width * .5f, 0);
        cell.chevron.rectTransform.anchoredPosition = new Vector2(left + TabIcon + TabGap + cell.width + ChevronGap + ChevronSize * .5f, 0);
        cell.chevron.enabled = e > .001f;
        var tint = cell.label.color; tint.a *= e; cell.chevron.color = tint;
        cell.chevron.rectTransform.localScale = Vector3.one * Mathf.Lerp(.5f, 1f, e);
    }

    /// <summary>The bar fills exactly the strip the authored ranking and settings panels leave at the bottom.</summary>
    private void SizeTabBar()
    {
        var view = StageManager.instance != null ? StageManager.instance.SettingsView : null;
        float unitPixels = Mathf.Abs(design.localScale.y) * menu.Canvas.scaleFactor;
        float height = view == null || unitPixels <= 0f ? DefaultBarHeight :
            view.NavigationHeight * view.Canvas.scaleFactor / unitPixels;
        height = Mathf.Clamp(height, 44f, 72f);
        if (Mathf.Abs(height - barHeight) < .01f) return;
        barHeight = height;
        tabBar.sizeDelta = new Vector2(0, barHeight);
        if (ShopOpen) AnimateSheet();
    }
}
