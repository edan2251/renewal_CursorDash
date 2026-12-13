using System.Numerics;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// The game's side of data tracking (lecture 14). DummyAnalytics (the course module, left as shipped) sends each
/// event to Firebase `events/uid`; this class decides where and what is recorded:
///   session_start first          (module, on the first sign-in of the run)
///   login         method         guest / google, once per account per run and again when a guest links Google
///   game_start    mode           normal / tutorial / training
///   game_over     score, reason  death / quit (home from pause) / restart (retry from pause) / tutorial_done
///   ad_show       kind           interstitial / rewarded, when the ad is on screen
///   ad_close      kind, completed
///   ad_reward     reward         double_cursors, only when the rewarded ad paid out
///   purchase      product, state every outcome, including Cancelled / Failed / Pending
///   coin_spend    amount, where  cursor_unlock
///   session_end   during         WebGL only: sent as the page is hidden or closed (ad / round / menu)
/// Offline play has no account, so nothing is recorded. A session_end followed by more events in the same
/// session was only a short leave (another tab, app switch); the metrics page treats the last event as the end.
/// </summary>
public static class CursorDashAnalytics
{
    private static bool active, google, roundOpen, adOpen;
    private static string uid;

    /// <summary>Every sign-in and token refresh: (re)initialise the module and keep the leave signal's credential fresh.</summary>
    public static void SignedIn(string database, string user, string token, bool isGoogle)
    {
        if (string.IsNullOrEmpty(database) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(token)) return;
        EnsureModule(database);
        DummyAnalytics.Init(user, token);
        if (!DummyAnalytics.IsReady) return;
        bool announce = !active || user != uid || isGoogle != google;
        active = true; uid = user; google = isGoogle;
        if (announce) DummyAnalytics.Log("login", "method", isGoogle ? "google" : "guest");
        ConfigureLeave(database.TrimEnd('/') + "/events/" + user + ".json?auth=" + token, DummyAnalytics.SessionId);
    }

    public static void SignedOut()
    {
        active = false; uid = null;
        ClearLeave();
    }

    public static void RoundStarted(string mode)
    {
        if (roundOpen) RoundEnded(BigInteger.Zero, "restart");
        roundOpen = true;
        Log("game_start", "mode", mode);
        PushPhase();
    }

    public static void RoundEnded(BigInteger score, string reason)
    {
        if (!roundOpen) return;
        roundOpen = false;
        Log("game_over", "score", Number(score), "reason", reason);
        PushPhase();
    }

    public static void AdShown(CursorDashAdKind kind)
    {
        adOpen = true;
        Log("ad_show", "kind", Kind(kind));
        PushPhase();
    }

    public static void AdClosed(CursorDashAdKind kind, bool completed)
    {
        adOpen = false;
        Log("ad_close", "kind", Kind(kind), "completed", completed);
        PushPhase();
    }

    public static void AdRewarded() => Log("ad_reward", "reward", "double_cursors");

    public static void Purchase(string product, PurchaseState state) => Log("purchase", "product", product ?? "", "state", state.ToString());

    public static void Spend(long amount, string where) => Log("coin_spend", "amount", amount, "where", where);

    private static void Log(string name, string key, object value, string key2 = null, object value2 = null)
    {
        if (!active || !DummyAnalytics.IsReady) return;
        if (key2 == null) DummyAnalytics.Log(name, key, value);
        else DummyAnalytics.Log(name, key, value, key2, value2);
    }

    private static object Number(BigInteger value) => value <= long.MaxValue && value >= long.MinValue ? (object)(long)value : value.ToString();
    private static string Kind(CursorDashAdKind kind) => kind == CursorDashAdKind.Rewarded ? "rewarded" : "interstitial";

    private static void EnsureModule(string database)
    {
        var module = Object.FindAnyObjectByType<DummyAnalytics>();
        if (module == null)
        {
            // The game has one scene and builds itself in code, so the module's object is made here, not placed in a Menu scene.
            module = new GameObject("DummyAnalytics").AddComponent<DummyAnalytics>();
        }
        module.dbUrl = database;
        module.logToConsole = Application.isEditor || Debug.isDebugBuild;
    }

    private static void PushPhase() => SetLeavePhase(adOpen ? "ad" : roundOpen ? "round" : "menu");

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void CursorDashAnalytics_Configure(string url, string session);
    [DllImport("__Internal")] private static extern void CursorDashAnalytics_SetPhase(string phase);
    [DllImport("__Internal")] private static extern void CursorDashAnalytics_Clear();
    private static void ConfigureLeave(string url, string session) { CursorDashAnalytics_Configure(url, session); PushPhase(); }
    private static void SetLeavePhase(string phase) => CursorDashAnalytics_SetPhase(phase);
    private static void ClearLeave() => CursorDashAnalytics_Clear();
#else
    private static void ConfigureLeave(string url, string session) { }
    private static void SetLeavePhase(string phase) { }
    private static void ClearLeave() { }
#endif
}
