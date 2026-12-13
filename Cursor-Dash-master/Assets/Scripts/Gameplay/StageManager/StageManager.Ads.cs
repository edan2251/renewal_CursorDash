using System;
using System.Globalization;
using System.Numerics;
using UnityEngine;
using UnityEngine.EventSystems;

public partial class StageManager
{
    [Header("Round ads")]
    [SerializeField] private CursorDashAdSettings adSettings = new CursorDashAdSettings();
    [SerializeField] private CursorDashAdProvider adProvider;
    private const string AdFrequencyKey = "CursorDash.Ads.v1.frequency";
    private string roundAdOwner;
    private bool previousAudioPause, waitForAdRelease;
    private int adCloseFrame;
    private Action pendingAdStart;
    private EventSystem pausedEventSystem;
    private string walletRound;
    private long roundCurrency;
    private bool baseSaved, bonusQueued, bonusSaved, rewardSaveFailed;
    public long EarnedCurrency => rewardSaveFailed && !baseSaved ? 0 : roundCurrency + (bonusQueued ? roundCurrency : 0);
    public bool HasRoundCurrency => walletRound != null && SameRoundPlayer && RecordEligible;
    public bool CurrencySettling => roundCurrency > 0 && (!baseSaved || (bonusQueued && !bonusSaved));
    public bool CurrencySaveFailed => rewardSaveFailed;

    public CursorDashRoundAds Ads { get; private set; }
    public bool AdInputBlocked => Ads?.IsShowing == true || waitForAdRelease;
    public bool CanWatchResultAd => Ads?.CanReward == true && HasRoundCurrency && roundCurrency > 0 &&
        baseSaved && !bonusQueued && DummyIAP.IsReady;
    private bool SameRoundPlayer => CursorDashGuestSession.Instance?.AdOwner == roundAdOwner;

    private void InitializeAds()
    {
        if (adProvider == null) adProvider = GetComponent<CursorDashAdProvider>();
        if (adProvider == null) adProvider = gameObject.AddComponent<DummyAds>();
        CursorDashAdFrequency frequency = null;
        string saved = PlayerPrefs.GetString(AdFrequencyKey, "");
        if (!string.IsNullOrEmpty(saved))
        {
            try { frequency = JsonUtility.FromJson<CursorDashAdFrequency>(saved); }
            catch (ArgumentException) { Debug.LogWarning("CursorDash 광고 빈도 기록을 새로 시작합니다."); }
        }
        if (frequency == null) frequency = new CursorDashAdFrequency();
        Ads = new CursorDashRoundAds(adSettings, frequency, adProvider,
            () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            () => {
                try { PlayerPrefs.SetString(AdFrequencyKey, JsonUtility.ToJson(frequency)); PlayerPrefs.Save(); }
                catch (PlayerPrefsException) { Debug.LogWarning("CursorDash 광고 빈도를 이번 실행에서만 유지합니다."); }
            },
            BlockForAd, kind => {
                if (SameRoundPlayer) CursorDashGuestSession.Instance?.RecordAd(kind);
            });
        Ads.Shown += CursorDashAnalytics.AdShown;
        Ads.Closed += CursorDashAnalytics.AdClosed;
        Ads.Rewarded += CursorDashAnalytics.AdRewarded;
    }

    public void StartAfterInterstitial(Action start)
    {
        var account = CursorDashGuestSession.Instance;
        Ads.InterstitialsRemoved = account != null && (account.DeviceTesting ? account.ShopNoAds : account.SignedIn && (!account.WalletReady || account.CheckingLegacyNoAds || account.OwnsNoAds));
        Ads.BeforeReplay(() =>
        {
            if (waitForAdRelease) pendingAdStart = start;
            else start();
        });
    }

    private void RestoreAdInput()
    {
        if (pausedEventSystem != null) pausedEventSystem.enabled = true;
        pausedEventSystem = null;
        waitForAdRelease = false;
    }

    private void OnDisable()
    {
        Ads?.Dispose();
        pendingAdStart = null;
        RestoreAdInput();
    }

    private void BlockForAd(bool visible)
    {
        if (visible)
        {
            previousAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            pausedEventSystem = EventSystem.current;
            if (pausedEventSystem != null) pausedEventSystem.enabled = false;
            ResetPresentationInput();
        }
        else
        {
            AudioListener.pause = previousAudioPause;
            waitForAdRelease = true;
            adCloseFrame = Time.frameCount;
        }
        ApplyTimeScale();
    }

    private bool WaitingForAdInput()
    {
        if (Ads?.IsShowing == true) return true;
        if (!waitForAdRelease) return false;
        if (Time.frameCount == adCloseFrame || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0) || Input.touchCount > 0 || Input.GetKey(KeyCode.Escape))
            return true;
        RestoreAdInput();
        var start = pendingAdStart;
        pendingAdStart = null;
        start?.Invoke();
        return start != null;
    }

    private bool SettleFinalPoints(string map, BigInteger points, bool eligible)
    {
        var previousBest = CursorDashPointsRecord.ReadForPlayer(map);
        CursorDashPointsRecord.Save(map, points, eligible);
        var account = CursorDashGuestSession.Instance;
        if (eligible) account?.Settle(map, points);
        lastRoundPoints = points.ToString(CultureInfo.InvariantCulture);
        bool stored = account?.UsesGoogleBest(map) == true || string.IsNullOrEmpty(CursorDashPointsRecord.LastError);
        return eligible && stored && previousBest.HasValue && points > previousBest.Value &&
            CursorDashPointsRecord.ReadForPlayer(map) == points;
    }

    private void BeginCurrencyRound()
    {
        var account = CursorDashGuestSession.Instance;
        roundAdOwner = account?.AdOwner;
        walletRound = account?.SignedIn == true && !account.DeviceTesting && RecordEligible ? Guid.NewGuid().ToString("N") : null;
        roundCurrency = 0;
        baseSaved = bonusQueued = bonusSaved = rewardSaveFailed = false;
    }

    private void AwardRoundCurrency(BigInteger score)
    {
        if (!HasRoundCurrency || roundCurrency > 0 || !WalletEntry.TryPoints(score, out roundCurrency)) return;
        var id = walletRound;
        CursorDashGuestSession.Instance.EnqueueWallet(WalletEntry.Round(id, roundCurrency, false), ok => {
            if (walletRound != id || !SameRoundPlayer) return;
            baseSaved = ok; rewardSaveFailed = !ok;
        });
    }

    public void WatchResultAd()
    {
        if (AdInputBlocked || !CanWatchResultAd || Space?.AwaitingReturnClick != true) return;
        var id = walletRound;
        Ads.WatchReward(totalCurrency =>
        {
            if (walletRound != id || !HasRoundCurrency || Space?.AwaitingReturnClick != true || bonusQueued) return false;
            bonusQueued = CursorDashGuestSession.Instance.EnqueueWallet(WalletEntry.Round(id, roundCurrency, true), ok => {
                if (walletRound != id || !SameRoundPlayer) return;
                bonusSaved = ok; if (!ok) bonusQueued = false; rewardSaveFailed = !ok;
            });
            return bonusQueued;
        });
    }
}
