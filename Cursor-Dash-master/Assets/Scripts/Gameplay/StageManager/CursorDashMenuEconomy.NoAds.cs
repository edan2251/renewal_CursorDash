using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Kit = CursorDashUiKit;
using Glyph = CursorDashLineIcon.Glyph;

/// <summary>
/// "Remove ads" has one mark everywhere: an ad screen under a ban sign (shop row, confirmation, reward card).
/// Paying on the confirmation keeps its mark on screen while the rest of the dialog fades; it waits there while the
/// purchase is processed, then grows in place into the reward (punch, square shards, "NO ADS!"), and finally flies
/// down into the shop row and settles there. A tap skips to the return; a failed purchase just lets it fade.
/// </summary>
public sealed partial class CursorDashMenuEconomy
{
    private const float NoAdsFly = .45f, NoAdsHold = 1.75f, NoAdsBack = .4f, NoAdsBig = 112f, NoAdsSmall = 24f;
    private RectTransform noAdsLayer, noAdsRowMark, noAdsCardMark;
    private Graphic noAdsScrim;
    private TMP_Text noAdsTitle, noAdsLine;
    private CursorDashBox[] noAdsShards;
    private Graphic[] noAdsMarkGraphics;
    private float noAdsAt = -1f, noAdsSettle = 1f, noAdsHeldAt = -1f, noAdsFromSize = NoAdsBig, noAdsRelease = -1f;
    private Vector2 noAdsFrom;
    private static readonly Color ConfirmShade = new Color(.047f, .031f, .086f, .94f);
    private static readonly Vector2 NoAdsCenter = new Vector2(0, 40);

    /// <summary>The remove-ads mark: the ad screen with the ban sign drawn over it, both in one square.</summary>
    private RectTransform NoAdsMark(string name, Transform parent, Vector2 anchor, Vector2 position, float size)
    {
        var mark = Kit.Rect(name, parent, anchor, position, new Vector2(size, size));
        var screen = Kit.Icon("Ad", mark, Mid, Vector2.zero, size * .54f, Glyph.Ad, Kit.Ink);
        // Inset by a fraction, so the screen keeps its place inside the ring at any size.
        var inner = screen.rectTransform;
        inner.anchorMin = Vector2.one * .23f; inner.anchorMax = Vector2.one * .77f; inner.offsetMin = inner.offsetMax = Vector2.zero;
        var ban = Kit.Icon("Ban", mark, Mid, Vector2.zero, size, Glyph.Block, Kit.Ink);
        Kit.Stretch(ban.rectTransform);
        return mark;
    }

    private void BuildNoAds(RectTransform rowMark)
    {
        noAdsRowMark = rowMark;
        noAdsLayer = Kit.Stretch("No ads reward", design);
        var layer = noAdsLayer.gameObject.AddComponent<Canvas>();
        layer.overrideSorting = true; layer.sortingOrder = menu.Canvas.sortingOrder + 250;
        noAdsLayer.gameObject.AddComponent<GraphicRaycaster>();
        noAdsScrim = Kit.Fill(noAdsLayer, Kit.Scrim, "Scrim");
        noAdsScrim.rectTransform.offsetMin = new Vector2(-3000, -3000); noAdsScrim.rectTransform.offsetMax = new Vector2(3000, 3000);
        noAdsScrim.raycastTarget = true;
        var skip = noAdsScrim.gameObject.AddComponent<Button>(); skip.targetGraphic = noAdsScrim; skip.transition = Selectable.Transition.None;
        skip.onClick.AddListener(SkipNoAds);

        noAdsShards = new CursorDashBox[10];
        for (int k = 0; k < noAdsShards.Length; k++)
        {
            var shard = Kit.Rect("Shard", noAdsLayer, Mid, NoAdsCenter, new Vector2(7, 7)).gameObject.AddComponent<CursorDashBox>();
            shard.raycastTarget = false; shard.color = Kit.Ink; shard.enabled = false; noAdsShards[k] = shard;
        }
        noAdsCardMark = NoAdsMark("Remove ads mark", noAdsLayer, Mid, NoAdsCenter, NoAdsBig);
        noAdsMarkGraphics = noAdsCardMark.GetComponentsInChildren<Graphic>();
        noAdsTitle = Kit.Label("NO ADS", noAdsLayer, Mid, NoAdsCenter + new Vector2(0, -96), new Vector2(360, 56), 44, TextAlignmentOptions.Center, Kit.Ink, fonts, BoldFont);
        noAdsTitle.enableAutoSizing = false; noAdsTitle.fontStyle = FontStyles.Italic; noAdsTitle.characterSpacing = 4; noAdsTitle.text = "NO ADS!";
        noAdsLine = Text("No ads line", noAdsLayer, Mid, NoAdsCenter + new Vector2(0, -136), new Vector2(340, 22), 15, TextAlignmentOptions.Center, Kit.Dim, false);
        noAdsLayer.gameObject.SetActive(false);
    }

