using System;
using UnityEngine;
using Object = UnityEngine.Object;

// IMGUI keeps the dummy's controls available while the game's EventSystem is suspended.
internal sealed class DummyAdView : IDisposable
{
    private static readonly int Progress = Shader.PropertyToID("_Progress");
    private readonly Material ring;
    private readonly GUIStyle caption, dial, action;
    private readonly Font gameFont;
    private static Font japaneseFont, chineseFont;
    private string language;

    public DummyAdView(Font font)
    {
        var shader = Resources.Load<Shader>("CursorDash/AdCountdown");
        if (shader != null) ring = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        gameFont = font;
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
            PickLanguage();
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
                L("테스트 광고", "Test ad", "テスト広告", "测试广告") + " / " + network, caption);
            var creative = new Rect(safe.x + safe.width * .14f, safe.y + safe.height * .32f, safe.width * .72f, safe.height * .36f);
            if (artwork != null) GUI.DrawTexture(creative, artwork, ScaleMode.ScaleToFit);
            else GUI.Label(creative, rewarded ? L("보상형 광고", "Rewarded ad", "リワード広告", "激励广告") : L("전면 광고", "Interstitial ad", "インタースティシャル広告", "插屏广告"), dial);

            if (ring != null && Event.current.type == EventType.Repaint)
            {
                ring.SetFloat(Progress, duration > 0 ? Mathf.Clamp01((float)(1 - left / duration)) : 1);
                Graphics.DrawTexture(clock, Texture2D.whiteTexture, ring);
            }
            GUI.Label(clock, ready ? "×" : Math.Ceiling(left).ToString(System.Globalization.CultureInfo.InvariantCulture), dial);

            if (ready)
            {
                GUI.Label(new Rect(finish.x, finish.y, labelWidth, hit), rewarded ? L("점수 받기", "Claim reward", "報酬を受け取る", "领取奖励") : L("닫기", "Close", "閉じる", "关闭"), action);
                return GUI.Button(finish, GUIContent.none, GUIStyle.none);
            }
            if (!rewarded) return false;
            float cancelWidth = Mathf.Min(hit * 3.8f, safe.width - 2 * inset);
            var cancel = new Rect(safe.center.x - cancelWidth * .5f, safe.yMax - inset - hit, cancelWidth, hit);
            return GUI.Button(cancel, L("보상 없이 닫기", "Close without reward", "報酬なしで閉じる", "不领奖励直接关闭"), action);
        }
        finally
        {
            GUI.color = color;
            GUI.depth = depth;
        }
    }

    // IMGUI needs a legacy Font: Japanese/Chinese use small bundled Sarasa subsets of exactly these labels.
    // Without them the dummy falls back to English rather than drawing empty boxes.
    private void PickLanguage()
    {
        language = CursorDashTuning.MenuLanguage;
        Font font = gameFont;
        if (language == "ja") font = japaneseFont != null ? japaneseFont : japaneseFont = Resources.Load<Font>("CursorDash/Fonts/Sarasa UI J Ad");
        else if (language == "zh-Hans") font = chineseFont != null ? chineseFont : chineseFont = Resources.Load<Font>("CursorDash/Fonts/Sarasa UI SC Ad");
        if (font == null) { font = gameFont; language = "en"; }
        caption.font = dial.font = action.font = font;
    }

    private string L(string ko, string en, string ja, string zh) =>
        language == "en" ? en : language == "ja" ? ja : language == "zh-Hans" ? zh : ko;

    public void Dispose()
    {
        if (ring == null) return;
        if (Application.isPlaying) Object.Destroy(ring);
        else Object.DestroyImmediate(ring);
    }
}
