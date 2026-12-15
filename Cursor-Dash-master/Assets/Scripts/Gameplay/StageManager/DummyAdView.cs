using System;
using UnityEngine;
using Object = UnityEngine.Object;

// IMGUI keeps the dummy's controls available while the game's EventSystem is suspended.
// The creative is a KnockBox house ad: the interstitial shows the store thumbnail, the rewarded ad
// a reel of gameplay clips under the logo; both carry "View on STOVE" and "Watch trailer" right below.
internal sealed class DummyAdView : IDisposable
{
    internal const string StoreUrl = "https://store.onstove.com/ko/games/106761";
    internal const string TrailerUrl = "https://edan2251.github.io/KnockBox_Page/media/trailer.mp4";
    private static readonly int Progress = Shader.PropertyToID("_Progress");
    private static readonly Color Ground = new Color(.026f, .041f, .058f), Gold = new Color(1, .831f, .4f), Ink = new Color(.043f, .051f, .071f);
    private readonly Material ring;
    private readonly GUIStyle caption, dial, action, button;
    private readonly Font gameFont, boldFont;
    private readonly Texture2D thumbnail, logo, scrim, play;
    private static Font japaneseFont, chineseFont;
    private string language;

    /// <summary>The link the player pressed this frame, if any.</summary>
    public string PressedLink { get; private set; }

