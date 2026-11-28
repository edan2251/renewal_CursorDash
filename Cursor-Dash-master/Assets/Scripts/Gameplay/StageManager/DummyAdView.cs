using System;
using UnityEngine;
using Object = UnityEngine.Object;

// IMGUI keeps the dummy's controls available while the game's EventSystem is suspended.
internal sealed class DummyAdView : IDisposable
{
    private static readonly int Progress = Shader.PropertyToID("_Progress");
    private readonly Material ring;
    private readonly GUIStyle caption, dial, action;

    public DummyAdView(Font font)
    {
        var shader = Resources.Load<Shader>("CursorDash/AdCountdown");
        if (shader != null) ring = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        caption = new GUIStyle { font = font, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        caption.normal.textColor = new Color(.78f, .82f, .84f);
        dial = new GUIStyle(caption) { alignment = TextAnchor.MiddleCenter };
        dial.normal.textColor = Color.white;
        action = new GUIStyle(dial);
    }

    internal static Rect ClockBounds(Rect safe, float pixelsPerUnit)
    {
        float side = Mathf.Min(safe.width, safe.height);
        float inset = Mathf.Min(side * .1f, Mathf.Clamp(side * .035f, 10 * pixelsPerUnit, 32 * pixelsPerUnit));
        float hit = Mathf.Min(side - 2 * inset, Mathf.Clamp(side * .078f, 48 * pixelsPerUnit, 84 * pixelsPerUnit));
        return new Rect(safe.xMax - inset - hit, safe.yMin + inset, hit, hit);
    }

    public bool Draw(Rect viewport, Rect safe, Texture artwork, string network, bool rewarded, double duration, double left)
    {
        var color = GUI.color;
        int depth = GUI.depth;
        try
        {
            GUI.depth = -1000;
            GUI.color = new Color(.026f, .041f, .058f);
            GUI.DrawTexture(viewport, Texture2D.whiteTexture);
            GUI.color = Color.white;
            // Some mobile browsers report desktop DPI while rendering at the phone's full pixel width.
            float density = Screen.dpi / 160f;
            if (Input.touchSupported) density = Mathf.Max(density, Mathf.Min(safe.width, safe.height) / 420f);
            var clock = ClockBounds(safe, Mathf.Clamp(density, 1, 4));
            float hit = clock.width, inset = safe.xMax - clock.xMax;
            if (hit <= 0) return false;
            caption.fontSize = Mathf.RoundToInt(hit * .29f);
            action.fontSize = Mathf.RoundToInt(hit * .32f);
            dial.fontSize = Mathf.RoundToInt(hit * (left > 0 ? .4f : .62f));

            bool ready = left <= 0;
            float labelWidth = Mathf.Min(hit * 2.1f, safe.width * .27f);
            var finish = Rect.MinMaxRect(clock.xMin - labelWidth, clock.yMin, clock.xMax, clock.yMax);
            float headerEnd = (ready ? finish.xMin : clock.xMin) - inset;
            GUI.Label(new Rect(safe.xMin + inset, clock.y, Mathf.Max(0, headerEnd - safe.xMin - inset), hit),
                "테스트 광고 · " + network, caption);
            var creative = new Rect(safe.x + safe.width * .14f, safe.y + safe.height * .32f, safe.width * .72f, safe.height * .36f);
            if (artwork != null) GUI.DrawTexture(creative, artwork, ScaleMode.ScaleToFit);
            else GUI.Label(creative, rewarded ? "보상형 광고" : "전면 광고", dial);

            if (ring != null && Event.current.type == EventType.Repaint)
            {
                ring.SetFloat(Progress, duration > 0 ? Mathf.Clamp01((float)(1 - left / duration)) : 1);
                Graphics.DrawTexture(clock, Texture2D.whiteTexture, ring);
            }
            GUI.Label(clock, ready ? "×" : Math.Ceiling(left).ToString(System.Globalization.CultureInfo.InvariantCulture), dial);

            if (ready)
            {
                GUI.Label(new Rect(finish.x, finish.y, labelWidth, hit), rewarded ? "점수 받기" : "닫기", action);
                return GUI.Button(finish, GUIContent.none, GUIStyle.none);
            }
            if (!rewarded) return false;
            float cancelWidth = Mathf.Min(hit * 3.8f, safe.width - 2 * inset);
            var cancel = new Rect(safe.center.x - cancelWidth * .5f, safe.yMax - inset - hit, cancelWidth, hit);
            return GUI.Button(cancel, "보상 없이 닫기", action);
        }
        finally
        {
            GUI.color = color;
            GUI.depth = depth;
        }
    }

    public void Dispose()
    {
        if (ring == null) return;
        if (Application.isPlaying) Object.Destroy(ring);
        else Object.DestroyImmediate(ring);
    }
}
