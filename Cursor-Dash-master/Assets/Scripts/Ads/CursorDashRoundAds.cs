using System;
using System.Numerics;
using UnityEngine;

public enum CursorDashAdKind { Interstitial, Rewarded }

public interface ICursorDashAdProvider
{
    bool IsReady(CursorDashAdKind kind);
    // A rejected request returns false. An accepted request reports display, then close
    // (or just close on display failure). earned is meaningful only for rewarded ads.
    bool TryShow(CursorDashAdKind kind, Action displayed, Action<bool> closed);
}

[Serializable]
public sealed class CursorDashAdSettings
{
    [Min(1)] public int roundsPerInterstitial = 3;
    [Min(0)] public int minimumIntervalSeconds = 120;
    [Min(1)] public int rewardMultiplier = 2;
}

[Serializable]
public sealed class CursorDashAdFrequency
{
    public int completedRounds;
    public long firstSessionUnixMilliseconds;
    // Legacy saves provide a conservative initial baseline. Only interstitials update it now.
    public long lastAdUnixMilliseconds;
}

/// <summary>Round eligibility, frequency and rewards shared by the dummy and SDK adapters.</summary>
public sealed class CursorDashRoundAds
{
    readonly CursorDashAdSettings settings;
    readonly CursorDashAdFrequency frequency;
    readonly ICursorDashAdProvider provider;
    readonly Func<long> now;
    readonly Action saveFrequency;
    readonly Action<bool> blockGame;
    readonly Action<CursorDashAdKind> count;
    object activeRequest;
    bool completed, rewardAvailable, rewardedOnThisResult;
    BigInteger basePoints;

    // Data tracking: an ad on screen, its close (completed = watched to the end) and a rewarded ad that paid out.
    public event Action<CursorDashAdKind> Shown;
    public event Action<CursorDashAdKind, bool> Closed;
    public event Action Rewarded;

    public bool IsShowing => activeRequest != null;
    public bool InterstitialsRemoved { get; set; }
    public bool CanReward => rewardAvailable && !IsShowing && provider.IsReady(CursorDashAdKind.Rewarded);
    public int RewardMultiplier => Math.Max(1, settings.rewardMultiplier);

    public CursorDashRoundAds(CursorDashAdSettings settings, CursorDashAdFrequency frequency,
        ICursorDashAdProvider provider, Func<long> now, Action saveFrequency,
        Action<bool> blockGame, Action<CursorDashAdKind> count)
    {
        this.settings = settings;
        this.frequency = frequency;
        this.provider = provider;
        this.now = now;
        this.saveFrequency = saveFrequency;
        this.blockGame = blockGame;
        this.count = count;
        if (frequency.firstSessionUnixMilliseconds == 0)
        {
            frequency.firstSessionUnixMilliseconds = now();
            saveFrequency();
        }
    }

    public void BeginRound() { completed = rewardAvailable = rewardedOnThisResult = false; }
    public void LeaveResult() { rewardAvailable = false; }

    public void CompleteRound(BigInteger points)
    {
        if (completed) return;
        completed = rewardAvailable = true;
        basePoints = points;
        if (frequency.completedRounds < int.MaxValue) frequency.completedRounds++;
        saveFrequency();
    }

    public void BeforeReplay(Action start)
    {
        if (IsShowing) return;
        long since = Math.Max(frequency.firstSessionUnixMilliseconds, frequency.lastAdUnixMilliseconds);
        bool due = completed && !rewardedOnThisResult && !InterstitialsRemoved &&
            frequency.completedRounds >= Math.Max(1, settings.roundsPerInterstitial) &&
            now() - since >= Math.Max(0, settings.minimumIntervalSeconds) * 1000L;
        BeginRound();
        if (due && provider.IsReady(CursorDashAdKind.Interstitial))
            Show(CursorDashAdKind.Interstitial, earned => start());
        else start();
    }

    public void WatchReward(Func<BigInteger, bool> grant)
    {
        if (!CanReward) return;
        var final = basePoints * RewardMultiplier;
        Show(CursorDashAdKind.Rewarded, earned =>
        {
            if (!earned || !rewardAvailable) return;
            rewardAvailable = false;
            if (grant(final)) { count(CursorDashAdKind.Rewarded); Rewarded?.Invoke(); }
        });
    }

    private void Show(CursorDashAdKind kind, Action<bool> finish)
    {
        var request = new object();
        activeRequest = request;
        bool shown = false;
        blockGame(true);
        Action displayed = () =>
        {
            if (activeRequest != request || shown) return;
            shown = true;
            if (kind == CursorDashAdKind.Interstitial)
            {
                frequency.lastAdUnixMilliseconds = now();
                frequency.completedRounds = 0;
            }
            else rewardedOnThisResult = true;
            saveFrequency();
            if (kind == CursorDashAdKind.Interstitial) count(kind);
            Shown?.Invoke(kind);
        };
        Action<bool> closed = earned =>
        {
            if (activeRequest != request) return;
            activeRequest = null;
            if (shown && kind == CursorDashAdKind.Interstitial)
            {
                frequency.lastAdUnixMilliseconds = now();
                saveFrequency();
            }
            blockGame(false);
            // An interstitial can only be closed once its countdown ends; a rewarded one can be left early.
            if (shown) Closed?.Invoke(kind, kind == CursorDashAdKind.Interstitial || earned);
            finish(shown && earned);
        };
        if (!provider.TryShow(kind, displayed, closed)) closed(false);
    }

    public void Dispose()
    {
        if (IsShowing)
        {
            activeRequest = null;
            blockGame(false);
        }
        BeginRound();
    }
}
