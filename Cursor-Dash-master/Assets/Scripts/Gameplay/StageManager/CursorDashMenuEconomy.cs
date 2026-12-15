using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;

public sealed partial class CursorDashMenuEconomy : MonoBehaviour
{
    private CursorDashSpaceFlow flow;
    private CursorDashMainMenuView menu;
    private CursorDashGuestSession account;
    private RectTransform safeArea, design, selector, sheet, dimmer, result, statRow;
    private Button unlockButton, walletButton, packButton, removeButton, yesButton, cancelButton, modeButton;
    private TMP_Text balance, notice, sheetBalance, yesText, cancelText, resultAmount, modeLabel;
    private bool checkingOut, changingTestWallet;
    private string modeAtCheckout;
    private CanvasGroup selectorFade, sheetFade;
    private float sheetProgress;
    private bool closingSheet;
    private readonly CursorDashViewFonts fonts = new CursorDashViewFonts();
    private int selected;
    private bool dirty = true, userBrowsed;
    private string confirming, message, pendingId, pendingProduct, knownLanguage;
    private Action<PurchaseResult> purchaseCallback;
    private float suppressThrough;
    private TestMode testMode;
    private Rect previousSafe;
    private Vector2 previousCanvas;
    private long previousResultAmount = -1, displayedCurrency = -1;
    // The award counts up: from zero when the result appears, and from where it is when an ad doubles it.
    private long awardFrom, awardTo, awardValue;
    private float awardRollAge, awardRollSeconds, awardPulse = 1f;
    private float confirmAge;
    private const float ConfirmIconY = 86.5f, ConfirmBobHeight = 6f, ConfirmBobLean = 3f, ConfirmBobSeconds = 1.6f;
    private const float AwardDelay = .25f, RewardSlideSeconds = .32f, RewardBlinkAt = .75f;
    private string failedUnlock, viewedAccount;
    private float unlockMessageUntil;
    private int previousResultState = -1;
    private enum LobbyState { Hidden, Shown, Leaving }
    private LobbyState lobby;
    private bool lastResult, hiddenForSheet;
    private float showcaseAge = 1f;
    // Round award: -1 until the ad offer appears; the offer pops over the score, then moves beside "+N".
    private float rewardAge = -1f, rewardBlend, rewardAlpha;
    private Vector2 awardRow;

    public bool ShopOpen => dimmer != null && dimmer.gameObject.activeSelf;
    public bool AllowsStart => gate == Gate.Closed && !ShopOpen && Time.unscaledTime >= suppressThrough && Owned(Current.Id);
    public bool ShowsStartPrompt => Owned(Current.Id) && !Breaking;
    private DashCursor Current => DashCursor.All[selected];
    private bool Online => account != null && account.SignedIn;
    private bool Ready => account != null && account.ShopReady;
    private bool CanTestHere => Application.isEditor || Debug.isDebugBuild;
    private bool Owned(string id) => id == "classic" || Ready && account.ShopHasCursor(id);
    private static string N(long n) => n.ToString("N0", CultureInfo.InvariantCulture);
    private static string T(string ko, string en, string ja, string zh) => Kit.T(ko, en, ja, zh);
    /// <summary>Store prices are in won: "1,500원" in Korean, "₩1,500" in the other menu languages.</summary>
    private static string Price(DummyProduct product) => product == null ? "" :
        CursorDashTuning.MenuLanguage == "ko" ? product.price : "₩" + product.price.Replace("원", "").Trim();

