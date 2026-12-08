using System;
using System.Collections;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class CursorDashGuestSession
{
    internal string AdOwner => SignedIn ? Prefix + uid : null;
    private string adOutboxKey;
    private JObject pendingAds;
    private bool sendingAds;
    private double nextAdAttempt;
    private int adFailures;

    private void LoadAdOutbox()
    {
        string key = Prefix + "adOutbox." + uid;
        if (adOutboxKey == key) return;
        adOutboxKey = key;
        pendingAds = Parse(PlayerPrefs.GetString(key, "")) ?? new JObject();
        nextAdAttempt = 0;
        adFailures = 0;
    }

    private void ResetAdOutbox()
    {
        adOutboxKey = null;
        pendingAds = null;
        sendingAds = false;
        nextAdAttempt = 0;
        adFailures = 0;
    }

    internal void RecordAd(CursorDashAdKind kind)
    {
        if (!SignedIn) return;
        LoadAdOutbox();
        pendingAds[Guid.NewGuid().ToString("N")] = kind == CursorDashAdKind.Interstitial ? "interstitial" : "rewarded";
        SaveAdOutbox();
    }

    private void SaveAdOutbox()
    {
        try
        {
            if (pendingAds.Count == 0) PlayerPrefs.DeleteKey(adOutboxKey);
            else PlayerPrefs.SetString(adOutboxKey, pendingAds.ToString(Formatting.None));
            PlayerPrefs.Save();
        }
        catch (PlayerPrefsException) { Debug.LogWarning("CursorDash 광고 통계 전송을 이번 실행에서 재시도합니다."); }
    }

    // Stats use their own queue. A pending or denied statistics write must not hold up a leaderboard read.
    private void Update()
    {
        TickDeviceShop();
        TickWallet();
        double now = Time.realtimeSinceStartupAsDouble;
        if (!SignedIn || SigningIn || sendingAds || pendingAds == null || pendingAds.Count == 0 || now < nextAdAttempt) return;
        if (now >= expiresAt)
        {
            if (!syncing) RequestSync();
            nextAdAttempt = now + 15;
            return;
        }
        StartCoroutine(SendNextAd());
    }

    private IEnumerator SendNextAd()
    {
        sendingAds = true;
        var outbox = pendingAds;
        var item = outbox.Properties().First();
        string id = item.Name, kind = (string)item.Value;
        string path = database + "/adstats/" + Uri.EscapeDataString(uid);
        string auth = ".json?auth=" + Uri.EscapeDataString(idToken);
        var body = new JObject {
            [kind] = new JObject { [".sv"] = new JObject { ["increment"] = 1 } },
            ["events/" + id] = kind,
            ["lastEvent"] = id
        };
        bool acknowledged;
        using (var patch = Request("PATCH", path + auth, body.ToString(Formatting.None), "application/json"))
        {
            yield return Send(patch);
            acknowledged = patch.result == UnityWebRequest.Result.Success;
        }
        if (outbox != pendingAds || !SignedIn) yield break;
        if (!acknowledged)
        {
            // A successful write can lose its response. Only its original receipt may clear this entry.
            using (var receipt = UnityWebRequest.Get(path + "/events/" + id + auth))
            {
                yield return Send(receipt);
                acknowledged = receipt.result == UnityWebRequest.Result.Success &&
                    receipt.downloadHandler.text.Trim() == JsonConvert.ToString(kind);
            }
        }
        if (outbox != pendingAds || !SignedIn) yield break;
        if (acknowledged)
        {
            item.Remove();
            SaveAdOutbox();
            adFailures = 0;
        }
        else
        {
            adFailures = Math.Min(adFailures + 1, 5);
            nextAdAttempt = Time.realtimeSinceStartupAsDouble + 10 * (1 << adFailures);
        }
        sendingAds = false;
    }
}
