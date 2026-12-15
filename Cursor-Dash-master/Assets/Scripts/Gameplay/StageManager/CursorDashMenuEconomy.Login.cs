using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Copy = CursorDashGuestCopy;
using Kit = CursorDashUiKit;
using Glyph = CursorDashLineIcon.Glyph;

/// <summary>
/// Login is a state of the lobby, not a scene: the same board, circuits and floating cursor stay, and only the lobby chrome
/// (BEST, wallet, browse arrows, stats, start prompt, bottom bar) gives way. A glitching CURSOR DASH wordmark takes BEST's
/// place, the sign-in buttons take the start area and a language button sits at the top right. Choosing glitches the
/// wordmark out, BEST glitches in at the same spot, and the chrome fades back.
/// </summary>
public sealed partial class CursorDashMenuEconomy
{
    private enum Gate { Closed, Opening, Open, Leaving }

    /// <summary>The first lobby of an app run asks once; after a choice it opens directly until the player signs out.</summary>
    private static bool loginChosen;
    private const float WordVanish = .42f, ChromeDelay = .3f, ChromeFade = .4f, OpenSeconds = .55f;
    private const float GlitchEvery = 3.2f, GlitchFor = .3f;
    // Tiles sit low, above the footer: 100 × 76 with a 24 icon over a 14 name; stretched, icon and name sit side by side.
    private const float TilesFromBottom = 132f, TileWidth = 100f, TileHeight = 76f, TileGap = 10f;
    private const float TileIcon = 24f, TileIconY = 11f, TileLabelY = -17f, TileFont = Kit.TypeLabel, TileSpread = 10f;
    private readonly LoginTileView[] tiles = new LoginTileView[3];
    private int pickedTile = -1, shownTile = -1;
    private float pickedAt, tileOpen;
    private static readonly Color QuietLine = new Color(.957f, .949f, .98f, .32f);
    private Gate gate;
    private float gateAt, gateAge;
    private bool introOpen;
    private string gateLanguage;
    private RectTransform loginLayer, chromeRoot, wordmark, loginControls;
    private CursorDashLanguageList languageList;
    private TMP_Text languageCode;
    private CursorDashLineIcon languageChevron;
    private CanvasGroup loginFade, controlsFade, chromeFade;
    private TMP_Text wordTop, wordBottom, guestName, googleName, offlineName, loginStatus, loginFooter;
    private CursorDashGlitchGraphic glitchTop, glitchBottom;
    private Button guestButton, googleButton, offlineButton;

    /// <summary>1 when the lobby chrome is fully shown, 0 while login covers it.</summary>
    public float ChromeAlpha { get; private set; } = 1f;
    public bool LoginOpen => gate != Gate.Closed;
    private static bool GoogleAvailable => Application.platform == RuntimePlatform.WebGLPlayer;