    /// <summary>Paying for remove-ads: the confirmation's mark stays put above everything while the payment runs.</summary>
    private void HoldNoAds()
    {
        noAdsFrom = noAdsLayer.InverseTransformPoint(confirmBlock.position);
        noAdsFromSize = confirmBlock.rect.width * confirmBlock.lossyScale.x / Mathf.Max(1e-5f, noAdsLayer.lossyScale.x);
        noAdsHeldAt = Time.unscaledTime; noAdsAt = -1f; noAdsRelease = -1f;
        noAdsTitle.alpha = noAdsLine.alpha = 0f;
        noAdsLayer.gameObject.SetActive(true);
        noAdsLayer.SetAsLastSibling();
    }

    /// <summary>The payment did not go through: the held mark fades with the dark.</summary>
    private void ReleaseNoAds()
    {
        if (noAdsHeldAt >= 0f && noAdsAt < 0f) { noAdsHeldAt = -1f; noAdsRelease = Time.unscaledTime; }
    }

    private void PlayNoAds()
    {
        if (noAdsHeldAt < 0f)
        {
            // Bought without the dialog on screen (an approval that came later): start from the shop row.
            noAdsFrom = noAdsRowMark != null ? (Vector2)noAdsLayer.InverseTransformPoint(noAdsRowMark.position) : NoAdsCenter;
            noAdsFromSize = NoAdsSmall;
        }
        noAdsHeldAt = -1f; noAdsRelease = -1f;
        noAdsAt = Time.unscaledTime;
        // New copy is Korean/English only (the Japanese/Chinese menu fonts hold just the menu glyphs).
        noAdsLine.text = CursorDashTuning.MenuLanguage == "ko" ? "이제 광고가 나오지 않아요" : "Ads are gone for good";
        noAdsLayer.gameObject.SetActive(true);
        noAdsLayer.SetAsLastSibling();
    }

    private void SkipNoAds()
    {
        float t = Time.unscaledTime - noAdsAt;
        if (noAdsAt >= 0f && t > NoAdsFly + .25f && t < NoAdsHold) noAdsAt = Time.unscaledTime - NoAdsHold;
    }

