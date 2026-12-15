using System.Collections.Generic;
using UnityEngine;

public enum SoundCue { NodeBreak, LaserFire, Defend, Danger, Overheat, NexusHit, Death, Tap, Back, Start, Achieve, Fail, ChargeLock1, ChargeLock2, ChargeMorph, FlameTick, FlameTickHi, FeverIn, FeverOut }

/// <summary>
/// Runtime sound layer added next to SoundManager: a voice pool for event cues, four looping music tracks chosen
/// from the round state (main, cyberpunk, fever, flame) and volume ducking on heavy hits. Clips live in
/// Resources/CursorDash/Audio. WebGL has no audio filters, so ducking is volume only.
/// </summary>
public sealed class CursorDashAudio : MonoBehaviour
{
    public enum Music { None, Menu, Cyber, Fever, Flame }
    private const string Root = "CursorDash/Audio/";
    private const int VoiceCount = 14;
    private struct CueInfo
    {
        public string[] clips; public float gain, gap, duck; public int maxVoices;
        public CueInfo(float gain, int maxVoices, float gap, float duck, params string[] clips) { this.clips = clips; this.gain = gain; this.maxVoices = maxVoices; this.gap = gap; this.duck = duck; }
    }
    private static readonly CueInfo[] Cues =
    {
        new CueInfo(.80f, 4, .03f, 1, "node_break_1", "node_break_2", "node_break_3", "node_break_4"),
        new CueInfo(.80f, 3, .04f, .55f, "laser_fire"),
        new CueInfo(.85f, 3, .04f, .8f, "defend"),
        new CueInfo(.60f, 1, .30f, 1, "danger"),
        new CueInfo(.90f, 2, .10f, .45f, "overheat"),
        new CueInfo(1f, 2, .08f, .3f, "nexus_hit"),
        new CueInfo(1f, 1, 2.5f, .2f, "death"), // one per round: a Flame death and the final commit do not stack
        new CueInfo(.55f, 2, .04f, 1, "tap"),
        new CueInfo(.55f, 2, .04f, 1, "back"),
        new CueInfo(.70f, 1, .20f, 1, "start"),
        new CueInfo(.85f, 1, .20f, .5f, "achieve"),
        new CueInfo(.70f, 1, .20f, 1, "fail"),
        new CueInfo(.55f, 2, .03f, 1, "charge_lock_1"),
        new CueInfo(.60f, 2, .03f, 1, "charge_lock_2"),
        new CueInfo(.60f, 2, .03f, 1, "charge_morph_s", "charge_morph_m", "charge_morph_l"),
        new CueInfo(.60f, 1, .10f, 1, "flame_tick"),
        new CueInfo(.80f, 1, .10f, 1, "flame_tick_hi"),
        new CueInfo(.85f, 1, .30f, .35f, "fever_in"),
        new CueInfo(.75f, 1, .30f, 1, "fever_out"),
    };
    private static readonly string[] MusicClips = { null, "menu", "cyber", "fever", "flame" };
    private static readonly float[] MusicGain = { 0, .55f, .62f, .62f, .66f };
    private static CursorDashAudio instance;

    private SoundManager owner;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private readonly int[] voiceCue = new int[VoiceCount];
    private readonly float[] lastPlayed = new float[Cues.Length];
    private readonly AudioSource[] music = new AudioSource[2];
    private readonly float[] musicFade = new float[2];
    private readonly Music[] musicTrack = new Music[2];
    private int active;
    private Music current = Music.None;
    private float duck = 1, duckHoldUntil;
    private FeverState.Phase lastFeverPhase = FeverState.Phase.Normal;