    private void BuildLogin()
    {
        // Lobby chrome in one group so login can fade it as a whole; the cursor stays outside it.
        chromeRoot = Kit.Stretch("Lobby chrome", selector);
        chromeFade = chromeRoot.gameObject.AddComponent<CanvasGroup>();
        foreach (var item in new Transform[] { walletGroup, previousArrow, nextArrow, statRow, priceButton.transform, unlockNote.transform, lockRoot })
            item.SetParent(chromeRoot, false);

        loginLayer = Kit.Stretch("Login", design);
        var layer = loginLayer.gameObject.AddComponent<Canvas>();
        layer.overrideSorting = true; layer.sortingOrder = menu.Canvas.sortingOrder + 130;
        loginLayer.gameObject.AddComponent<GraphicRaycaster>();
        loginFade = loginLayer.gameObject.AddComponent<CanvasGroup>();

        wordmark = Kit.Rect("Wordmark", loginLayer, Mid, Vector2.zero, new Vector2(370, 110));
        wordTop = Word("CURSOR", new Vector2(0, 16), 60, 2);
        wordBottom = Word("DASH", new Vector2(0, -34), 29, 60);
        glitchTop = CursorDashGlitchGraphic.Attach(wordTop);
        glitchBottom = CursorDashGlitchGraphic.Attach(wordBottom);

        loginControls = Kit.Stretch("Login controls", loginLayer);
        controlsFade = loginControls.gameObject.AddComponent<CanvasGroup>();
        guestButton = LoginTile(0, "Guest login", Glyph.User, () => account.Login(account.NeedsNewGuest), false, out guestName);
        googleButton = LoginTile(1, "Google sign-in", Glyph.Google, () => account.BeginGoogle(), false, out googleName);
        offlineButton = LoginTile(2, "Offline", Glyph.Offline, ChooseOffline, true, out offlineName);
        loginStatus = Text("Login status", loginControls, Mid, Vector2.zero, new Vector2(330, 20), Kit.TypeLabel, TextAlignmentOptions.Center, Kit.Dim, false);
        loginFooter = Text("Login benefit", loginControls, new Vector2(.5f, 0), new Vector2(0, 28), new Vector2(360, 20), Kit.TypeLabel,
            TextAlignmentOptions.Center, Kit.Dim, false);
        BuildLanguageButton();
        loginLayer.gameObject.SetActive(false);
        if (account != null) account.Changed += OnSessionChanged;

        if (!loginChosen)
        {
            // A round launched straight from a scene load (practice, replay) never stops at login.
            if (CursorDashSession.IsPractice || CursorDashSession.EnterGameOnLoad) loginChosen = true;
            else OpenLogin(atStart: true);
        }
    }

    private TMP_Text Word(string value, Vector2 position, float size, float spacing)
    {
        var label = Kit.Label(value, wordmark, Mid, position, new Vector2(380, size * 1.2f), size, TextAlignmentOptions.Center, Kit.Ink, fonts, BoldFont);
        label.enableAutoSizing = false; label.fontSize = size; label.fontStyle = FontStyles.Italic; label.characterSpacing = spacing;
        label.overflowMode = TextOverflowModes.Overflow; label.text = value;
        label.fontFeatures = new List<UnityEngine.TextCore.OTL_FeatureTag>(); // No kerning: the spaced letters stay evenly spaced.
        return label;
    }

    private sealed class LoginTileView
    {
        public RectTransform root, icon;
        public Graphic iconGraphic;
        public Color iconColor;
        public float labelAlpha = 1f;
        public CanvasGroup fade;
        public Button button;
        public TMP_Text label;
        public float iconSize;
    }

    // Three tiles side by side: icon above a short name. Guest and Google take the white line; offline is quieter.
    private Button LoginTile(int index, string name, Glyph glyph, UnityEngine.Events.UnityAction tap, bool quiet, out TMP_Text label)
    {
        var tile = new LoginTileView { root = Kit.Rect(name, loginControls, Mid, Vector2.zero, new Vector2(TileWidth, TileHeight)) };
        // The tile's own fade sits on its holder; the hit area's group belongs to its press feedback.
        tile.fade = tile.root.gameObject.AddComponent<CanvasGroup>();
        tile.button = Kit.Hit("Tap", tile.root, Mid, Vector2.zero, Vector2.zero, () => PickTile(index, tap));
        Kit.Stretch((RectTransform)tile.button.transform);
        Kit.Border(tile.button.transform, quiet ? QuietLine : Kit.Ink, 2f);
        Color tint = quiet ? Kit.Dim : Kit.Ink;
        // Google's G keeps its own colours (no plate); it is drawn a touch smaller because it is a filled mark.
        tile.iconSize = glyph == Glyph.Google ? TileIcon - 2f : TileIcon;
        tile.iconColor = glyph == Glyph.Google ? Color.white : tint;
        tile.iconGraphic = Kit.Icon(glyph.ToString(), tile.button.transform, Mid, new Vector2(0, TileIconY), tile.iconSize, glyph, tile.iconColor);
        tile.icon = tile.iconGraphic.rectTransform;
        tile.label = Text("Name", tile.button.transform, Mid, new Vector2(0, TileLabelY), new Vector2(TileWidth - 10, 20), TileFont, TextAlignmentOptions.Center, tint, true);
        tile.labelAlpha = tint.a;
        tiles[index] = tile;
        label = tile.label;
        return tile.button;
    }

