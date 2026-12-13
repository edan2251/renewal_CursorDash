using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;
using Glyph = CursorDashLineIcon.Glyph;

/// <summary>
/// Lobby look for the authored sheets and pause card, applied at runtime so the prefab stays as authored:
/// one ink colour, the lobby sheet colour, square line buttons, and the pause controls drawn as icons
/// with "continue" at the Nexus point. Leaving a round from pause asks once.
/// </summary>
public sealed partial class CursorDashSettingsView
{
    private bool themed, confirmQuit;
    private TMP_Text myPlace;
    private CursorDashLanguageList languageMenu;
    private CursorDashLineIcon languageChevron, accountIcon;
    private RectTransform quitLayer;
    private GameObject pauseContent;

    public void ApplyLobbyTheme()
    {
        if (themed) return;
        themed = true;
        if (fonts == null) PrepareRendering();
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic is TMP_SubMeshUI) continue;
            switch (ColorUtility.ToHtmlStringRGB(graphic.color))
            {
                case "060911": graphic.color = new Color(Kit.Sheet.r, Kit.Sheet.g, Kit.Sheet.b, graphic.color.a); break;
                case "3DE0CF": case "40DECF": graphic.color = Kit.Ink; break;
                case "EBF5FA": graphic.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, graphic.color.a); break;
                case "91A8BA": case "9EBDC9": graphic.color = Kit.Dim; break;
                case "5C788A": graphic.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, .18f); break;
                case "576E80": graphic.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, graphic.color.a > .4f ? .12f : .08f); break;
                case "131D29":
                    // Filled secondary buttons become the lobby's square line button.
                    graphic.color = Color.clear;
                    Kit.Border(graphic.transform, Kit.Ink, 2f).transform.SetAsFirstSibling();
                    break;
            }
        }
        if (sheetSurface != null)
        {
            var line = Kit.Fill(sheetSurface.transform, Kit.Ink, "Top line");
            line.rectTransform.anchorMin = new Vector2(0, 1); line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.offsetMin = new Vector2(0, -2); line.rectTransform.offsetMax = Vector2.zero;
        }
        rankingTextColor = Kit.Ink; rankingNumberColor = Kit.Dim; myRankColor = Kit.Gold;
        ThemePersonalRow();
        ThemeAccountButtons();
        BuildLanguageMenu();
        foreach (var row in rows)
            if (row.slider != null && row.slider.handleRect != null) row.slider.handleRect.sizeDelta = new Vector2(14, 14);
        ThemePause();
    }

    // ---- Account buttons (ranking panel) ----

    private const float AccountY = -666f, AccountWidth = 214f, AccountHeight = 52f, AccountGap = 14f;

    /// <summary>Log out / Google link in the lobby's square line style: white line, icon, name; Google keeps its own colour G.</summary>
    private void ThemeAccountButtons()
    {
        if (guestAction != null) accountIcon = ThemeAccountButton(guestAction, guestActionLabel, Glyph.LogOut);
        if (googleLink != null) ThemeAccountButton(googleLink, googleLinkLabel, Glyph.Google);
        LayoutAccountButtons();
    }

    private CursorDashLineIcon ThemeAccountButton(Button button, TMP_Text label, Glyph glyph)
    {
        var plate = button.GetComponent<Image>();
        if (plate != null) plate.color = Color.clear;
        button.transition = Selectable.Transition.None;
        if (button.GetComponent<CanvasGroup>() == null) button.gameObject.AddComponent<CanvasGroup>();
        if (button.GetComponent<CursorDashPressFeedback>() == null) button.gameObject.AddComponent<CursorDashPressFeedback>();
        Kit.Border(button.transform, Kit.Ink, 2f).transform.SetAsFirstSibling();
        CursorDashLineIcon icon;
        // Google's G is the same plate-less, full-colour mark as on the login tiles (2 smaller than the line icons,
        // since a filled logo reads larger than strokes).
        if (glyph == Glyph.Google) icon = Kit.Icon("Google", button.transform, new Vector2(0, .5f), new Vector2(30, 0), 20, glyph, Color.white);
        else icon = Kit.Icon(glyph.ToString(), button.transform, new Vector2(0, .5f), new Vector2(30, 0), 22, glyph, Kit.Ink);
        if (label != null)
        {
            var r = label.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f);
            r.offsetMin = new Vector2(50, 2); r.offsetMax = new Vector2(-12, -2);
            label.alignment = TextAlignmentOptions.Center; label.color = Kit.Ink;
            label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = 17;
        }
        return icon;
    }

    // Side by side when both show (a guest can link Google), the account button alone otherwise.
    private void LayoutAccountButtons()
    {
        bool both = googleLink != null && googleLink.gameObject.activeSelf;
        if (guestAction != null)
        {
            var r = (RectTransform)guestAction.transform; r.sizeDelta = new Vector2(AccountWidth, AccountHeight);
            r.anchoredPosition = new Vector2(both ? -(AccountWidth + AccountGap) * .5f : 0, AccountY);
        }
        if (googleLink != null)
        {
            var r = (RectTransform)googleLink.transform; r.sizeDelta = new Vector2(AccountWidth, AccountHeight);
            r.anchoredPosition = new Vector2((AccountWidth + AccountGap) * .5f, AccountY);
        }
    }

    private void PresentAccountButtons(bool signed)
    {
        if (accountIcon != null) accountIcon.Kind = signed ? Glyph.LogOut : Glyph.User;
        LayoutAccountButtons();
    }

    /// <summary>The personal line takes the table's columns: place (in the highlight colour), name, best.</summary>
    private void ThemePersonalRow()
    {
        if (cloudPlayer == null || rankingRows == null || rankingRows.Length == 0 || rankingRows[0].place == null) return;
        var name = cloudPlayer.rectTransform;
        float y = name.anchoredPosition.y;
        name.anchoredPosition = new Vector2(-45, y); name.sizeDelta = new Vector2(240, name.sizeDelta.y);
        myPlace = Instantiate(cloudPlayer, cloudPlayer.transform.parent, false);
        myPlace.name = "My place";
        myPlace.rectTransform.anchoredPosition = new Vector2(-204, y);
        myPlace.rectTransform.sizeDelta = new Vector2(52, name.sizeDelta.y);
        myPlace.alignment = TextAlignmentOptions.MidlineLeft;
        // The whole personal line (place, name, best) is in the highlight colour.
        myPlace.color = Kit.Gold; cloudPlayer.color = Kit.Gold;
        if (cloudScore != null) cloudScore.color = Kit.Gold;
        myPlace.text = "—";
        fonts?.Bind(myPlace, cloudPlayer.font);
    }

    /// <summary>The language button unrolls the shared language list above itself; the current language is lit with a check.</summary>
    private void BuildLanguageMenu()
    {
        if (languageButton == null) return;
        var button = (RectTransform)languageButton.transform;
        var parent = (RectTransform)button.parent;
        var sample = languageLabel != null ? languageLabel : cloudPlayer;
        languageChevron = Kit.Icon("Open", button, new Vector2(.5f, .5f), new Vector2(58, 0), 16, Glyph.Down, Kit.Dim);
        languageChevron.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
        float top = button.anchoredPosition.y + button.sizeDelta.y * .5f + 6f;
        languageMenu = CursorDashLanguageList.Create(parent, button.anchorMin, new Vector2(button.anchoredPosition.x, top),
            Mathf.Max(150f, button.sizeDelta.x), 48f, 18f, false, fonts, sample.font, ChooseLanguage);
    }

    private void LanguagePressed()
    {
        if (owner == null) return;
        if (languageMenu == null) { owner.CycleMenuLanguage(); return; }
        languageMenu.Toggle();
    }

    private void ShowLanguageMenu(bool show) { if (languageMenu != null) languageMenu.Show(show); }

    // The chevron points up (where the list opens) and turns over while the list is out.
    private void PresentLanguageChevron()
    {
        if (languageChevron != null && languageMenu != null)
            languageChevron.rectTransform.localEulerAngles = new Vector3(0, 0, 180f - 180f * Kit.EaseOut(languageMenu.Openness));
    }

    private void ChooseLanguage(string code) => owner?.SetMenuLanguage(code);

    private void ThemePause()
    {
        // The animated card holds the controls; the question sits beside it in the same placement.
        var content = pauseAnimation;
        if (content == null || pausePlacement == null) return;
        pauseContent = content.gameObject;
        TMP_Text sample = resume.GetComponentInChildren<TMP_Text>(true);
        var title = content.Find("Pause title"); if (title != null) title.gameObject.SetActive(false);
        var accent = content.Find("Continue accent"); if (accent != null) accent.gameObject.SetActive(false);

        // The placement is 530 tall: its middle is the Nexus point, where play continues.
        const float middle = -265f;
        Iconize(resume, Glyph.Play, new Vector2(0, middle), new Vector2(150, 150), 120);
        Iconize(retry, Glyph.Replay, new Vector2(-64, middle - 130), new Vector2(64, 64), 34);
        Iconize(home, Glyph.Home, new Vector2(64, middle - 130), new Vector2(64, 64), 34);
        PauseSlider("user.master", Glyph.Volume, middle - 210);
        PauseSlider("user.vfxReduction", Glyph.Effects, middle - 262);

        confirmQuit = true;
        quitLayer = Kit.Stretch("Leave round", pausePlacement);
        var center = Kit.Rect("Question", quitLayer, new Vector2(.5f, 1), new Vector2(0, -265), new Vector2(360, 160));
        var question = Kit.Label("Title", center, new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(360, 40), 28, TextAlignmentOptions.Center, Kit.Ink, fonts, sample.font);
        question.text = Kit.T("이번 판 종료", "End this round", "このラウンドを終了", "结束本局");
        var cancel = Kit.TextButton("Cancel", center, new Vector2(.5f, 1), new Vector2(-89, -110), new Vector2(166, 66), Kit.ButtonStyle.Line,
            () => ShowQuit(false), fonts, sample.font, null, out var cancelLabel);
        cancelLabel.text = Kit.T("취소", "Cancel", "キャンセル", "取消"); cancelLabel.fontSize = cancelLabel.fontSizeMax = 22;
        var leave = Kit.TextButton("Leave", center, new Vector2(.5f, 1), new Vector2(89, -110), new Vector2(166, 66), Kit.ButtonStyle.Fill,
            () => { ShowQuit(false); owner?.Home(); }, fonts, sample.font, null, out var leaveLabel);
        leaveLabel.text = Kit.T("종료", "End", "終了", "结束"); leaveLabel.fontSize = leaveLabel.fontSizeMax = 22;
        quitLayer.gameObject.SetActive(false);
    }

    private void Iconize(Button button, Glyph glyph, Vector2 center, Vector2 size, float iconSize)
    {
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1); rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = center; rect.sizeDelta = size;
        foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.gameObject.SetActive(false);
        Kit.Icon(glyph.ToString(), rect, new Vector2(.5f, .5f), Vector2.zero, iconSize, glyph, Kit.Ink);
    }

    private void PauseSlider(string key, Glyph glyph, float y)
    {
        var row = pauseAnimation.Find(key) as RectTransform;
        if (row == null) return;
        foreach (var label in row.GetComponentsInChildren<TMP_Text>(true)) label.gameObject.SetActive(false);
        var slider = row.GetComponentInChildren<Slider>(true);
        if (slider == null) return;
        var bar = (RectTransform)slider.transform;
        row.anchorMin = row.anchorMax = new Vector2(.5f, 1); row.pivot = new Vector2(.5f, .5f);
        row.anchoredPosition = new Vector2(0, y); row.sizeDelta = new Vector2(400, 48);
        bar.anchorMin = bar.anchorMax = new Vector2(.5f, .5f); bar.pivot = new Vector2(.5f, .5f);
        bar.anchoredPosition = new Vector2(30, 0); bar.sizeDelta = new Vector2(320, 48);
        // Track, fill and handle areas were authored at a fixed 460 width; they now follow the shorter bar.
        foreach (Transform part in bar)
        {
            var area = (RectTransform)part;
            area.anchorMin = new Vector2(0, area.anchorMin.y); area.anchorMax = new Vector2(1, area.anchorMax.y);
            area.sizeDelta = new Vector2(0, area.sizeDelta.y); area.anchoredPosition = new Vector2(0, area.anchoredPosition.y);
        }
        Kit.Icon(glyph.ToString(), row, new Vector2(.5f, .5f), new Vector2(-168, 0), 34, glyph, Kit.Ink);
    }

    private void HomePressed()
    {
        if (owner == null) return;
        if (confirmQuit && quitLayer != null) { ShowQuit(true); return; }
        owner.Home();
    }

    private void ShowQuit(bool show)
    {
        if (quitLayer == null) return;
        quitLayer.gameObject.SetActive(show);
        if (pauseContent != null) pauseContent.SetActive(!show);
    }

    /// <summary>A closed pause always reopens on its controls, not on the question.</summary>
    private void ResetQuit(float pauseAlpha) { if (pauseAlpha <= 0f && quitLayer != null && quitLayer.gameObject.activeSelf) ShowQuit(false); }
}