    public void Initialize(CursorDashSpaceFlow owner, CursorDashMainMenuView view, TestMode mode)
    {
        flow = owner; menu = view; account = CursorDashGuestSession.Open();
        testMode = mode; viewedAccount = account?.ShopOwner;
        if (Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var page))
            foreach (string field in page.Query.TrimStart('?').Split('&'))
            {
                if (field == "iapTest=pending") testMode = TestMode.Pending;
                if (field == "iapTest=fail") testMode = TestMode.AlwaysFail;
            }
        Build();
        var settingsView = StageManager.instance != null ? StageManager.instance.SettingsView : null;
        if (settingsView != null)
        {
            settingsView.LobbyOpensPanels = true; settingsView.ApplyLobbyTheme();
            // Ranking and settings rise over the lobby (like the shop sheet), under the bottom bar.
            var sheetCanvas = settingsView.GetComponentInParent<Canvas>();
            if (sheetCanvas != null) sheetCanvas.rootCanvas.sortingOrder = menu.Canvas.sortingOrder + 170;
        }
        DummyIAP.ShowConfirmation = ShowConfirmation;
        if (account != null) account.WalletChanged += OnWalletChange;
        UpdateLayout();
        SelectInitial();
        Refresh();
    }

    private void SelectInitial()
    {
        int index = Array.FindIndex(DashCursor.All, c => c.Id == account?.ShopEquipped);
        selected = Math.Max(0, index);
        ApplyPreview();
        browseAge = 1f; dragX = 0f; showcaseOut.enabled = false;
        AnimateStats(0f, true);
    }

    /// <summary>Segments out of 8 for a 100-based cursor stat (classic = 5).</summary>
    public static int StatSegments(int value) => Mathf.Clamp(Mathf.RoundToInt((value - 60) / 8f), 1, 8);

    private void ApplyPreview()
    {
        var player = PlayerCharacterController.instance;
        var original = player == null ? null : player.BaseArtwork;
        showcase.sprite = CursorArtwork.For(Current, original);
        // The list has ends: no "previous" on the first cursor, no "next" on the last.
        previousArrow.gameObject.SetActive(selected > 0);
        nextArrow.gameObject.SetActive(selected < DashCursor.All.Length - 1);
        tailTarget = StatSegments(Current.Tail);
        turnTarget = StatSegments(Current.Turn);
    }

    /// <summary>Lit segments follow a fractional level, so a change fills or drains through the bar.</summary>
    private static void Paint(CursorDashBox[] cells, float level)
    {
        for (int k = 0; k < cells.Length; k++)
            cells[k].color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, Mathf.Lerp(.18f, 1f, Mathf.Clamp01(level - k)));
    }

    private void AnimateStats(float dt, bool snap)
    {
        float ease = snap ? 1f : 1f - Mathf.Exp(-dt * 11f);
        float tail = Mathf.Abs(tailTarget - shownTail) < .01f ? tailTarget : Mathf.Lerp(shownTail, tailTarget, ease);
        float turn = Mathf.Abs(turnTarget - shownTurn) < .01f ? turnTarget : Mathf.Lerp(shownTurn, turnTarget, ease);
        if (!snap && tail == shownTail && turn == shownTurn) return;
        shownTail = tail; shownTurn = turn;
        Paint(tailSegments, shownTail); Paint(turnSegments, shownTurn);
    }

    private void OnWalletChange()
    {
        dirty = true;
        if (viewedAccount != account.ShopOwner)
        {
            viewedAccount = account.ShopOwner;
            bool keepSelection = changingTestWallet && userBrowsed;
            userBrowsed = keepSelection;
            failedUnlock = pendingId = pendingProduct = null;
            if (confirming != null) Confirm(false);
            checkingOut = false; message = null;
            if (!changingTestWallet && ShopOpen) CloseSheet();
            if (!keepSelection) SelectInitial();
        }
        else if (!userBrowsed && Ready && account.ShopEquipped != Current.Id) SelectInitial();
        if (pendingId != null && account.LastWalletEvent != null)
        {
            if (account.LastWalletEvent == "ok:" + pendingId) { CursorDashAnalytics.Purchase(pendingProduct, PurchaseState.Success); CollectPurchase(pendingProduct); if (pendingProduct == DummyIAP.NoAdsId) PlayNoAds(); SetNotice(PurchaseState.Success); pendingId = pendingProduct = null; }
            else if (account.LastWalletEvent == "failed:" + pendingId) { CursorDashAnalytics.Purchase(pendingProduct, PurchaseState.Failed); SetNotice(PurchaseState.Failed); pendingId = pendingProduct = null; }
        }
    }

    private void Browse(int step)
    {
        int next = Mathf.Clamp(selected + step, 0, DashCursor.All.Length - 1);
        if (!flow.IsMenu || ShopOpen || next == selected) return;
        // The current cursor slides out the way the list moves; the next one slides in from the other side.
        showcaseOut.sprite = showcase.sprite; showcaseOut.color = showcase.color;
        outFrom = dragX; dragX = 0f; browseDir = next > selected ? 1 : -1; browseAge = 0f;
        selected = next;
        userBrowsed = true; failedUnlock = null; breakAt = -1f; SuppressTap();
        if (Owned(Current.Id) && Ready) account.EquipShopCursor(Current.Id);
        ApplyPreview(); dirty = true;
    }
    private void Unlock()
    {
        if (!flow.IsMenu || ShopOpen || Owned(Current.Id) || account.ShopPendingUnlock(Current.Id)) return;
        SuppressTap();
        if (!Ready || account.ShopCoins < Current.Price) { OpenSheet(); return; }
        var cursor = Current;
        account.UnlockShopCursor(cursor, ok => {
            if (this == null) return;
            if (ok) CursorDashAnalytics.Spend(cursor.Price, "cursor_unlock");
            if (ok && Current == cursor) { account.EquipShopCursor(cursor.Id); StartBreak(); }
            if (!ok && Current == cursor) { failedUnlock = cursor.Id; unlockMessageUntil = Time.unscaledTime + 2.5f; }
            SuppressTap(); dirty = true;
        });
    }

    private void WatchReward()
    {
        var stage = StageManager.instance;
        if (stage == null || !stage.CanWatchResultAd) return;
        SuppressTap();
        stage.WatchResultAd();
    }

    private void SuppressTap() { suppressThrough = Time.unscaledTime + .12f; flow.RequireFreshTap(); }
    private void OpenSheet()
    {
        if (!flow.IsMenu) return;
        confirming = null; message = null;
        closingSheet = false;
        sheetProgress = 0; sheetFade.alpha = 0; sheetFade.interactable = true;
        sheet.anchoredPosition = Vector2.down * SheetHeight;
        // From an open ranking or settings panel the shop takes its place, rising like every tab.
        CursorDashSettingsUI.Instance?.CloseNow();
        dimmer.gameObject.SetActive(true); SuppressTap(); dirty = true;
        if (Online && !Ready) account.RetryWallet();
    }
    private void CloseSheet()
    {
        CursorDashAudio.Play(SoundCue.Back);
        if (confirming != null) { Confirm(false); return; }
        message = null;
        closingSheet = true;
        sheetFade.interactable = false;
        if (!flow.IsMenu) dimmer.gameObject.SetActive(false);
        SuppressTap(); dirty = true;
    }
    private void ChangeWallet()
    {
        if (!CanTestHere || confirming != null || checkingOut && !account.WalletRetrying) return;
        changingTestWallet = true;
        try { account.SetDeviceTesting(!account.DeviceTesting); }
        finally { changingTestWallet = false; }
        if (Online && !account.DeviceTesting) account.RetryWallet();
        SuppressTap(); dirty = true;
    }

    private void ResetTestWallet()
    {
        if (!CanTestHere || !account.DeviceTesting || confirming != null || checkingOut) return;
        account.ResetDeviceTesting();
        userBrowsed = false; failedUnlock = pendingId = pendingProduct = null;
        SelectInitial(); SuppressTap(); dirty = true;
        message = T("테스트 지갑을 초기화했습니다", "Test wallet reset", "テストウォレットをリセットしました", "已重置测试钱包");
    }

    private void AnimateSheet()
    {
        if (!ShopOpen) return;
        sheetProgress = Mathf.MoveTowards(sheetProgress, closingSheet ? 0f : 1f, Time.unscaledDeltaTime / (closingSheet ? .12f : .2f));
        float eased = Kit.EaseOut(sheetProgress);
        sheetFade.alpha = Mathf.Clamp01(sheetProgress * 2f);
        // The sheet rests on the bottom bar.
        sheet.anchoredPosition = new Vector2(0, barHeight - (1f - eased) * (SheetHeight + barHeight));
        bool asking = confirming != null;
        if (confirmLayer.gameObject.activeSelf != asking && asking) { confirmLayer.gameObject.SetActive(true); confirmFade.alpha = 0; confirmAge = 0f; }
        if (confirmLayer.gameObject.activeSelf)
        {
            // The item bobs gently above its amount, like the lobby cursor: inviting, while the numbers stay still to read.
            confirmAge += Time.unscaledDeltaTime;
            float calm = CursorDashTuning.VfxIntensity;
            float phase = confirmAge * Mathf.PI * 2f / ConfirmBobSeconds;
            float rise = (1f - Kit.EaseOut(confirmAge / .3f)) * -14f;
            var bob = new Vector2(0, ConfirmIconY + rise + ConfirmBobHeight * Mathf.Sin(phase) * calm);
            float lean = ConfirmBobLean * Mathf.Sin(phase - .9f) * calm;
            confirmCurrency.rectTransform.anchoredPosition = confirmBlock.anchoredPosition = bob;
            confirmCurrency.rectTransform.localEulerAngles = confirmBlock.localEulerAngles = new Vector3(0, 0, lean);
            confirmFade.alpha = Mathf.MoveTowards(confirmFade.alpha, asking ? 1f : 0f, Time.unscaledDeltaTime / .14f);
            confirmFade.interactable = confirmFade.blocksRaycasts = asking;
            if (!asking && confirmFade.alpha <= 0f) confirmLayer.gameObject.SetActive(false);
        }
        if (closingSheet && sheetProgress == 0f) dimmer.gameObject.SetActive(false);
    }

    private void ChooseProduct(string id)
    {
        if (checkingOut || confirming != null) return;
        if (!Ready) { if (Online) account.RetryWallet(); dirty = true; return; }
        if (account.ShopPendingProduct(id)) { SetNotice(PurchaseState.Pending); return; }
        string owner = account.ShopOwner;
        DummyIAP.Buy(id, outcome => {
            if (this == null || account.ShopOwner != owner) return;
            checkingOut = false;
            CursorDashAnalytics.Purchase(id, outcome.state);
            if (outcome.state == PurchaseState.Pending) { pendingId = outcome.transactionId; pendingProduct = id; }
            if (outcome.state == PurchaseState.Success) { CollectPurchase(id); if (id == DummyIAP.NoAdsId) PlayNoAds(); }
            else if (id == DummyIAP.NoAdsId) ReleaseNoAds();
            SetNotice(outcome.state);
        });
    }
    private void ShowConfirmation(DummyProduct product, Action<PurchaseResult> callback)
    {
        if (!flow.IsMenu || confirming != null)
        { callback?.Invoke(new PurchaseResult { productId = product.id, state = PurchaseState.Failed }); return; }
        if (!ShopOpen) OpenSheet();
        confirming = product.id; modeAtCheckout = account.ShopOwner; purchaseCallback = callback; message = null; dirty = true;
    }
    private void Confirm(bool accepted)
    {
        if (confirming == null) return;
        string id = confirming; confirming = null; dirty = true;
        message = T("처리 중…", "Processing…", "処理中…", "处理中…");
        var callback = purchaseCallback; purchaseCallback = null;
        checkingOut = accepted && modeAtCheckout == account.ShopOwner;
        if (checkingOut && id == DummyIAP.NoAdsId) HoldNoAds();
        DummyIAP.CompletePurchase(id, testMode, checkingOut, callback);
        SuppressTap();
    }
    private void SetNotice(PurchaseState state)
    {
        if (state == PurchaseState.Success) CursorDashAudio.Play(SoundCue.Achieve);
        else if (state == PurchaseState.Failed) CursorDashAudio.Play(SoundCue.Fail);
        switch (state)
        {
            case PurchaseState.Success: message = T("구매 완료", "Purchased", "購入完了", "购买成功"); break;
            case PurchaseState.Cancelled: message = T("결제를 취소했습니다", "Purchase cancelled", "購入をキャンセルしました", "已取消购买"); break;
            case PurchaseState.Failed: message = T("결제 실패 / 다시 시도", "Payment failed / try again", "決済失敗 / 再試行", "支付失败 / 重试"); break;
            case PurchaseState.Pending: message = T("승인 대기 중", "Awaiting approval", "承認待ち", "等待批准"); break;
            case PurchaseState.AlreadyOwned: message = T("이미 구매한 상품", "Already purchased", "購入済み", "已购买"); break;
        }
        dirty = true;
    }

    public void Present(bool main, bool final, StageManager stage)
    {
        if (menu == null) return;
        UpdateLayout();
        AnimateSheet();
        PresentLobby(main);
        PresentLogin();
        PresentUnlock();
        if (ShopOpen && Input.GetKeyDown(KeyCode.Escape)) { if (confirming != null) Confirm(false); else CloseSheet(); }
        if (knownLanguage != CursorDashTuning.MenuLanguage)
        {
            knownLanguage = CursorDashTuning.MenuLanguage;
            ApplyLanguageFonts(knownLanguage); previousResultState = -1; dirty = true;
        }
        if (failedUnlock != null && Time.unscaledTime >= unlockMessageUntil) { failedUnlock = null; dirty = true; }
        if (dirty) Refresh();
        PresentCollect(Time.unscaledDeltaTime);
        PresentNoAds();
        PresentBalance(Time.unscaledDeltaTime);
        PresentTabs();
        PresentAward(final, stage);
    }

    private void PresentLobby(bool main)
    {
        bool blocked = CursorDashSettingsUI.BlocksInput;
        bool leaving = flow.IsStarting && !flow.QuickStart;
        // Ranking and settings rise over the lobby like the shop does: the lobby stays put underneath, only its taps pause.
        var next = main ? LobbyState.Shown : leaving && lobby != LobbyState.Hidden ? LobbyState.Leaving : LobbyState.Hidden;
        if (next != lobby)
        {
            if (next == LobbyState.Shown && lobby == LobbyState.Hidden)
            {
                if (!userBrowsed) SelectInitial();
                // After a settings sheet the lobby simply returns; after a round the cursor grows back in.
                selectorFade.alpha = hiddenForSheet ? .6f : 0f; showcaseAge = hiddenForSheet ? 1f : 0f;
            }
            if (next == LobbyState.Hidden) hiddenForSheet = main && blocked;
            if (!main && ShopOpen) CloseSheet();
            lobby = next; dirty = true;
            selector.gameObject.SetActive(lobby != LobbyState.Hidden);
            selectorFade.interactable = selectorFade.blocksRaycasts = lobby == LobbyState.Shown;
        }
        if (lobby == LobbyState.Hidden) return;
        float dt = Time.unscaledDeltaTime;
        // Taps reach the lobby only once it is the menu (during the glide from the result it is still fading in).
        bool interactive = lobby == LobbyState.Shown && flow.IsMenu && !blocked;
        if (selectorFade.interactable != interactive) selectorFade.interactable = selectorFade.blocksRaycasts = interactive;
        if (lobby == LobbyState.Leaving)
        {
            // The playable cursor has taken the lobby cursor's place; the rest steps back during the launch.
            showcase.enabled = false; showcaseOut.enabled = false; swiping = false;
            selectorFade.alpha = Mathf.MoveTowards(selectorFade.alpha, 0f, dt / .22f);
            return;
        }
        showcase.enabled = true;
        selectorFade.alpha = Mathf.MoveTowards(selectorFade.alpha, 1f, dt / (flow.IsMenu ? .2f : .45f));
        UpdateSwipe(dt);
        AnimateStats(dt, false);
        // Coming back from a round the cursor grows in at the Nexus point.
        // App start: the cursor waits for the backdrop lights, then grows in the same way.
        showcaseAge = CursorDashAppIntro.HoldsCursor ? 0f : Mathf.Min(1f, showcaseAge + dt / .34f);
        float grow = Mathf.Lerp(.45f, 1f, Kit.EaseOut(showcaseAge));
        // A slow float: the cursor rises and sinks a few units and leans a little, never resting still.
        float calm = CursorDashTuning.VfxIntensity;
        float phase = Time.unscaledTime * Mathf.PI * 2f / FloatSeconds;
        showcaseDrift = new Vector2(0, FloatHeight * Mathf.Sin(phase) * calm);
        float lean = ShowcaseTilt + FloatLean * Mathf.Sin(phase - .9f) * calm;

        browseAge = Mathf.Min(1f, browseAge + dt / BrowseSeconds);
        float arrive = Kit.EaseOut(browseAge), leave = Mathf.Clamp01(browseAge / .6f);
        // A dragged cursor follows the finger and fades a little as it goes.
        float follow = 1f - Mathf.Clamp01(Mathf.Abs(dragX) / 320f);
        showcaseOffset = showcaseDrift + new Vector2(dragX + browseDir * BrowseSlide * (1f - arrive), 0);
        showcase.rectTransform.anchoredPosition = showcaseCenter + showcaseOffset;
        showcase.rectTransform.localScale = Vector3.one * grow * Mathf.Lerp(.86f, 1f, arrive) * BreakPop;
        showcase.rectTransform.localEulerAngles = new Vector3(0, 0, lean);
        var tint = PlayerCharacterController.instance != null && PlayerCharacterController.instance.CursorVisual != null ?
            PlayerCharacterController.instance.CursorVisual.color : Color.white;
        showcaseVisibility = Mathf.Clamp01(showcaseAge * 1.6f) * arrive * follow;
        tint.a = OwnedShade(Owned(Current.Id)) * showcaseVisibility;
        showcase.color = tint;

        bool outgoing = leave < 1f;
        if (showcaseOut.enabled != outgoing) showcaseOut.enabled = outgoing;
        if (!outgoing) return;
        float gone = leave * leave;
        showcaseOut.rectTransform.anchoredPosition = showcaseCenter + showcaseDrift + new Vector2(outFrom - browseDir * BrowseSlide * gone, 0);
        showcaseOut.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, .86f, gone);
        showcaseOut.rectTransform.localEulerAngles = new Vector3(0, 0, lean);
        var fading = showcaseOut.color; fading.a = Mathf.Min(fading.a, 1f - leave); showcaseOut.color = fading;
    }

    // ---- Swipe ----

    /// <summary>Everything above the start area (BEST, cursor, stats) only browses: a press there starts a swipe, never a round.</summary>
    public bool ClaimsPress(Vector2 screen)
    {
        if (lobby != LobbyState.Shown || ShopOpen || CursorDashSettingsUI.BlocksInput || gate != Gate.Closed) return false;
        Vector2 local = Kit.Local(design, screen, menu.Canvas) - design.rect.center;
        if (local.y < startTop) return false;
        swiping = true; swipeStart = local.x; swipeVelocity = 0f;
        return true;
    }

    private void UpdateSwipe(float dt)
    {
        if (!swiping)
        {
            dragX = Mathf.Abs(dragX) < .05f ? 0f : Mathf.Lerp(dragX, 0f, 1f - Mathf.Exp(-dt * 16f));
            return;
        }
        bool held = Input.touchCount > 0 || Input.GetMouseButton(0);
        Vector2 screen = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        float x = (Kit.Local(design, screen, menu.Canvas) - design.rect.center).x - swipeStart;
        if (held && !ShopOpen)
        {
            // Past either end the cursor resists instead of following.
            bool end = x > 0f && selected == 0 || x < 0f && selected == DashCursor.All.Length - 1;
            float shown = end ? x * .25f : x;
            if (dt > 0f) swipeVelocity = Mathf.Lerp(swipeVelocity, (shown - dragX) / dt, .5f);
            dragX = shown;
            return;
        }
        swiping = false;
        int step = x < -SwipeDistance || swipeVelocity < -SwipeSpeed && x < -12f ? 1 :
            x > SwipeDistance || swipeVelocity > SwipeSpeed && x > 12f ? -1 : 0;
        if (step != 0) Browse(step);
    }

    // ---- Round award ----

    public void PlaceAward(Vector2 scoreBottom, Vector2 scoreMiddle)
    {
        if (!result.gameObject.activeInHierarchy) return;
        var bounds = design.rect;
        Vector2 bottom = Kit.Local(design, scoreBottom, menu.Canvas);
        awardRow = new Vector2(Mathf.Clamp(bottom.x, bounds.xMin + 120f, bounds.xMax - 120f),
            Mathf.Clamp(bottom.y - 40f, bounds.yMin + 80f, bounds.yMax - 24f));
        LayoutAward();
    }

    private void LayoutAward()
    {
        float amountWidth = Mathf.Ceil(resultAmount.GetPreferredValues(resultAmount.text).x) + 2f;
        resultAmount.rectTransform.sizeDelta = new Vector2(amountWidth, 30);
        resultAmount.rectTransform.anchoredPosition = new Vector2(32f + amountWidth * .5f, 0);
        float awardWidth = 32f + amountWidth;
        awardGroup.sizeDelta = new Vector2(awardWidth, 32);
        float labelWidth = Mathf.Ceil(rewardLabel.GetPreferredValues(rewardLabel.text).x) + 2f;
        rewardLabel.rectTransform.sizeDelta = new Vector2(labelWidth, 30);
        rewardLabel.rectTransform.anchoredPosition = new Vector2(4f + labelWidth * .5f, 0);
        float offerWidth = labelWidth + 6f + 24f + 8f;
        rewardRect.sizeDelta = new Vector2(offerWidth, 44);
        float total = awardWidth + 20f + offerWidth;
        float alone = awardRow.x, paired = awardRow.x - total * .5f + awardWidth * .5f;
        awardGroup.anchoredPosition = new Vector2(Mathf.Lerp(alone, paired, rewardBlend), awardRow.y);
        Vector2 slot = new Vector2(awardRow.x - total * .5f + awardWidth + 20f + offerWidth * .5f, awardRow.y);
        if (rewardAge < 0f) return;
        // Slides out from behind the award to its side (and back in when it goes away).
        rewardRect.anchoredPosition = Vector2.Lerp(awardRow, slot, rewardBlend);
        rewardRect.localScale = Vector3.one * Mathf.Lerp(.9f, 1f, rewardBlend);
    }

    private void PresentAward(bool final, StageManager stage)
    {
        bool visible = final && stage.HasRoundCurrency;
        if (result.gameObject.activeSelf != visible) result.gameObject.SetActive(visible);
        if (final != lastResult) { lastResult = final; if (!final) { rewardAge = -1; rewardBlend = rewardAlpha = 0; rewardButton.gameObject.SetActive(false); } }
        if (!final) { previousResultAmount = displayedCurrency = -1; awardValue = 0; awardPulse = 1f; return; }
        if (!visible) return;
        float dt = Time.unscaledDeltaTime;

        int state = stage.CurrencySaveFailed ? 2 : stage.CurrencySettling ? 1 : 0;
        long earned = stage.EarnedCurrency;
        if (previousResultAmount != earned)
        {
            bool first = previousResultAmount < 0;
            awardFrom = first ? 0 : Math.Min(awardValue, earned); awardTo = earned;
            awardRollAge = first ? -AwardDelay : 0f;
            awardRollSeconds = Mathf.Clamp(.55f + .12f * Mathf.Log10(Mathf.Max(1f, awardTo - awardFrom)), .55f, 1f);
            if (first) awardValue = 0;
            previousResultAmount = earned;
        }
        if (awardRollAge < awardRollSeconds)
        {
            awardRollAge += dt;
            float t = Mathf.Clamp01(awardRollAge / awardRollSeconds);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            awardValue = awardFrom + (long)Math.Round((awardTo - awardFrom) * (double)eased);
            if (awardRollAge >= awardRollSeconds) { awardValue = awardTo; if (awardTo > awardFrom) awardPulse = 0f; }
        }
        // A small bump when the count lands.
        awardPulse = Mathf.Min(1f, awardPulse + dt / .28f);
        awardGroup.localScale = Vector3.one * (1f + .14f * Mathf.Sin(awardPulse * Mathf.PI));
        long shown = awardValue;
        if (displayedCurrency != shown || previousResultState != state)
        {
            displayedCurrency = shown; previousResultState = state;
            string status = state == 2 ? T(" / 저장 실패", " / save failed", " / 保存失敗", " / 保存失败") :
                state == 1 ? T(" / 정산 중", " / syncing", " / 同期中", " / 同步中") : "";
            resultAmount.text = "+" + N(shown) + status;
        }

        // The offer waits for the award to finish counting.
        bool offer = stage.CanWatchResultAd && awardRollAge >= awardRollSeconds;
        if (offer && rewardAge < 0f)
        {
            rewardAge = 0f; rewardAlpha = 0f;
            rewardLabel.text = "×" + Mathf.Max(2, stage.Ads?.RewardMultiplier ?? 2);
            rewardButton.gameObject.SetActive(true);
        }
        if (rewardAge >= 0f)
        {
            if (offer)
            {
                rewardAge += dt;
                rewardBlend = Kit.EaseOut(rewardAge / RewardSlideSeconds);
                // Faint while it is still behind the award, full once it is out beside it.
                float appear = Mathf.Clamp01((rewardBlend - .2f) / .5f);
                // A gentle blink once settled: full → about half → full, about once a second.
                float blink = rewardAge < RewardBlinkAt ? 0f : .5f - .5f * Mathf.Cos((rewardAge - RewardBlinkAt) * Mathf.PI * 2f / 1.1f);
                float depth = .5f * CursorDashTuning.VfxIntensity;
                rewardAlpha = appear * (1f - depth * blink);
            }
            else
            {
                // Watched or no longer offered: fade out and let the award recenter.
                rewardAlpha = Mathf.MoveTowards(rewardAlpha, 0f, dt / .18f);
                rewardBlend = Mathf.MoveTowards(rewardBlend, 0f, dt / .25f);
                if (rewardAlpha <= 0f && rewardBlend <= 0f) { rewardAge = -1f; rewardButton.gameObject.SetActive(false); }
            }
            rewardFade.alpha = rewardAlpha;
            rewardButton.interactable = offer;
        }
        LayoutAward();
    }

    public bool HitsReward(Vector2 screen) =>
        rewardButton != null && rewardButton.isActiveAndEnabled && rewardButton.IsInteractable() && Kit.Contains(rewardRect, screen, menu.Canvas);

    // ---- Text ----

    private void Refresh()
    {
        dirty = false;
        // A ready balance rolls in PresentBalance; otherwise show why it is missing.
        if (!Ready) { balanceShown = -1; balanceText = -2; DisplayBalance(Online ? "…" : "—"); }
        bool owned = Owned(Current.Id);
        bool unlocking = Ready && account.ShopPendingUnlock(Current.Id);
        bool affordable = Ready && account.ShopCoins >= Current.Price;
        priceButton.gameObject.SetActive(!owned);
        priceButton.interactable = !unlocking;
        priceFill.enabled = priceLine.enabled = false;
        Color ink = affordable ? Kit.Ink : Kit.Dim;
        priceLabel.color = ink; priceIcon.color = ink;
        priceLabel.text = unlocking ? "…" : N(Current.Price);
        float priceWidth = Mathf.Ceil(priceLabel.GetPreferredValues(priceLabel.text).x) + 2f;
        priceLabel.rectTransform.sizeDelta = new Vector2(priceWidth, 30);
        priceLabel.rectTransform.anchoredPosition = new Vector2(32f + priceWidth * .5f, 0);
        priceGroup.sizeDelta = new Vector2(32f + priceWidth, 32);
        unlockNote.text = failedUnlock == Current.Id ? T("해금 실패 / 다시 시도", "Unlock failed / retry", "解放失敗 / 再試行", "解锁失败 / 重试") : "";
        menu.Prompt.text = T("탭하여 시작", "Tap to start", "タップしてスタート", "点击开始");
        SetTabText();
        if (!ShopOpen) return;

        foreach (var row in bundleRows)
        {
            bool pending = account?.ShopPendingProduct(row.product.id) == true;
            row.amount.text = N(row.product.coins);
            float width = Mathf.Ceil(row.amount.GetPreferredValues(row.amount.text).x) + 2f;
            row.amountRect.sizeDelta = new Vector2(width, 34);
            row.amountRect.anchoredPosition = new Vector2(32f + width * .5f, 0);
            int bonus = DummyIAP.BonusPercent(row.product);
            row.bonus.text = bonus > 0 ? "+" + bonus + "%" : "";
            row.bonus.rectTransform.anchoredPosition = new Vector2(32f + width + 8f + 30f, -2);
            row.price.text = pending ? T("대기 중", "Pending", "保留中", "待处理") : Price(row.product);
            row.button.interactable = Ready && !checkingOut && !pending;
            float alpha = row.button.interactable ? 1f : Kit.ReadableAlpha;
            // The amount sits inside the button's group when it is a child; dimming both would square the alpha.
            row.amount.alpha = row.amount.transform.IsChildOf(row.button.transform) ? 1f : alpha;
            row.button.GetComponent<CanvasGroup>().alpha = alpha;
        }
        var ads = DummyIAP.GetProduct(DummyIAP.NoAdsId);
        bool adsOwned = DummyIAP.IsOwned(ads.id), adsPending = account?.ShopPendingProduct(ads.id) == true;
        bool restoringAds = !account.DeviceTesting && account.CheckingLegacyNoAds && !adsOwned;
        adsLabel.text = T("광고 제거", "Remove ads", "広告を削除", "移除广告");
        adsPriceLabel.text = adsOwned ? T("보유", "Owned", "購入済", "已购") : adsPending ? T("대기 중", "Pending", "保留中", "待处理") :
            restoringAds ? T("확인 중", "Checking", "確認中", "查询中") : Price(ads);
        removeButton.interactable = Ready && !checkingOut && !restoringAds && !adsOwned && !adsPending;
        removeButton.GetComponent<CanvasGroup>().alpha = removeButton.interactable ? 1f : Kit.ReadableAlpha;

        if (confirming != null)
        {
            var product = DummyIAP.GetProduct(confirming);
            bool bundle = product != null && product.coins > 0;
            confirmCurrency.enabled = bundle; confirmBlock.gameObject.SetActive(!bundle);
            confirmAmount.text = bundle ? "+" + N(product.coins) : T("광고 제거", "Remove ads", "広告を削除", "移除广告");
            string price = Price(product);
            yesText.text = CursorDashTuning.MenuLanguage == "en" ? "Pay " + price : price + T(" 결제", "", " で購入", " 支付");
            cancelText.text = T("취소", "Cancel", "キャンセル", "取消");
            // The mock-payment note is for the editor and development builds only.
            confirmNotice.text = CanTestHere ? T("테스트 결제 / 실제 청구 없음", "Test purchase / no charge", "テスト決済 / 請求なし", "模拟支付 / 不会扣款") : "";
        }

        bool showMode = CanTestHere && (!checkingOut || account.WalletRetrying);
        bool showReset = showMode && account.DeviceTesting;
        modeButton.gameObject.SetActive(showMode);
        resetTestButton.gameObject.SetActive(showReset);
        // Side by side about the middle when both are shown.
        var modeRect = (RectTransform)modeButton.transform;
        modeRect.anchoredPosition = new Vector2(showReset ? -80 : 0, -470);
        modeRect.sizeDelta = new Vector2(showReset ? 150 : 240, 28);
        resetTestLabel.text = T("테스트 지갑 초기화", "Reset test wallet", "テストをリセット", "重置测试钱包");
        modeLabel.text = account.DeviceTesting ? T("기기 테스트 종료", "Exit device test", "端末テストを終了", "退出设备测试") :
            T("이 기기에서 테스트", "Test on this device", "この端末でテスト", "在此设备测试");
        if (account.DeviceTesting) notice.text = message ?? T("테스트 잔액은 이 기기에 저장됩니다", "Test balance is saved on this device", "テスト残高はこの端末に保存", "测试余额保存在本机");
        else if (!Online) notice.text = T("계정 구매에는 로그인이 필요합니다", "Sign in for account purchases", "アカウント購入にはログインが必要です", "请登录以购买到账号");
        else if (account.WalletAccessDenied) notice.text = T("계정 지갑 접근이 거부됐습니다", "Account wallet access denied", "ウォレットへのアクセスが拒否されました", "账号钱包访问被拒绝");
        else if (account.WalletRetrying) notice.text = T("지갑 연결 재시도 중…", "Reconnecting to wallet…", "ウォレットに再接続中…", "钱包正在重新连接…");
        else if (!Ready) notice.text = T("잔액을 불러오는 중…", "Loading balance…", "残高を読み込み中…", "正在读取余额…");
        else notice.text = message ?? (pendingProduct != null ? T("승인 대기 중", "Awaiting approval", "承認待ち", "等待批准") :
            CanTestHere ? T("테스트 결제 / 실제 청구 없음", "Test purchase / no charge", "テスト決済 / 請求なし", "模拟支付 / 不会扣款") : "");
    }

    private void OnDestroy()
    {
        if (DummyIAP.ShowConfirmation == ShowConfirmation) DummyIAP.ShowConfirmation = null;
        if (confirming != null) purchaseCallback?.Invoke(new PurchaseResult { productId = confirming, state = PurchaseState.Cancelled });
        if (account != null) account.WalletChanged -= OnWalletChange;
        DisposeLogin();
        fonts.Dispose();
    }
}