    private void PickTile(int index, UnityEngine.Events.UnityAction tap)
    {
        if (pickedTile >= 0 || (gate != Gate.Open && gate != Gate.Opening)) return;
        pickedTile = shownTile = index; pickedAt = Time.unscaledTime;
        tap();
    }

    // The chosen tile stretches across the row with its icon and name side by side in the middle; the others fade away.
    // If sign-in stops without success (cancelled, failed) the row folds back into three tiles.
    private void PresentTiles(float dt)
    {
        if (pickedTile >= 0 && (gate == Gate.Open || gate == Gate.Opening) && !account.SigningIn && Time.unscaledTime - pickedAt > .6f) pickedTile = -1;
        tileOpen = Mathf.MoveTowards(tileOpen, pickedTile >= 0 ? 1f : 0f, dt / .38f);
        // The other tiles clear out first; the chosen one starts stretching a beat later.
        float e = Kit.Smooth((tileOpen - .12f) / .88f), clear = Kit.Smooth(tileOpen / .3f);
        float row = -design.rect.height * .5f + TilesFromBottom, pitch = TileWidth + TileGap, full = TileWidth * 3 + TileGap * 2;
        loginStatus.rectTransform.anchoredPosition = new Vector2(0, row + TileHeight * .5f + 18);
        for (int i = 0; i < tiles.Length; i++)
        {
            var tile = tiles[i];
            float home = (i - 1) * pitch;
            bool chosen = i == shownTile && e > 0f;
            tile.root.anchoredPosition = new Vector2(chosen ? Mathf.Lerp(home, 0f, e) : home, row);
            tile.root.sizeDelta = new Vector2(chosen ? Mathf.Lerp(TileWidth, full, e) : TileWidth, TileHeight);
            tile.fade.alpha = i == shownTile ? 1f : 1f - clear;
            tile.fade.interactable = tile.fade.blocksRaycasts = tileOpen <= 0f;
            // The contents swap layouts behind a quick fade (stacked → side by side) while the frame stretches,
            // so the icon never slides through the name.
            bool wide = chosen && e >= .5f;
            float shown = chosen ? Kit.Smooth(Mathf.Abs(2f * e - 1f)) : 1f;
            float nameWidth = Mathf.Ceil(tile.label.GetPreferredValues(tile.label.text).x);
            float content = tile.iconSize + TileSpread + nameWidth;
            tile.icon.anchoredPosition = wide ? new Vector2(-content * .5f + tile.iconSize * .5f, 0f) : new Vector2(0f, TileIconY);
            tile.label.rectTransform.anchoredPosition = wide ? new Vector2(-content * .5f + tile.iconSize + TileSpread + nameWidth * .5f, 0f) : new Vector2(0f, TileLabelY);
            tile.label.rectTransform.sizeDelta = new Vector2(wide ? nameWidth + 6 : TileWidth - 10, 20);
            var tint = tile.iconColor; tint.a *= shown; tile.iconGraphic.color = tint;
            tile.label.alpha = tile.labelAlpha * shown;
        }
        if (tileOpen <= 0f) shownTile = -1;
    }

    // Top right, mirroring the wallet: globe, the current code and a small chevron; the list unrolls below it.
    private void BuildLanguageButton()
    {
        var button = Kit.Hit("Language", loginControls, new Vector2(1, 1), new Vector2(-50, -34), new Vector2(84, 40), () => languageList.Toggle());
        Kit.Icon("Globe", button.transform, new Vector2(0, .5f), new Vector2(14, 0), 20, Glyph.Globe, Kit.Ink);
        languageCode = Kit.Label("Code", button.transform, new Vector2(0, .5f), new Vector2(46, 0), new Vector2(30, 24), Kit.TypeLabel, TextAlignmentOptions.Center, Kit.Ink, fonts, BoldFont);
        languageChevron = Kit.Icon("Open", button.transform, new Vector2(0, .5f), new Vector2(72, 0), 14, Glyph.Down, Kit.Dim);
        languageList = CursorDashLanguageList.Create(loginControls, new Vector2(1, 1), new Vector2(-74, -58), 124, 40, Kit.TypeLabel, true, fonts, BoldFont, ChooseLanguage);
    }

