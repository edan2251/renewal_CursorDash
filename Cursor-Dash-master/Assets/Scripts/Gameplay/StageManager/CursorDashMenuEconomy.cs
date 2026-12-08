using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class CursorDashMenuEconomy : MonoBehaviour
{
    private CursorDashSpaceFlow flow;
    private CursorDashMainMenuView menu;
    private CursorDashGuestSession account;
    private RectTransform safeArea, design, selector, sheet, dimmer, result;
    private Button unlockButton, walletButton, packButton, removeButton, yesButton, cancelButton;
    private TMP_Text balance, statValue, notice, sheetTitle, sheetBalance, packTitle, packPrice, adsTitle, adsPrice, yesText, cancelText, resultAmount, modeLabel, closeLabel, detailLabel;
    private RectTransform statRow;
    private Image trailIcon, turnIcon;
    private Button modeButton;
    private bool checkingOut, changingTestWallet;
    private string modeAtCheckout;
    private CursorPathPreview preview;
    private CanvasGroup selectorFade, sheetFade;
    private float sheetProgress;
    private bool closingSheet;
    private readonly CursorDashViewFonts fonts = new CursorDashViewFonts();
    private int selected;
    private bool dirty = true, lastMenu, lastResult, userBrowsed;
    private string confirming, message, pendingId, pendingProduct, knownLanguage;
    private Action<PurchaseResult> purchaseCallback;
    private float suppressThrough;
    private TestMode testMode;
    private Rect previousSafe;
    private Vector2 previousCanvas;
    private long previousResultAmount = -1, displayedCurrency = -1;
    private readonly CursorDashResultScore currencyRoll = new CursorDashResultScore();
    private string failedUnlock, viewedAccount;
    private float unlockMessageUntil;
    private int previousResultState = -1;

    public bool ShopOpen => dimmer != null && dimmer.gameObject.activeSelf;
    public bool AllowsStart => !ShopOpen && Time.unscaledTime >= suppressThrough && Owned(Current.Id);
    private DashCursor Current => DashCursor.All[selected];
    private bool Online => account != null && account.SignedIn;
    private bool Ready => account != null && account.ShopReady;
    private bool CanTestHere => Application.isEditor || Debug.isDebugBuild;
    private bool Owned(string id) => id == "classic" || Ready && account.ShopHasCursor(id);
    private static string N(long n) => n.ToString("N0", CultureInfo.InvariantCulture);
    private static string T(string ko, string en, string ja, string zh)
    {
        switch (CursorDashTuning.MenuLanguage)
        {
            case "en": return en;
            case "ja": return ja;
            case "zh-Hans": return zh;
            default: return ko;
        }
    }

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
    }
    private void ApplyPreview()
    {
        var player = PlayerCharacterController.instance;
        var original = player == null ? null : player.BaseArtwork;
        preview.Select(Current, CursorArtwork.For(Current, original));
        bool trail = Current.Tail > 100;
        int gain = Mathf.Max(Current.Tail, Current.Turn) - 100;
        statRow.gameObject.SetActive(gain > 0);
        trailIcon.gameObject.SetActive(trail);
        turnIcon.gameObject.SetActive(!trail && gain > 0);
        statValue.text = "+" + Mathf.RoundToInt(gain / 10f);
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
            if (account.LastWalletEvent == "ok:" + pendingId) { SetNotice(PurchaseState.Success); pendingId = pendingProduct = null; }
            else if (account.LastWalletEvent == "failed:" + pendingId) { SetNotice(PurchaseState.Failed); pendingId = pendingProduct = null; }
        }
    }

    private void Browse(int step)
    {
        if (!flow.IsMenu || ShopOpen) return;
        selected = (selected + step + DashCursor.All.Length) % DashCursor.All.Length;
        userBrowsed = true; failedUnlock = null; SuppressTap();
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
            if (ok && Current == cursor) account.EquipShopCursor(cursor.Id);
            if (!ok && Current == cursor) { failedUnlock = cursor.Id; unlockMessageUntil = Time.unscaledTime + 2.5f; }
            SuppressTap(); dirty = true;
        });
    }

    private void SuppressTap() { suppressThrough = Time.unscaledTime + .12f; flow.RequireFreshTap(); }
    private void OpenSheet()
    {
        if (!flow.IsMenu) return;
        confirming = null; message = null;
        closingSheet = false;
        sheetProgress = 0; sheetFade.alpha = 0; sheetFade.interactable = true;
        sheet.anchoredPosition = Vector2.down * sheet.rect.height;
        dimmer.gameObject.SetActive(true); SuppressTap(); dirty = true;
        if (Online && !Ready) account.RetryWallet();
    }
    private void CloseSheet()
    {
        if (confirming != null) Confirm(false);
        confirming = message = null;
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

    private void AnimateSheet()
    {
        if (!ShopOpen) return;
        sheetProgress = Mathf.MoveTowards(sheetProgress, closingSheet ? 0f : 1f, Time.unscaledDeltaTime / (closingSheet ? .10f : .15f));
        float eased = 1f - Mathf.Pow(1f - sheetProgress, 3f);
        sheetFade.alpha = eased;
        sheet.anchoredPosition = Vector2.down * ((1f - eased) * sheet.rect.height);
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
            if (outcome.state == PurchaseState.Pending) { pendingId = outcome.transactionId; pendingProduct = id; }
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
        DummyIAP.CompletePurchase(id, testMode, checkingOut, callback);
        SuppressTap();
    }
    private void SetNotice(PurchaseState state)
    {
        switch (state)
        {
            case PurchaseState.Success: message = T("구매 완료 · 잔액 ", "Purchased · balance ", "購入完了 · 残高 ", "购买成功 · 余额 ") + N(account.ShopCoins); break;
            case PurchaseState.Cancelled: message = T("결제를 취소했습니다", "Purchase cancelled", "購入をキャンセルしました", "已取消购买"); break;
            case PurchaseState.Failed: message = T("결제 실패 · 다시 시도", "Payment failed · try again", "決済失敗 · 再試行", "支付失败 · 重试"); break;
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
        bool showSelector = main && !CursorDashSettingsUI.BlocksInput;
        if (lastMenu != showSelector || lastResult != final)
        {
            if (!main && ShopOpen) CloseSheet();
            if (main && !lastMenu && !userBrowsed) SelectInitial();
            selector.gameObject.SetActive(showSelector);
            result.gameObject.SetActive(final && stage.HasRoundCurrency);
            lastMenu = showSelector; lastResult = final; dirty = true;
        }
        if (showSelector) selectorFade.alpha = Mathf.MoveTowards(selectorFade.alpha, 1f, Time.unscaledDeltaTime * 6f);
        else selectorFade.alpha = 0;
        if (ShopOpen && Input.GetKeyDown(KeyCode.Escape)) { if (confirming != null) Confirm(false); else CloseSheet(); }
        if (knownLanguage != CursorDashTuning.MenuLanguage)
        {
            knownLanguage = CursorDashTuning.MenuLanguage;
            ApplyLanguageFonts(knownLanguage); previousResultState = -1; dirty = true;
        }
        if (failedUnlock != null && Time.unscaledTime >= unlockMessageUntil) { failedUnlock = null; dirty = true; }
        if (dirty) Refresh();
        if (!final) { previousResultAmount = displayedCurrency = -1; return; }
        bool visible = stage.HasRoundCurrency;
        if (result.gameObject.activeSelf != visible) result.gameObject.SetActive(visible);
        int state = stage.CurrencySaveFailed ? 2 : stage.CurrencySettling ? 1 : 0;
        long earned = stage.EarnedCurrency;
        if (!visible) return;
        if (previousResultAmount != earned)
        {
            long from = previousResultAmount >= 0 && earned > previousResultAmount ? previousResultAmount : earned;
            currencyRoll.Begin(from, earned, .23, .26);
            previousResultAmount = earned;
        }
        currencyRoll.Advance(Time.unscaledDeltaTime);
        long shown = (long)currencyRoll.Value;
        if (displayedCurrency != shown || previousResultState != state)
        {
            displayedCurrency = shown; previousResultState = state;
            string status = state == 2 ? T(" · 저장 실패", " · save failed", " · 保存失敗", " · 保存失败") :
                state == 1 ? T(" · 정산 중", " · syncing", " · 同期中", " · 同步中") : "";
            resultAmount.text = "+" + N(shown) + T(" 커서", " cursors", " カーソル", " 光标") + status;
        }
    }

    public Vector2 PlaceAward(Vector2 scoreBottom)
    {
        if (!result.gameObject.activeInHierarchy) return scoreBottom;
        var camera = menu.Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : menu.Canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(design, scoreBottom, camera, out var point);
        var bounds = design.rect;
        float y = Mathf.Clamp(point.y - 34f, bounds.yMin + 100f, bounds.yMax - 21f);
        result.anchorMin = result.anchorMax = Vector2.one * .5f;
        result.anchoredPosition = new Vector2(Mathf.Clamp(point.x, bounds.xMin + result.rect.width * .5f, bounds.xMax - result.rect.width * .5f), y);
        return RectTransformUtility.WorldToScreenPoint(camera, design.TransformPoint(result.anchoredPosition - Vector2.up * (result.rect.height * .5f)));
    }

    private void Refresh()
    {
        dirty = false;
        DisplayBalance(Ready ? N(DummyIAP.Coins) : Online ? "…" : "—");
        bool owned = Owned(Current.Id);
        unlockButton.gameObject.SetActive(!owned);
        bool unlocking = Ready && account.ShopPendingUnlock(Current.Id);
        unlockButton.interactable = !unlocking;
        if (owned) menu.Prompt.text = T("여기를 클릭하여 시작", "Tap to start", "タップしてスタート", "点击开始");
        else if (unlocking) menu.Prompt.text = T("해금 중…", "Unlocking…", "解放中…", "解锁中…");
        else if (failedUnlock == Current.Id) menu.Prompt.text = T("해금 실패 · 다시 시도", "Unlock failed · retry", "解放失敗 · 再試行", "解锁失败 · 重试");
        else if (!Ready) menu.Prompt.text = N(Current.Price) + T(" 커서 · 지갑 열기", " cursors · open wallet", " カーソル · ウォレット", " 光标 · 打开钱包");
        else if (account.ShopCoins < Current.Price) menu.Prompt.text = N(Current.Price) + T(" 커서", " cursors", " カーソル", " 光标") + " · " +
            N(Current.Price - account.ShopCoins) + T(" 부족 · 충전", " short · top up", " 不足 · チャージ", " 不足 · 充值");
        else menu.Prompt.text = N(Current.Price) + T(" 커서로 해금", " cursors to unlock", " カーソルで解放", " 光标解锁");
        if (!ShopOpen) return;
        bool choosing = confirming == null;
        packButton.gameObject.SetActive(choosing); removeButton.gameObject.SetActive(choosing);
        yesButton.gameObject.SetActive(!choosing); cancelButton.gameObject.SetActive(!choosing);
        var pack = DummyIAP.GetProduct(DummyIAP.PackId); var ads = DummyIAP.GetProduct(DummyIAP.NoAdsId);
        string packName = T(pack.title, "1,200 cursors", "カーソル 1,200", "1,200 光标");
        string adsName = T(ads.title, "Remove interstitial ads", "全画面広告を削除", "移除插屏广告");
        packTitle.text = packName; adsTitle.text = adsName;
        packPrice.text = account?.ShopPendingProduct(pack.id) == true ? T("대기 중", "Pending", "保留中", "待处理") : pack.price;
        adsPrice.text = DummyIAP.IsOwned(ads.id) ? T("보유", "Owned", "購入済", "已购") :
            account?.ShopPendingProduct(ads.id) == true ? T("대기 중", "Pending", "保留中", "待处理") : ads.price;
        bool restoringAds = !account.DeviceTesting && account.CheckingLegacyNoAds && !DummyIAP.IsOwned(ads.id);
        packButton.interactable = Ready && !checkingOut && !account.ShopPendingProduct(pack.id);
        removeButton.interactable = Ready && !checkingOut && !restoringAds && !DummyIAP.IsOwned(ads.id) && !account.ShopPendingProduct(ads.id);
        if (restoringAds) adsPrice.text = T("구매 확인 중", "Checking", "確認中", "查询中");
        sheetTitle.text = choosing ? T("지갑", "Wallet", "ウォレット", "钱包") : T("구매 확인", "Confirm purchase", "購入の確認", "确认购买");
        closeLabel.text = T("닫기", "Close", "閉じる", "关闭");
        detailLabel.text = choosing ? T("보유 커서", "Balance", "所持カーソル", "持有光标") : T("구매 상품", "Item", "購入商品", "购买商品");
        sheetBalance.text = choosing ? (Ready ? N(account.ShopCoins) : "—") : confirming == pack.id ? packName : adsName;
        packTitle.color = packButton.interactable ? CursorDashOptionStyle.Ink : CursorDashOptionStyle.Quiet;
        adsTitle.color = removeButton.interactable ? CursorDashOptionStyle.Ink : CursorDashOptionStyle.Quiet;
        bool showMode = choosing && CanTestHere && (!checkingOut || account.WalletRetrying);
        float height = choosing ? (showMode ? 378f : 326f) : 286f;
        sheet.sizeDelta = new Vector2(0,height);
        notice.rectTransform.anchoredPosition = new Vector2(0,choosing ? -287f : -246f);
        yesText.text = (confirming == ads.id ? ads.price : pack.price) + T(" 결제", " · pay", " で購入", " 支付");
        cancelText.text = T("취소", "Cancel", "取消", "取消");
        modeButton.gameObject.SetActive(showMode);
        modeLabel.text = account.DeviceTesting ? T("기기 테스트 종료", "Exit device test", "端末テストを終了", "退出设备测试") :
            T("이 기기에서 테스트", "Test on this device", "この端末でテスト", "在此设备测试");
        if (!choosing) notice.text = T("테스트 결제 · 실제 청구 없음", "Test purchase · no charge", "テスト決済 · 請求なし", "模拟支付 · 不会扣款");
        else if (account.DeviceTesting) notice.text = message ?? T("테스트 잔액은 이 기기에 저장됩니다", "Test balance is saved on this device", "テスト残高はこの端末に保存", "测试余额保存在本机");
        else if (!Online) notice.text = T("계정 구매에는 로그인이 필요합니다", "Sign in for account purchases", "アカウント購入にはログインが必要です", "请登录以购买到账号");
        else if (account.WalletAccessDenied) notice.text = T("계정 지갑 접근이 거부됐습니다", "Account wallet access denied", "ウォレットへのアクセスが拒否されました", "账号钱包访问被拒绝");
        else if (account.WalletRetrying) notice.text = T("지갑 연결 재시도 중…", "Reconnecting to wallet…", "ウォレットに再接続中…", "钱包正在重新连接…");
        else if (!Ready) notice.text = T("잔액을 불러오는 중…", "Loading balance…", "残高を読み込み中…", "正在读取余额…");
        else notice.text = message ?? (pendingProduct != null ? T("승인 대기 중", "Awaiting approval", "承認待ち", "等待批准") :
            T("테스트 결제 · 실제 청구 없음", "Test purchase · no charge", "テスト決済 · 請求なし", "模拟支付 · 不会扣款"));
    }

    private void OnDestroy()
    {
        if (DummyIAP.ShowConfirmation == ShowConfirmation) DummyIAP.ShowConfirmation = null;
        if (confirming != null) purchaseCallback?.Invoke(new PurchaseResult { productId = confirming, state = PurchaseState.Cancelled });
        if (account != null) account.WalletChanged -= OnWalletChange;
        fonts.Dispose();
    }
}