    private void PresentNoAds()
    {
        // After the mark is home, the row's own mark gives one small beat.
        noAdsSettle = Mathf.Min(1f, noAdsSettle + Time.unscaledDeltaTime / .25f);
        if (noAdsRowMark != null) noAdsRowMark.localScale = Vector3.one * (1f + .3f * Mathf.Sin(noAdsSettle * Mathf.PI));
        if (noAdsHeldAt >= 0f || noAdsRelease >= 0f) { PresentHeldNoAds(); return; }
        if (noAdsAt < 0f) return;
        float t = Time.unscaledTime - noAdsAt;
        bool away = t < NoAdsHold + NoAdsBack;
        // The row's mark is the one that comes home: it is hidden until the card's copy lands on it.
        if (noAdsRowMark != null && noAdsRowMark.gameObject.activeSelf == away) noAdsRowMark.gameObject.SetActive(!away);
        if (!away)
        {
            noAdsAt = -1f; noAdsSettle = 0f;
            noAdsLayer.gameObject.SetActive(false);
            return;
        }
        Vector2 home = noAdsRowMark != null ? (Vector2)noAdsLayer.InverseTransformPoint(noAdsRowMark.position) : NoAdsCenter;
        float homeSize = noAdsRowMark != null ? noAdsRowMark.rect.width * noAdsRowMark.lossyScale.x / Mathf.Max(1e-5f, noAdsLayer.lossyScale.x) : NoAdsSmall;
        float back = Mathf.Clamp01((t - NoAdsHold) / NoAdsBack), gone = Kit.Smooth(back);
        float fly = Kit.EaseOut(t / NoAdsFly);
        // The dark of the confirmation eases into the lighter reward dim, then lifts as the mark heads home.
        var scrim = Color.Lerp(ConfirmShade, Kit.Scrim, fly); scrim.a *= 1f - gone; noAdsScrim.color = scrim;

        // Grow: from the confirmation's mark (or the row) to the middle, with an overshoot and a turn that unwinds.
        float hit = t - NoAdsFly;
        float punch = hit > 0f && hit < .3f ? Mathf.Sin(hit / .3f * Mathf.PI) * .14f : 0f;
        float jolt = hit > 0f && hit < .25f ? Mathf.Sin(hit * 60f) * (1f - hit / .25f) : 0f;
        Vector2 at = Vector2.Lerp(noAdsFrom, NoAdsCenter, fly);
        float size = Mathf.Lerp(noAdsFromSize, NoAdsBig, fly) * (1f + punch);
        float spin = -14f * Mathf.Sin(fly * Mathf.PI) + 7f * jolt;
        // Back: down into the shop row, shrinking to its size.
        if (back > 0f)
        {
            float home01 = Kit.Smooth(back);
            at = Vector2.Lerp(NoAdsCenter, home, home01);
            size = Mathf.Lerp(NoAdsBig, homeSize, home01);
            spin = 0f;
        }
        PlaceNoAdsMark(at + new Vector2(3f * jolt, 0), size, spin, 1f);
        for (int k = 0; k < noAdsShards.Length; k++)
        {
            var shard = noAdsShards[k];
            float q = Mathf.Clamp01(hit / .55f);
            bool flying = hit > 0f && q < 1f;
            if (shard.enabled != flying) shard.enabled = flying;
            if (!flying) continue;
            float direction = (k * 36f + 18f + 10f * Mathf.Sin(k * 2.1f)) * Mathf.Deg2Rad;
            float reach = 58f + (46f + 16f * Mathf.Sin(k * 1.3f)) * Kit.EaseOut(q);
            var r = shard.rectTransform;
            r.anchoredPosition = NoAdsCenter + new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * reach;
            r.localEulerAngles = new Vector3(0, 0, 45f + 240f * q * (k % 2 == 0 ? 1f : -1f));
            r.localScale = Vector3.one * (1f - .7f * q);
            shard.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, 1f - q);
        }
        // "NO ADS!" pops in on the landing and leaves as the mark heads home.
        float pop = Mathf.Clamp01((hit - .02f) / .22f);
        noAdsTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.45f, 1f, Kit.EaseOut(pop));
        noAdsTitle.alpha = pop * (1f - Kit.Smooth(back * 2f));
        noAdsLine.alpha = Kit.Smooth((hit - .15f) / .25f) * (1f - Kit.Smooth(back * 2f));
    }

    /// <summary>While paying: the mark breathes where the confirmation left it. On a failed payment it fades away.</summary>
    private void PresentHeldNoAds()
    {
        if (noAdsHeldAt >= 0f && Time.unscaledTime - noAdsHeldAt > 10f) ReleaseNoAds();
        float fade = noAdsRelease >= 0f ? 1f - Kit.Smooth((Time.unscaledTime - noAdsRelease) / .25f) : 1f;
        if (fade <= 0f) { noAdsRelease = -1f; noAdsLayer.gameObject.SetActive(false); return; }
        float breath = noAdsHeldAt >= 0f ? 1f + .04f * Mathf.Sin((Time.unscaledTime - noAdsHeldAt) * 5f) : 1f;
        var scrim = ConfirmShade; scrim.a *= fade; noAdsScrim.color = scrim;
        PlaceNoAdsMark(noAdsFrom, noAdsFromSize * breath, 0f, fade);
        foreach (var shard in noAdsShards) if (shard.enabled) shard.enabled = false;
    }

    private void PlaceNoAdsMark(Vector2 at, float size, float spin, float alpha)
    {
        noAdsCardMark.anchoredPosition = at;
        noAdsCardMark.sizeDelta = Vector2.one * size;
        noAdsCardMark.localEulerAngles = new Vector3(0, 0, spin);
        foreach (var graphic in noAdsMarkGraphics)
            graphic.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, alpha);
    }
}