    private void ShowLanguages(bool show) { if (languageList != null) languageList.Show(show); }

    private void ChooseLanguage(string code)
    {
        if (code == CursorDashTuning.MenuLanguage) return;
        CursorDashTuning.SetMenuLanguage(code);
        CursorDashTuning.SaveUser(out _);
    }

    /// <summary>Shows login over the lobby. At app start it is part of CursorDashAppIntro (lights, circuits, cursor,
    /// then the wordmark glitches in and the tiles follow); after signing out the wordmark glitches in at once.</summary>
    public void OpenLogin(bool atStart = false)
    {
        if (gate == Gate.Open || gate == Gate.Opening) return;
        gate = Gate.Opening; gateAt = Time.unscaledTime; gateAge = 0f; introOpen = atStart;
        if (atStart) CursorDashAppIntro.Arm();
        loginLayer.gameObject.SetActive(true);
        loginFade.alpha = 1f;
        controlsFade.alpha = 0f;
        glitchTop.Present(1f, 0f, 0); glitchBottom.Present(1f, 0f, 7);
        loginControls.anchoredPosition = Vector2.zero;
        pickedTile = shownTile = -1; tileOpen = 0f;
        ShowLanguages(false);
        if (atStart) ChromeAlpha = 0f;
        CursorDashGlitch.BestHeld = true;
        gateLanguage = null;
        RefreshLogin();
    }

    private void ChooseOffline() { account.SignOut(); LeaveLogin(); }

    private void OnSessionChanged() { if (gate == Gate.Open || gate == Gate.Opening) RefreshLogin(); }

    private void RefreshLogin()
    {
        if (gate != Gate.Open && gate != Gate.Opening) return;
        if (account.SignedIn && !account.SigningIn) { LeaveLogin(); return; }
        bool busy = account.SigningIn;
        guestButton.interactable = offlineButton.interactable = !busy;
        googleButton.interactable = GoogleAvailable && !busy;
        guestName.text = busy ? Copy.Text(Copy.Line.Connecting) : account.NeedsNewGuest ? Copy.Text(Copy.Line.NewGuest) :
            T("게스트", Copy.Text(Copy.Line.Guest, "en"), Copy.Text(Copy.Line.Guest, "ja"), Copy.Text(Copy.Line.Guest, "zh-Hans"));
        loginStatus.text = account.LoginError;
        if (gateLanguage == CursorDashTuning.MenuLanguage) return;
        gateLanguage = CursorDashTuning.MenuLanguage;
        offlineName.text = Copy.Text(Copy.Line.Offline);
        googleName.text = "Google";
        languageCode.text = gateLanguage == "ko" ? "KO" : gateLanguage == "en" ? "EN" : gateLanguage == "ja" ? "JP" : "CN";
        loginFooter.text = T("로그인하여 보상을 얻고 랭킹에 도전하세요", "Sign in to earn rewards and climb the ranking",
            "ログインして報酬を獲得し、ランキングに挑戦しよう", "登录领取奖励，挑战排行榜");
    }

    private void LeaveLogin()
    {
        if (gate != Gate.Open && gate != Gate.Opening) return;
        loginChosen = true;
        gate = Gate.Leaving; gateAt = Time.unscaledTime;
        guestButton.interactable = googleButton.interactable = offlineButton.interactable = false;
        ShowLanguages(false);
        flow.RefreshBest();
        dirty = true;
    }

