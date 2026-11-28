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
    private readonly System.Random random = new System.Random();
    private readonly Network[] inventory = new Network[2];
    private CursorDashAdKind currentKind;
    private Network currentAd;
    private double remaining, segmentStart;
    private bool focused = true, paused;
    private Action<bool> onClose;
    private GUIStyle titleStyle, detailStyle, closeStyle;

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
        remaining = Mathf.Max(0, kind == CursorDashAdKind.Rewarded ? rewardedSeconds : interstitialSeconds);
        segmentStart = Time.realtimeSinceStartupAsDouble;
        onClose = closed;
        displayed();
        return true;
    }

    private void Close(bool earned)
    {
        var notify = onClose;
        onClose = null;
        currentAd = null;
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
        Debug.Log($"비딩 100회 · 채움 {filled}% · 평균 eCPM ${(filled > 0 ? total / filled : 0):F2} · 예상 수익 ${total / 1000:F3} · 대기 {askSeconds:F2}초");
    }

    private void OnGUI()
    {
        if (currentAd == null) return;
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = CursorDashTypography.MediumFont };
            detailStyle = new GUIStyle(titleStyle);
            closeStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, font = titleStyle.font };
        }
        int unit = Mathf.Max(15, Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * .048f));
        titleStyle.fontSize = unit;
        detailStyle.fontSize = Mathf.Max(13, unit * 2 / 3);
        closeStyle.fontSize = detailStyle.fontSize;
        var previous = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -1000;
        GUI.color = new Color(.035f, .06f, .09f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var safe = Screen.safeArea;
        float top = Screen.height - safe.yMax;
        double left = VisibleTimeLeft;
        string title = currentKind == CursorDashAdKind.Rewarded ? "보상형 광고" : "전면 광고";
        if (left > 0) title += "   " + Math.Ceiling(left);
        GUI.Label(new Rect(safe.x, top + safe.height * .45f, safe.width, unit * 2), title, titleStyle);
        GUI.Label(new Rect(safe.x, top + safe.height * .45f + unit * 2, safe.width, unit * 1.5f), "테스트 광고 · " + currentAd.name, detailStyle);
        float hit = Mathf.Max(44, unit * 2);
        float width = Mathf.Min(safe.width - 16, hit * 2.1f);
        string action = currentKind == CursorDashAdKind.Interstitial ? "닫기" : left > 0 ? "보상 없이 닫기" : "점수 받기";
        if ((currentKind == CursorDashAdKind.Rewarded || left <= 0) &&
            GUI.Button(new Rect(safe.xMax - width - 8, top + 8, width, hit), action, closeStyle))
            Close(currentKind == CursorDashAdKind.Rewarded && left <= 0);
        GUI.color = previous;
        GUI.depth = depth;
    }
}
