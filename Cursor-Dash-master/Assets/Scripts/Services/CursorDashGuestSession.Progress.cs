using System;
using System.Collections;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

// Each bit represents a reached checkpoint. Combining two devices can only advance it.
public readonly struct CursorDashTutorialProgress
{
    private static readonly string[] Keys = { "circle1", "circle2", "hex1", "hex2", "tutorial", "fever" };
    internal readonly int Bits;
    internal CursorDashTutorialProgress(int bits) { Bits = bits & 63; }
    public int CircleWins => (Bits & 2) != 0 ? 2 : Bits & 1;
    public int HexWins => (Bits & 8) != 0 ? 2 : (Bits >> 2) & 1;
    public bool TutorialComplete => (Bits & 16) != 0;
    public bool FeverComplete => (Bits & 32) != 0;
    public static CursorDashTutorialProgress Achieved(int circle, int hex, bool tutorial = false, bool fever = false)
    {
        int circles = circle >= 2 ? 3 : circle == 1 ? 1 : 0;
        int hexes = hex >= 2 ? 12 : hex == 1 ? 4 : 0;
        return new CursorDashTutorialProgress((tutorial ? 31 : circles | hexes) | (fever ? 32 : 0));
    }
    public CursorDashTutorialProgress Merge(CursorDashTutorialProgress other) => new CursorDashTutorialProgress(Bits | other.Bits);

    internal JObject ChangesSince(CursorDashTutorialProgress previous)
    {
        var patch = new JObject();
        int added = Bits & ~previous.Bits;
        for (int i = 0; i < Keys.Length; i++)
            if ((added & (1 << i)) != 0) patch[Keys[i]] = true;
        return patch;
    }
    internal static bool TryRead(string json, out CursorDashTutorialProgress progress)
    {
        progress = default;
        if (json == "null") return true;
        JObject data;
        try { data = JObject.Parse(json); }
        catch (JsonException) { return false; }
        int bits = 0;
        for (int i = 0; i < Keys.Length; i++)
        {
            var entry = data[Keys[i]];
            if (entry == null) continue;
            if (entry.Type != JTokenType.Boolean || !(bool)entry) return false;
            bits |= 1 << i;
        }
        var value = new CursorDashTutorialProgress(bits);
        if (Achieved(value.CircleWins, value.HexWins, value.TutorialComplete, value.FeverComplete).Bits != bits) return false;
        progress = value;
        return true;
    }
}

public sealed partial class CursorDashGuestSession
{
    public CursorDashTutorialProgress GuideProgress { get; private set; }
    public bool GuideSyncFailed { get; private set; }
    private CursorDashTutorialProgress remoteProgress;
    private bool guideRead;
    private string GuideKey => Prefix + "guide." + uid;
    private string ProfileReadyKey => Prefix + "profileReady." + uid;

    private void LoadLocalProgress(bool importGuestGuide)
    {
        if (PlayerPrefs.HasKey(GuideKey))
        {
            GuideProgress = new CursorDashTutorialProgress(PlayerPrefs.GetInt(GuideKey));
            return;
        }
        GuideProgress = importGuestGuide ? CursorDashTutorialProgress.Achieved(0, 0,
            CursorDashStorage.Get(CursorDashTuning.TutorialKey) == "completed",
            CursorDashStorage.Get(CursorDashSession.FeverGuideKey) == "completed") : default;
        if (importGuestGuide) CacheProgress();
    }

    private bool CacheProgress()
    {
        try
        {
            GuideProgress = GuideProgress.Merge(new CursorDashTutorialProgress(PlayerPrefs.GetInt(GuideKey)));
            PlayerPrefs.SetInt(GuideKey, GuideProgress.Bits);
            PlayerPrefs.Save();
            return true;
        }
        catch (PlayerPrefsException) { return false; }
    }

    public bool RememberProgress(CursorDashTutorialProgress achieved)
    {
        if (!SignedIn) return false;
        var merged = GuideProgress.Merge(achieved);
        if (merged.Bits == GuideProgress.Bits) return true;
        GuideProgress = merged;
        bool cached = CacheProgress();
        if (IsGoogle) RequestSync();
        return cached;
    }

    private IEnumerator SyncProgress(bool refresh)
    {
        string url = database + "/progress/" + Uri.EscapeDataString(uid) + ".json?auth=" + Uri.EscapeDataString(idToken);
        GuideSyncFailed = true;
        if (refresh || !guideRead)
        {
            using (var read = UnityWebRequest.Get(url))
            {
                yield return Send(read);
                if (read.result != UnityWebRequest.Result.Success ||
                    !CursorDashTutorialProgress.TryRead(read.downloadHandler.text.Trim(), out var received)) yield break;
                remoteProgress = received;
                guideRead = true;
                GuideProgress = GuideProgress.Merge(received);
                if (!PlayerPrefs.HasKey(GuideKey) || PlayerPrefs.GetInt(GuideKey) != GuideProgress.Bits) CacheProgress();
            }
        }
        var sending = GuideProgress;
        var patch = sending.ChangesSince(remoteProgress);
        if (patch.HasValues)
        {
            using (var write = Request("PATCH", url, patch.ToString(Formatting.None), "application/json"))
            {
                yield return Send(write);
                if (write.result != UnityWebRequest.Result.Success) yield break;
                remoteProgress = remoteProgress.Merge(sending);
            }
        }
        GuideSyncFailed = false;
    }
}
