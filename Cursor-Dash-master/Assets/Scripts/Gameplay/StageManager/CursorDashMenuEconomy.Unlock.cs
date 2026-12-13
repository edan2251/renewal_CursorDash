using UnityEngine;

using Kit = CursorDashUiKit;
using Glyph = CursorDashLineIcon.Glyph;

/// <summary>
/// A locked cursor carries a lock over it. Unlocking shakes the lock, it springs open and breaks into square shards
/// while the cursor brightens to full; "tap to start" returns once the pieces are gone.
/// </summary>
public sealed partial class CursorDashMenuEconomy
{
    private const float ShakeSeconds = .34f, BreakSeconds = .5f, LockSize = 30f;
    private RectTransform lockRoot;
    private CursorDashLineIcon lockIcon;
    private CursorDashBox[] shards;
    private float breakAt = -1f, showcaseVisibility = 1f;

    private bool Breaking => breakAt >= 0f;
    private float BreakTime => Time.unscaledTime - breakAt;

    private void BuildUnlock()
    {
        lockRoot = Kit.Rect("Cursor lock", selector, Mid, Vector2.zero, new Vector2(LockSize, LockSize));
        shards = new CursorDashBox[8];
        for (int k = 0; k < shards.Length; k++)
        {
            var shard = Kit.Rect("Shard", lockRoot, Mid, Vector2.zero, new Vector2(5, 5)).gameObject.AddComponent<CursorDashBox>();
            shard.raycastTarget = false; shard.color = Kit.Ink; shard.enabled = false; shards[k] = shard;
        }
        lockIcon = Kit.Icon("Lock", lockRoot, Mid, Vector2.zero, LockSize, Glyph.Lock, Kit.Ink);
        lockRoot.gameObject.SetActive(false);
    }

    private void StartBreak() => breakAt = Time.unscaledTime;

    /// <summary>The cursor's own opacity while it is locked, breaking free or owned.</summary>
    private float OwnedShade(bool owned)
    {
        if (Breaking) return Mathf.Lerp(.3f, 1f, Kit.Smooth((BreakTime - ShakeSeconds) / .3f));
        return owned ? 1f : .3f;
    }

    /// <summary>A short swell of the cursor as the lock breaks.</summary>
    private float BreakPop => Breaking ? 1f + .08f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((BreakTime - ShakeSeconds) / .35f)) : 1f;

    private void PresentUnlock()
    {
        if (Breaking && BreakTime >= ShakeSeconds + BreakSeconds) { breakAt = -1f; dirty = true; }
        bool show = lobby == LobbyState.Shown && (Breaking || !Owned(Current.Id));
        if (lockRoot.gameObject.activeSelf != show) lockRoot.gameObject.SetActive(show);
        if (!show) return;
        Vector2 at = showcase.rectTransform.anchoredPosition;
        float alpha = showcaseVisibility, angle = 0f, scale = 1f;
        Glyph glyph = Glyph.Lock;
        Vector2 offset = Vector2.zero;
        float q = -1f;
        if (Breaking)
        {
            float t = BreakTime;
            if (t < ShakeSeconds)
            {
                // Rattle: a fast swing that grows a little tighter, and a sideways jitter.
                float p = t / ShakeSeconds;
                angle = 16f * Mathf.Sin(t * 70f) * (1f - .3f * p);
                offset.x = 2f * Mathf.Sin(t * 95f);
                scale = 1f + .06f * p;
            }
            else
            {
                // Open: the shackle springs, the lock lifts and fades while the shards fly out.
                q = Mathf.Clamp01((t - ShakeSeconds) / BreakSeconds);
                glyph = Glyph.LockOpen;
                offset.y = 22f * Kit.EaseOut(q);
                scale = 1.1f + .25f * q;
                angle = -12f * q;
                alpha *= 1f - q * q;
            }
        }
        lockIcon.Kind = glyph;
        lockRoot.anchoredPosition = at;
        lockIcon.rectTransform.anchoredPosition = offset;
        lockIcon.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
        lockIcon.rectTransform.localScale = Vector3.one * scale;
        lockIcon.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, alpha);
        for (int k = 0; k < shards.Length; k++)
        {
            var shard = shards[k];
            bool flying = q >= 0f && q < 1f;
            if (shard.enabled != flying) shard.enabled = flying;
            if (!flying) continue;
            float direction = (k * 45f + 22.5f + 14f * Mathf.Sin(k * 2.3f)) * Mathf.Deg2Rad;
            float reach = (18f + (40f + 12f * Mathf.Sin(k * 1.7f)) * Kit.EaseOut(q));
            var r = shard.rectTransform;
            r.anchoredPosition = offset + new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * reach;
            r.localEulerAngles = new Vector3(0, 0, 45f + 220f * q * (k % 2 == 0 ? 1f : -1f));
            r.localScale = Vector3.one * (1f - .6f * q);
            shard.color = new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, (1f - q) * showcaseVisibility);
        }
    }
}
