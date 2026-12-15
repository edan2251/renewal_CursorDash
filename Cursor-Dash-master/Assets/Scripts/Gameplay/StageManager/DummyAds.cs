using System;
using System.Collections;
using UnityEngine;

// Based on the lecture 11 DummyAds sample. Bid independently of the game's random sequence.
public sealed class DummyAds : CursorDashAdProvider
{
    [Serializable]
    public sealed class Network
    {
        public string name;
        [Min(0)] public float eCPM;
        [Range(0, 1)] public float fillRate;
    }

    [SerializeField] private Network[] networks = {
        new Network { name = "Network A", eCPM = 10, fillRate = .5f },
        new Network { name = "Network B", eCPM = 9, fillRate = .6f },
        new Network { name = "Network C", eCPM = 7, fillRate = .8f }
    };
    [SerializeField] private bool noFill;
    [SerializeField, Min(0)] private float askSeconds = .5f;
    [SerializeField, Min(0)] private float interstitialSeconds = 3f;
    [SerializeField, Min(0)] private float rewardedSeconds = 5f;
    [SerializeField] private Texture2D creativeArtwork;
    private readonly System.Random random = new System.Random();
    private readonly Network[] inventory = new Network[2];
    private CursorDashAdKind currentKind;
    private Network currentAd;
    private double duration, remaining, segmentStart;
    private bool focused = true, paused;
    private Action<bool> onClose;
    private DummyAdView view;
    private KnockBoxAdReel reel;

    private void OnEnable()
    {
        StartCoroutine(Load(CursorDashAdKind.Interstitial));
        StartCoroutine(Load(CursorDashAdKind.Rewarded));
    }

    private Network Bid(out float price)
    {
        Network winner = null;
        price = 0;
        foreach (var network in networks)
        {
            if (network == null || random.NextDouble() >= network.fillRate) continue;
            float bid = network.eCPM * (.5f + (float)random.NextDouble());
            if (winner == null || bid > price) { winner = network; price = bid; }
        }
        return winner;
    }

    private IEnumerator Load(CursorDashAdKind kind)
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0, askSeconds));
            if (!noFill) inventory[(int)kind] = Bid(out _);
            if (inventory[(int)kind] != null) yield break;
            yield return new WaitForSecondsRealtime(2f);
        }
    }

    public override bool IsReady(CursorDashAdKind kind) =>
        isActiveAndEnabled && !noFill && currentAd == null && inventory[(int)kind] != null;

    public override bool TryShow(CursorDashAdKind kind, Action displayed, Action<bool> closed)
    {
        if (!IsReady(kind)) return false;
        currentKind = kind;
        currentAd = inventory[(int)kind];
        inventory[(int)kind] = null;
        duration = remaining = Mathf.Max(0, kind == CursorDashAdKind.Rewarded ? rewardedSeconds : interstitialSeconds);
        segmentStart = Time.realtimeSinceStartupAsDouble;
        onClose = closed;
        if (kind == CursorDashAdKind.Rewarded) (reel ??= new KnockBoxAdReel(transform)).Begin();
        displayed();
        return true;
    }

    private void Close(bool earned)
    {
        var notify = onClose;
        onClose = null;
        currentAd = null;
        reel?.Stop();
        if (isActiveAndEnabled) StartCoroutine(Load(currentKind));
        notify?.Invoke(earned);
    }

    private double VisibleTimeLeft => Math.Max(0, remaining - (focused && !paused ? Time.realtimeSinceStartupAsDouble - segmentStart : 0));

    private void OnApplicationFocus(bool value)
    {
        remaining = VisibleTimeLeft;
        segmentStart = Time.realtimeSinceStartupAsDouble;
        focused = value;
    }

    private void OnApplicationPause(bool value)
    {
        remaining = VisibleTimeLeft;
        segmentStart = Time.realtimeSinceStartupAsDouble;
        paused = value;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        Array.Clear(inventory, 0, inventory.Length);
        if (currentAd != null) Close(false);
    }

    [ContextMenu("비딩 100회 시뮬레이션")]
    private void Simulate()
    {
        int filled = 0;
        float total = 0;
        for (int i = 0; i < 100; i++)
            if (!noFill && Bid(out float price) != null) { filled++; total += price; }
        Debug.Log($"비딩 100회 / 채움 {filled}% / 평균 eCPM ${(filled > 0 ? total / filled : 0):F2} / 예상 수익 ${total / 1000:F3} / 대기 {askSeconds:F2}초");
    }

    private void Update()
    {
        if (currentAd != null && currentKind == CursorDashAdKind.Rewarded) reel?.Advance(Time.unscaledDeltaTime, focused && !paused);
    }

    private void OnGUI()
    {
        if (currentAd == null) return;
        if (view == null) view = new DummyAdView(CursorDashTypography.MediumFont, creativeArtwork);
        var safe = Screen.safeArea;
        double left = VisibleTimeLeft;
        bool rewarded = currentKind == CursorDashAdKind.Rewarded;
        if (view.Draw(new Rect(0, 0, Screen.width, Screen.height),
            new Rect(safe.xMin, Screen.height - safe.yMax, safe.width, safe.height),
            rewarded ? reel : null, currentAd.name, rewarded, duration, left))
            Close(rewarded && left <= 0);
        else if (view.PressedLink != null) CursorDashExternalLink.Open(view.PressedLink);
    }

    private void OnDestroy() { view?.Dispose(); reel?.Dispose(); }
}