    private void PresentLogin()
    {
        if (gate == Gate.Closed) { ChromeAlpha = 1f; ApplyChrome(); return; }
        float now = Time.unscaledTime, t = now - gateAt;
        // Clamped: a long first frame after loading must not skip the opening glitch.
        gateAge += Mathf.Min(Time.unscaledDeltaTime, .05f);
        int step = CursorDashGlitch.Step(now);
        if (gateLanguage != CursorDashTuning.MenuLanguage) RefreshLogin();
        languageChevron.rectTransform.localEulerAngles = new Vector3(0, 0, 180f * Kit.EaseOut(languageList.Openness));

        // The wordmark sits exactly where BEST is drawn.
        wordmark.anchoredPosition = Kit.Local(design, flow.BestScreenCenter, menu.Canvas) - design.rect.center;
        PresentTiles(Time.unscaledDeltaTime);

        switch (gate)
        {
            case Gate.Opening:
            {
                // Signing out: the chrome steps back, BEST is gone, and the wordmark glitches in where it was.
                // App start: the chrome is already hidden and the same entrance runs on the intro's clock.
                float o = introOpen ? CursorDashAppIntro.Elapsed - CursorDashAppIntro.TitleAt : gateAge;
                if (!introOpen) ChromeAlpha = 1f - Kit.Smooth(o / .25f);
                float p = Mathf.Clamp01((o - .12f) / .4f);
                glitchTop.Present(1f, p <= 0f ? 0f : 1f - (1f - p) * (1f - p), step);
                glitchBottom.Present(1f, Mathf.Clamp01(p * 1.2f - .2f), step + 7);
                controlsFade.alpha = Kit.Smooth((o - .25f) / .3f);
                if (o >= OpenSeconds) { gate = Gate.Open; gateAt = now; gateAge = 0f; introOpen = false; glitchTop.Stop(); glitchBottom.Stop(); }
                break;
            }
            case Gate.Open:
            {
                ChromeAlpha = 0f; controlsFade.alpha = 1f;
                bool reduced = CursorDashTuning.VfxIntensity <= 0;
                float burst = gateAge % GlitchEvery;
                if (!reduced && gateAge > 1f && burst < GlitchFor)
                {
                    float strength = Mathf.Sin(burst / GlitchFor * Mathf.PI);
                    glitchTop.Present(strength, 1f, step); glitchBottom.Present(strength, 1f, step + 7);
                }
                else { glitchTop.Stop(); glitchBottom.Stop(); }
                break;
            }
            case Gate.Leaving:
            {
                // The wordmark glitches away in place, then BEST glitches in at the same spot and the chrome returns.
                float p = Mathf.Clamp01(t / WordVanish);
                glitchTop.Present(1f, 1f - p * p, step); glitchBottom.Present(1f, 1f - p, step + 7);
                float gone = Kit.Smooth(t / .35f);
                controlsFade.alpha = 1f - gone;
                // BEST starts glitching in while the last bands of the wordmark are still breaking up, so the spot is never empty.
                if (t >= WordVanish * .75f) CursorDashGlitch.BestHeld = false;
                ChromeAlpha = Kit.Smooth((t - ChromeDelay) / ChromeFade);
                if (t >= ChromeDelay + ChromeFade)
                {
                    gate = Gate.Closed; ChromeAlpha = 1f;
                    glitchTop.Stop(); glitchBottom.Stop();
                    loginLayer.gameObject.SetActive(false);
                }
                break;
            }
        }
        bool live = gate == Gate.Open || gate == Gate.Opening && (introOpen ? CursorDashAppIntro.Elapsed - CursorDashAppIntro.TitleAt : gateAge) > .25f;
        controlsFade.interactable = controlsFade.blocksRaycasts = live;
        ApplyChrome();
    }

    private void ApplyChrome()
    {
        if (chromeFade == null) return;
        chromeFade.alpha = ChromeAlpha;
        chromeFade.interactable = chromeFade.blocksRaycasts = ChromeAlpha >= 1f;
    }

    private void DisposeLogin()
    {
        if (account != null) account.Changed -= OnSessionChanged;
        CursorDashGlitch.BestHeld = false;
    }
}
