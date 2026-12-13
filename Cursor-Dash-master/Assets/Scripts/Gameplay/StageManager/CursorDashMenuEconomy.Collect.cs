using System;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;

/// <summary>
/// Leaving the result, the earned currency bursts out of the award line as a handful of currency marks that
/// fly into the wallet one after another; the wallet ticks with each and its balance rolls up to the new total.
/// Any other balance increase (a purchase) rolls the same way; a spend snaps down.
/// </summary>
public sealed partial class CursorDashMenuEconomy
{
    private sealed class Coin
    {
        public Image image;
        public Vector2 from, burst, control;
        public float delay;
        public bool landed;
    }

    // From 3 marks (10 or less) to 10 (about 30,000): two more for every tenfold, so a big bundle reads bigger without a swarm.
    private const int MinCoins = 3, MaxCoins = 10;
    private const float BurstSeconds = .2f, FlightSeconds = .5f, CoinStagger = .045f, CoinSize = 22f;
    private RectTransform coinLayer;
    private readonly Coin[] coins = new Coin[MaxCoins];
    private int coinCount, coinsLanded;
    private long collectAmount;
    private float collectAge = -1f, walletPulse = 1f;
    private long balanceShown = -1, balanceText = -2;
    private readonly System.Random scatter = new System.Random(7);
    private Image flightTarget;

    private bool Collecting => collectAge >= 0f;
    /// <summary>The part of the award still in flight: the wallet shows the balance without it until it lands.</summary>
    private long CollectPending => Collecting && coinCount > 0 ? collectAmount * (coinCount - coinsLanded) / coinCount : 0;

    private void BuildCollect()
    {
        coinLayer = Kit.Stretch("Award flight", design);
        var layer = coinLayer.gameObject.AddComponent<Canvas>();
        layer.overrideSorting = true; layer.sortingOrder = menu.Canvas.sortingOrder + 215;
        for (int i = 0; i < coins.Length; i++)
        {
            var image = Kit.Art("currency", coinLayer, Mid, Vector2.zero, CoinSize, Kit.Ink);
            image.raycastTarget = false; image.enabled = false;
            coins[i] = new Coin { image = image };
        }
        coinLayer.gameObject.SetActive(false);
    }

    /// <summary>Called when the player leaves the result: the shown award flies into the wallet.</summary>
    public void CollectAward()
    {
        if (result == null || !result.gameObject.activeSelf || previousResultAmount <= 0 || !Ready) return;
        // Keep the wallet at the old total while the marks are in the air (the award may already be credited).
        if (balanceShown >= 0) balanceShown = Math.Min(balanceShown, Math.Max(0, DummyIAP.Coins - previousResultAmount));
        Fly(awardIcon.rectTransform, walletIcon, previousResultAmount);
    }

    /// <summary>A bought bundle pours into the shop's balance the same way the round award pours into the wallet.</summary>
    private void CollectPurchase(string productId)
    {
        foreach (var row in bundleRows)
            if (row.product.id == productId && row.icon != null) { Fly(row.icon.rectTransform, sheetIcon, row.product.coins); return; }
    }

    private void Fly(RectTransform from, Image to, long amount)
    {
        if (amount <= 0) return;
        if (Collecting) FinishCollect();
        collectAmount = amount; flightTarget = to;
        coinCount = Mathf.Clamp(Mathf.RoundToInt(MinCoins + 2f * Mathf.Log10(Mathf.Max(1f, collectAmount) / 10f)), MinCoins, MaxCoins);
        coinsLanded = 0; collectAge = 0f;
        Vector2 origin = (Vector2)coinLayer.InverseTransformPoint(from.position);
        for (int i = 0; i < coinCount; i++)
        {
            var coin = coins[i];
            float angle = Mathf.Lerp(20f, 160f, (float)scatter.NextDouble()) * Mathf.Deg2Rad;
            float reach = Mathf.Lerp(26f, 64f, (float)scatter.NextDouble());
            coin.from = origin;
            coin.burst = origin + new Vector2(Mathf.Cos(angle) * reach * 1.3f, Mathf.Sin(angle) * reach);
            coin.control = coin.burst + new Vector2(Mathf.Lerp(-40f, 40f, (float)scatter.NextDouble()), 120f);
            coin.delay = i * CoinStagger;
            coin.landed = false;
            coin.image.enabled = true;
            coin.image.rectTransform.anchoredPosition = origin;
            coin.image.rectTransform.localScale = Vector3.zero;
        }
        coinLayer.gameObject.SetActive(true);
    }

    private void PresentCollect(float dt)
    {
        walletPulse = Mathf.Min(1f, walletPulse + dt / .18f);
        float pulse = 1f + .2f * Mathf.Sin(walletPulse * Mathf.PI);
        walletIcon.rectTransform.localScale = Vector3.one * (flightTarget == walletIcon || flightTarget == null ? pulse : 1f);
        if (sheetIcon != null) sheetIcon.rectTransform.localScale = Vector3.one * (flightTarget == sheetIcon ? pulse : 1f);
        if (!Collecting) return;
        // A new round or a sheet cuts the flight short: everything lands at once.
        if (!flow.IsMenu && !flow.IsReturning) { FinishCollect(); return; }
        collectAge += dt;
        Vector2 target = (Vector2)coinLayer.InverseTransformPoint((flightTarget != null ? flightTarget : walletIcon).rectTransform.position);
        for (int i = 0; i < coinCount; i++)
        {
            var coin = coins[i];
            if (coin.landed) continue;
            float age = collectAge - coin.delay;
            var rect = coin.image.rectTransform;
            if (age < 0f) continue;
            if (age < BurstSeconds)
            {
                float t = Kit.EaseOut(age / BurstSeconds);
                rect.anchoredPosition = Vector2.Lerp(coin.from, coin.burst, t);
                rect.localScale = Vector3.one * Mathf.Lerp(.4f, 1.1f, t);
                continue;
            }
            float f = Mathf.Clamp01((age - BurstSeconds) / FlightSeconds);
            // Accelerates into the wallet along a short arc.
            float u = f * f;
            Vector2 a = Vector2.Lerp(coin.burst, coin.control, u), b = Vector2.Lerp(coin.control, target, u);
            rect.anchoredPosition = Vector2.Lerp(a, b, u);
            rect.localScale = Vector3.one * Mathf.Lerp(1.1f, .7f, u);
            if (f < 1f) continue;
            coin.landed = true; coin.image.enabled = false;
            coinsLanded++; walletPulse = 0f;
        }
        if (coinsLanded >= coinCount) FinishCollect();
    }

    private void FinishCollect()
    {
        collectAge = -1f; coinsLanded = coinCount = 0; collectAmount = 0;
        foreach (var coin in coins) coin.image.enabled = false;
        coinLayer.gameObject.SetActive(false);
    }

    /// <summary>The wallet number rolls toward the balance: quickly at first, settling on the exact total.</summary>
    private void PresentBalance(float dt)
    {
        if (!Ready) return;
        long target = Math.Max(0, DummyIAP.Coins - CollectPending);
        if (balanceShown < 0) balanceShown = target;
        else if (target < balanceShown) { if (!Collecting) balanceShown = target; }
        else if (target > balanceShown)
        {
            long step = (long)Math.Ceiling((target - balanceShown) * (1.0 - Math.Exp(-dt * 7.0)));
            balanceShown = Math.Min(target, balanceShown + Math.Max(1, step));
        }
        if (balanceText == balanceShown) return;
        balanceText = balanceShown;
        DisplayBalance(N(balanceShown));
    }
}