    private static readonly int[] playCount = new int[Cues.Length];
    /// <summary>How many times a cue actually started this session (for play checks).</summary>
    public static int PlayCount(SoundCue cue) => playCount[(int)cue];
    public static bool Ready => instance != null;
    public static AudioSource MusicSource => instance == null ? null : instance.music[instance.active];
    public static Music Current => instance == null ? Music.None : instance.current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; System.Array.Clear(playCount, 0, playCount.Length); }

    public static void Attach(SoundManager owner)
    {
        if (instance != null || owner == null) return;
        instance = owner.gameObject.AddComponent<CursorDashAudio>();
        instance.owner = owner;
    }

    private void Awake()
    {
        for (int i = 0; i < VoiceCount; i++) { voices[i] = NewSource("Voice " + i, false); voiceCue[i] = -1; }
        for (int i = 0; i < 2; i++) music[i] = NewSource("Music " + i, true);
        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -10;
    }

    private AudioSource NewSource(string name, bool loop)
    {
        var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0; source.priority = loop ? 0 : 64;
        return source;
    }

    private AudioClip Clip(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (!clips.TryGetValue(name, out var clip)) { clip = Resources.Load<AudioClip>(Root + name); clips[name] = clip; }
        return clip;
    }

    /// <summary>Consecutive circle kills climb four pitch steps toward the fever entry (two kills per step).</summary>
    public static int StreakStep(int streak) => Mathf.Clamp((Mathf.Max(1, streak) - 1) / 2, 0, 3);

    public static void Play(SoundCue cue, float volume = 1, float pitch = 1, int variant = 0)
    {
        if (instance != null) instance.PlayCue((int)cue, volume, pitch, variant);
    }

    private void PlayCue(int cue, float volume, float pitch, int variant)
    {
        var info = Cues[cue];
        float now = Time.unscaledTime;
        if (now - lastPlayed[cue] < info.gap) return;
        var clip = Clip("SFX/" + info.clips[Mathf.Clamp(variant, 0, info.clips.Length - 1)]);
        if (clip == null) return;
        int playing = 0, slot = -1, oldestSameCue = -1;
        for (int i = 0; i < VoiceCount; i++)
        {
            var v = voices[i];
            if (!v.isPlaying) { if (slot < 0) slot = i; continue; }
            if (voiceCue[i] != cue) continue;
            playing++;
            if (oldestSameCue < 0 || v.time > voices[oldestSameCue].time) oldestSameCue = i;
        }
        if (playing >= info.maxVoices) slot = oldestSameCue;
        if (slot < 0) slot = OldestVoice();
        var source = voices[slot];
        lastPlayed[cue] = now;
        source.Stop(); source.clip = clip; source.pitch = Mathf.Clamp(pitch, .25f, 3f);
        source.volume = Mathf.Clamp01(volume) * info.gain * (owner != null ? owner.SfxGain : .5f);
        voiceCue[slot] = cue; source.Play(); playCount[cue]++;
        if (info.duck < 1) Duck(info.duck, clip.length * .35f);
    }

    private int OldestVoice()
    {
        int best = 0; float t = -1;
        for (int i = 0; i < VoiceCount; i++) if (voices[i].time > t) { t = voices[i].time; best = i; }
        return best;
    }

    /// <summary>Pull the music down to <paramref name="amount"/> for a moment, then let it swell back.</summary>
    public static void Duck(float amount, float hold) { if (instance != null) instance.DuckCore(amount, hold); }
    private void DuckCore(float amount, float hold)
    {
        duck = Mathf.Min(duck, Mathf.Clamp01(amount));
        duckHoldUntil = Mathf.Max(duckHoldUntil, Time.unscaledTime + Mathf.Clamp(hold, .05f, .5f));
    }

    private Music Desired()
    {
        var stage = StageManager.instance;
        if (stage == null) return Music.Menu;
        switch (stage.State)
        {
            case StageManager.RoundState.Main:
            case StageManager.RoundState.Returning:
                return Music.Menu;
            case StageManager.RoundState.Ended:
                return current == Music.None ? Music.Menu : current;
        }
        var fever = stage.Fever;
        var flame = fever != null ? fever.Flame : null;
        if (flame != null && (flame.Current == CursorDashFlameCombat.State.Grace || flame.Current == CursorDashFlameCombat.State.Running || flame.Current == CursorDashFlameCombat.State.Dying))
            return Music.Flame;
        var phase = fever != null && fever.Model != null ? fever.Model.Current : FeverState.Phase.Normal;
        return phase == FeverState.Phase.Entering || phase == FeverState.Phase.Fever ? Music.Fever : Music.Cyber;
    }

    private void Switch(Music target)
    {
        current = target;
        if (target == Music.None) return;
        var clip = Clip("BGM/" + MusicClips[(int)target]);
        if (clip == null) return;
        int next = 1 - active;
        var source = music[next];
        if (owner != null) owner.InitialSoundPitch(source); // drop a death pitch-pull still running on this source
        source.Stop(); source.clip = clip; source.pitch = 1; source.time = 0; source.volume = 0; source.Play();
        musicFade[next] = 0; musicTrack[next] = target; active = next;
    }

    private void Update()
    {
        var stage = StageManager.instance;
        var fever = stage != null ? stage.Fever : null;
        var phase = fever != null && fever.Model != null ? fever.Model.Current : FeverState.Phase.Normal;
        if (lastFeverPhase == FeverState.Phase.Fever && phase == FeverState.Phase.Exiting && stage != null && !stage.IsDeath) Play(SoundCue.FeverOut);
        lastFeverPhase = phase;

        var wanted = Desired();
        if (wanted != current) Switch(wanted);

        float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
        if (Time.unscaledTime >= duckHoldUntil) duck = Mathf.MoveTowards(duck, 1, dt / .45f);
        float intro = current == Music.Menu ? CursorDashAppIntro.Light : 1;
        float bgm = owner != null ? owner.BgmGain : .5f;
        for (int i = 0; i < 2; i++)
        {
            var source = music[i];
            bool on = i == active && current != Music.None;
            // Fever snaps in; leaving it (or anything else) blends over a bit more time.
            float seconds = on ? (musicTrack[i] == Music.Fever ? .25f : .8f) : (musicTrack[i] == Music.Fever ? .5f : .9f);
            musicFade[i] = Mathf.MoveTowards(musicFade[i], on ? 1 : 0, dt / seconds);
            source.volume = bgm * MusicGain[(int)musicTrack[i]] * musicFade[i] * duck * intro;
            if (!on && musicFade[i] <= 0 && source.isPlaying) source.Stop();
        }
    }

    private void OnDestroy() { if (instance == this) instance = null; }
}
