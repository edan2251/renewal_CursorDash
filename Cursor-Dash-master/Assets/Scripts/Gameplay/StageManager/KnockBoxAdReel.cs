using System;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

/// <summary>
/// KnockBox gameplay clips for the rewarded test ad: one clip plays, the next waits prepared on a second player,
/// and every <see cref="ClipSeconds"/> the next one fades in over the current one. Clips are streamed from
/// StreamingAssets/CursorDash/Ads (WebGL plays video only from a URL). Each ad starts one clip later.
/// </summary>
internal sealed class KnockBoxAdReel : IDisposable
{
    internal const float ClipSeconds = 2.5f, FadeSeconds = .7f;
    private static readonly string[] Clips = { "hero", "grab", "sweep", "meteor", "arena", "blink", "rematch", "results" };
    private static int nextStart;

    private readonly VideoPlayer[] players = new VideoPlayer[2];
    private readonly RenderTexture[] targets = new RenderTexture[2];
    private readonly bool[] shown = new bool[2], failed = new bool[2];
    private readonly GameObject host;
    private int current, clip, failures;
    private float age, fade = 1;
    private bool running, fading;

    public KnockBoxAdReel(Transform parent)
    {
        host = new GameObject("KnockBox ad reel") { hideFlags = HideFlags.HideAndDontSave };
        host.transform.SetParent(parent, false);
        for (int i = 0; i < 2; i++)
        {
            targets[i] = new RenderTexture(832, 720, 0, RenderTextureFormat.ARGB32) { name = "KnockBox ad clip " + i, hideFlags = HideFlags.HideAndDontSave };
            var p = host.AddComponent<VideoPlayer>();
            p.playOnAwake = false; p.isLooping = true; p.skipOnDrop = true; p.waitForFirstFrame = true;
            p.source = VideoSource.Url; p.audioOutputMode = VideoAudioOutputMode.None;
            p.renderMode = VideoRenderMode.RenderTexture; p.targetTexture = targets[i];
            p.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            int slot = i;
            p.frameReady += (source, __) => { shown[slot] = true; source.sendFrameReadyEvents = false; }; // Only the first frame matters.
            p.errorReceived += (_, message) => { failed[slot] = true; failures++; Debug.LogWarning("KnockBox ad clip failed: " + message); };
            players[i] = p;
        }
    }

    /// <summary>All clips failed to load: draw the still artwork instead.</summary>
    public bool Unavailable => failures >= Clips.Length;

    public void Begin()
    {
        Stop();
        clip = nextStart; nextStart = (nextStart + 1) % Clips.Length;
        current = 0; age = 0; fade = 1; fading = false; running = true; failures = 0;
        Load(0, clip, true);
        Load(1, (clip + 1) % Clips.Length, false);
    }

    public void Stop()
    {
        running = false;
        foreach (var p in players) if (p != null) p.Stop();
        shown[0] = shown[1] = false;
    }

    private static string Url(int index) => Application.streamingAssetsPath.TrimEnd('/') + "/CursorDash/Ads/knockbox_" + Clips[index] + ".mp4";

    private void Load(int slot, int index, bool play)
    {
        var p = players[slot];
        shown[slot] = failed[slot] = false;
        p.Stop(); p.url = Url(index); p.sendFrameReadyEvents = true;
        if (play) p.Play(); else p.Prepare();
    }

    /// <summary>Advance with visible (unpaused, focused) time only.</summary>
    public void Advance(float step, bool visible)
    {
        if (!running) return;
        foreach (var p in players) if (p.isPlaying && !visible) p.Pause();
        if (!visible) return;
        var now = players[current];
        if (!now.isPlaying && (now.isPrepared || shown[current])) now.Play();
        age += step;
        if (fading)
        {
            fade = Mathf.Min(1, fade + step / FadeSeconds);
            if (fade >= 1)
            {
                fading = false;
                Load(1 - current, (clip + 1) % Clips.Length, false); // The outgoing player now waits on the clip after this one.
            }
            return;
        }
        int next = 1 - current;
        bool nextReady = players[next].isPrepared && !failed[next];
        if (failed[current] && nextReady) age = ClipSeconds; // Skip a clip that could not load.
        if (age < ClipSeconds || !nextReady) return;
        players[next].time = 0; players[next].Play();
        current = next; clip = (clip + 1) % Clips.Length; age = 0; fade = 0; fading = true;
    }

    /// <summary>Draws the outgoing clip fully, then the current one fading in over it (cover-fit into the rect).</summary>
    public bool Draw(Rect rect)
    {
        bool any = false;
        var color = GUI.color;
        if (fading && shown[1 - current]) { GUI.DrawTexture(rect, targets[1 - current], ScaleMode.ScaleAndCrop); any = true; }
        if (shown[current])
        {
            GUI.color = new Color(color.r, color.g, color.b, color.a * (fading ? Mathf.SmoothStep(0, 1, fade) : 1));
            GUI.DrawTexture(rect, targets[current], ScaleMode.ScaleAndCrop);
            any = true;
        }
        GUI.color = color;
        return any;
    }

    public void Dispose()
    {
        Stop();
        foreach (var t in targets) if (t != null) { t.Release(); Destroy(t); }
        Destroy(host);
    }

    private static void Destroy(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
    }
}
