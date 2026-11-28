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

    public CursorDashRoundAds Ads { get; private set; }
    public bool AdInputBlocked => Ads?.IsShowing == true || waitForAdRelease;
    public bool CanWatchResultAd => Ads?.CanReward == true && SameRoundPlayer && RecordEligible;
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
    }

    public void StartAfterInterstitial(Action start)
    {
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

    public void WatchResultAd()
    {
        if (AdInputBlocked || !CanWatchResultAd || Space?.AwaitingReturnClick != true) return;
        Ads.WatchReward(points =>
        {
            if (!SameRoundPlayer || Space?.AwaitingReturnClick != true || !RecordEligible) return false;
            Fever.Model.ApplyResultReward(points);
            lastRoundRecord = SettleFinalPoints(GameManager.instance.MapInformation.mapName, points, true) || lastRoundRecord;
            Space.PresentReward(points, lastRoundRecord);
            return true;
        });
    }
}