    public DummyAdView(Font font, Texture2D fallbackArtwork)
    {
        var shader = Resources.Load<Shader>("CursorDash/AdCountdown");
        if (shader != null) ring = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        gameFont = font;
        boldFont = Resources.Load<Font>("CursorDash/Fonts/esamanru Bold");
        if (boldFont == null) boldFont = font;
        thumbnail = Resources.Load<Texture2D>("CursorDash/Ads/KnockBoxThumbnail");
        if (thumbnail == null) thumbnail = fallbackArtwork;
        logo = Resources.Load<Texture2D>("CursorDash/Ads/KnockBoxLogo");
        scrim = Gradient();
        play = Triangle();
        caption = new GUIStyle { font = font, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        caption.normal.textColor = new Color(.78f, .82f, .84f);
        dial = new GUIStyle(caption) { alignment = TextAnchor.MiddleCenter };
        dial.normal.textColor = Color.white;
        action = new GUIStyle(dial);
        button = new GUIStyle(dial) { font = boldFont };
    }

    internal static Rect ClockBounds(Rect safe, float pixelsPerUnit)
    {
        float side = Mathf.Min(safe.width, safe.height);
        float inset = Mathf.Min(side * .1f, Mathf.Clamp(side * .035f, 10 * pixelsPerUnit, 32 * pixelsPerUnit));
        float hit = Mathf.Min(side - 2 * inset, Mathf.Clamp(side * .078f, 48 * pixelsPerUnit, 84 * pixelsPerUnit));
        return new Rect(safe.xMax - inset - hit, safe.yMin + inset, hit, hit);
    }

    /// <summary>The ad's column (the 390-wide phone layout of the approved mockup), centered in the safe area.</summary>
    internal static float ColumnWidth(Rect safe) => Mathf.Min(safe.width, safe.height * 390f / 844f);

    public bool Draw(Rect viewport, Rect safe, KnockBoxAdReel reel, string network, bool rewarded, double duration, double left)
    {
        PressedLink = null;
        var color = GUI.color;
        int depth = GUI.depth;
        try
        {
            GUI.depth = -1000;
            PickLanguage();
            GUI.color = Ground;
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

            float u = ColumnWidth(safe) / 390f, cx = safe.center.x;
            float top = clock.yMax + inset;
            Rect cancel = default;
            float bottom = safe.yMax;
            if (rewarded)
            {
                float cancelWidth = Mathf.Min(hit * 3.8f, safe.width - 2 * inset);
                cancel = new Rect(cx - cancelWidth * .5f, safe.yMax - 22 * u - Mathf.Max(48 * u, hit), cancelWidth, Mathf.Max(48 * u, hit));
                bottom = cancel.yMin;
            }
            else bottom -= 40 * u;

            if (rewarded)
            {
                // Video 390x340 across the column, logo over its top, buttons 12 below.
                float w = 390 * u, h = 340 * u, group = h + 12 * u + 56 * u;
                var video = new Rect(cx - w * .5f, Mathf.Max(top, (top + bottom - group) * .5f), w, h);
                GUI.color = Color.black; GUI.DrawTexture(video, Texture2D.whiteTexture); GUI.color = Color.white;
                if (reel == null || !reel.Draw(video) && reel.Unavailable)
                    if (thumbnail != null) GUI.DrawTexture(video, thumbnail, ScaleMode.ScaleAndCrop);
                GUI.DrawTexture(new Rect(video.x, video.y, w, 96 * u), scrim);
                if (logo != null)
                {
                    float lw = 188 * u, lh = lw * logo.height / logo.width;
                    GUI.DrawTexture(new Rect(cx - lw * .5f, video.y + 18 * u, lw, lh), logo);
                }
                Links(new Rect(video.x + 16 * u, video.yMax + 12 * u, w - 32 * u, 56 * u), u);
            }
            else
            {
                // The store thumbnail with the two buttons 12 below it, one group in the middle.
                float side = 342 * u, group = side + 12 * u + 56 * u;
                var art = new Rect(cx - side * .5f, Mathf.Max(top, (top + bottom - group) * .5f), side, side);
                if (thumbnail != null) GUI.DrawTexture(art, thumbnail, ScaleMode.ScaleToFit);
                Links(new Rect(art.x, art.yMax + 12 * u, side, 56 * u), u);
            }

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
            return GUI.Button(cancel, L("보상 없이 닫기", "Close without reward", "報酬なしで閉じる", "不领奖励直接关闭"), action);
        }
        finally
        {
            GUI.color = color;
            GUI.depth = depth;
        }
    }

    // Two equal buttons with a 10 gap: gold "View on STOVE" (black frame and drop) and an outlined "Watch trailer".
    private void Links(Rect area, float u)
    {
        float gap = 10 * u, w = (area.width - gap) * .5f;
        var store = new Rect(area.x, area.y, w, area.height);
        var trailer = new Rect(area.x + w + gap, area.y, w, area.height);
        // Japanese/Chinese ad fonts hold only the original labels, so these two stay in English there.
        bool latin = language == "ja" || language == "zh-Hans" || language == "en";
        button.fontSize = Mathf.RoundToInt(17 * u);

        Fill(new Rect(store.x, store.y + 4 * u, store.width, store.height), Color.black);
        Fill(store, Color.black);
        float b = Mathf.Max(1, 3 * u);
        Fill(new Rect(store.x + b, store.y + b, store.width - 2 * b, store.height - 2 * b), Gold);
        button.normal.textColor = Ink;
        GUI.Label(store, latin ? "View on STOVE" : "STOVE에서 보기", button);

        float o = Mathf.Max(1, 2 * u);
        Fill(new Rect(trailer.x, trailer.y, trailer.width, o), Color.white);
        Fill(new Rect(trailer.x, trailer.yMax - o, trailer.width, o), Color.white);
        Fill(new Rect(trailer.x, trailer.y, o, trailer.height), Color.white);
        Fill(new Rect(trailer.xMax - o, trailer.y, o, trailer.height), Color.white);
        string label = latin ? "Watch trailer" : "트레일러 보기";
        button.normal.textColor = Color.white;
        float text = button.CalcSize(new GUIContent(label)).x, icon = 14 * u, space = 8 * u;
        float start = trailer.center.x - (icon + space + text) * .5f;
        GUI.DrawTexture(new Rect(start, trailer.center.y - icon * .5f, icon, icon), play);
        GUI.Label(new Rect(start + icon + space, trailer.y, text + 2, trailer.height), label, button);

        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            if (store.Contains(e.mousePosition)) { PressedLink = StoreUrl; e.Use(); }
            else if (trailer.Contains(e.mousePosition)) { PressedLink = TrailerUrl; e.Use(); }
        }
    }

    private static void Fill(Rect r, Color c)
    {
        var keep = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * keep.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = keep;
    }

    // Legibility shade under the logo: the background color, 85% at the top fading to clear.
    private static Texture2D Gradient()
    {
        var t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < 32; y++) t.SetPixel(0, y, new Color(Ground.r, Ground.g, Ground.b, .85f * (y / 31f)));
        t.Apply(false, true);
        return t;
    }

    private static Texture2D Triangle()
    {
        const int n = 32;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Right-pointing triangle from (7,4)-(7,28) to (28,16) in the 32 grid, with a soft one-pixel edge.
                float px = x + .5f, py = y + .5f;
                float half = 12 * (1 - (px - 7) / 21f);
                float d = Mathf.Min(px - 7, half - Mathf.Abs(py - 16));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(d + .5f)));
            }
        t.Apply(false, true);
        return t;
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
        Destroy(ring); Destroy(scrim); Destroy(play);
    }

    private static void Destroy(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }
}
