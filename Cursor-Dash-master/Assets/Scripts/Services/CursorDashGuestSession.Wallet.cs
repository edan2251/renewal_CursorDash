using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

public sealed partial class CursorDashGuestSession
{
    public bool WalletReady { get; private set; }
    public long WalletCoins { get; private set; }
    public bool OwnsNoAds { get; private set; }
    public string LastWalletEvent { get; private set; }
    public bool WalletRetrying { get; private set; }
    public bool WalletAccessDenied { get; private set; }
    public bool CheckingLegacyNoAds { get; private set; }
    private bool readingLegacyReceipts;
    private double nextLegacyAttempt;
    public event Action WalletChanged;
    public string EquippedCursor { get; private set; } = "classic";

    private readonly HashSet<string> unlockedCursors = new HashSet<string>();
    private readonly Dictionary<string, Action<bool>> walletCallbacks = new Dictionary<string, Action<bool>>();
    private List<WalletEntry> walletQueue = new List<WalletEntry>();
    private string walletOwner;
    private bool walletBusy, needsWalletRead;
    private double nextWalletAttempt;
    private Action whenWalletReady;
    private string WalletKey => AdOwner + ".wallet.";

    internal void InitializeWallet(string expectedUid, string currentToken, Action onReady)
    {
        if (!SignedIn || uid != expectedUid || idToken != currentToken) return;
        if (walletOwner == AdOwner)
        {
            if (WalletReady) onReady?.Invoke(); else whenWalletReady += onReady;
            return;
        }
        ResetWallet();
        walletOwner = AdOwner;
        whenWalletReady = onReady;
        try { walletQueue = JsonConvert.DeserializeObject<List<WalletEntry>>(PlayerPrefs.GetString(WalletKey + "queue", "[]")) ?? new List<WalletEntry>(); }
        catch (JsonException) { walletQueue = new List<WalletEntry>(); }
        needsWalletRead = true;
    }

    private void ResetWallet()
    {
        walletOwner = null;
        deviceShop = null;
        WalletAccessDenied = CheckingLegacyNoAds = readingLegacyReceipts = false;
        nextLegacyAttempt = 0;
        walletQueue = new List<WalletEntry>();
        walletCallbacks.Clear();
        whenWalletReady = null;
        unlockedCursors.Clear();
        WalletCoins = 0; OwnsNoAds = WalletReady = WalletRetrying = walletBusy = needsWalletRead = false;
        EquippedCursor = "classic"; LastWalletEvent = null; nextWalletAttempt = 0;
        NotifyWallet();
    }

    private void NotifyWallet() { WalletChanged?.Invoke(); DummyIAP.OnChanged?.Invoke(); }

    public bool HasCursor(string id) => id == "classic" || WalletReady && unlockedCursors.Contains(id);

    public bool EquipCursor(string id)
    {
        if (!HasCursor(id) || DashCursor.Find(id) == null) return false;
        EquippedCursor = id;
        if (WalletReady)
        {
            try { PlayerPrefs.SetString(WalletKey + "selected", id); PlayerPrefs.Save(); }
            catch (PlayerPrefsException) { /* Entitlement is on the server. */ }
        }
        NotifyWallet();
        return true;
    }

    public bool UnlockCursor(DashCursor cursor, Action<bool> done)
    {
        if (!WalletReady || cursor == null || HasCursor(cursor.Id) || WalletCoins < cursor.Price ||
            walletQueue.Any(e => e.kind == "unlock" && e.item == cursor.Id))
        { done?.Invoke(false); return false; }
        return EnqueueWallet(WalletEntry.Unlock(cursor), done);
    }

    internal bool EnqueueWallet(WalletEntry entry, Action<bool> done)
    {
        if (!SignedIn || walletOwner != AdOwner) { done?.Invoke(false); return false; }
        if (walletQueue.Any(e => e.id == entry.id)) return true;
        if (entry.IsPurchase && walletQueue.Any(e => e.IsPurchase && e.item == entry.item))
        { done?.Invoke(false); return false; }
        walletQueue.Add(entry);
        if (!SaveWalletQueue())
        {
            walletQueue.Remove(entry); done?.Invoke(false); return false;
        }
        if (done != null) walletCallbacks[entry.id] = done;
        nextWalletAttempt = 0;
        NotifyWallet();
        return true;
    }

    public bool HasPendingUnlock(string id) => walletQueue.Any(e => e.kind == "unlock" && e.item == id);
    public bool HasPendingProduct(string id) => walletQueue.Any(e => e.IsPurchase && e.item == id);
    public void RetryWallet()
    {
        nextWalletAttempt = nextLegacyAttempt = 0;
        needsWalletRead = true;
    }

    private bool SaveWalletQueue()
    {
        try
        {
            if (walletQueue.Count == 0) PlayerPrefs.DeleteKey(WalletKey + "queue");
            else PlayerPrefs.SetString(WalletKey + "queue", JsonConvert.SerializeObject(walletQueue));
            PlayerPrefs.Save();
            return true;
        }
        catch (PlayerPrefsException) { return false; }
    }

    private void TickWallet()
    {
        if (!SignedIn || SigningIn || walletOwner != AdOwner || walletBusy || Time.unscaledTimeAsDouble < nextWalletAttempt) return;
        if (!needsWalletRead && walletQueue.Count == 0 && !CheckingLegacyNoAds) return;
        if (Time.realtimeSinceStartupAsDouble >= expiresAt)
        {
            if (!syncing) RequestSync();
            nextWalletAttempt = Time.unscaledTimeAsDouble + 2;
            return;
        }
        if (CheckingLegacyNoAds && !readingLegacyReceipts && Time.unscaledTimeAsDouble >= nextLegacyAttempt)
            StartCoroutine(RestoreLegacyNoAds(walletOwner));
        if (needsWalletRead) StartCoroutine(ReadWallet(walletOwner));
        else
        {
            // A delayed purchase must not hold up earned currency or unrelated purchases.
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var entry = walletQueue.Find(e => e.due <= now);
            if (entry != null) StartCoroutine(WriteWallet(walletOwner, entry));
        }
    }

    private string WalletUrl(string path) => database + "/" + path + ".json?auth=" + Uri.EscapeDataString(idToken);

    private void RetryConnection()
    {
        walletBusy = false; WalletRetrying = true;
        nextWalletAttempt = Time.unscaledTimeAsDouble + 5;
        NotifyWallet();
    }

    private IEnumerator ReadWallet(string owner, bool partOfWrite = false)
    {
        walletBusy = true;
        JObject state;
        using (var get = UnityWebRequest.Get(WalletUrl("wallets/" + uid)))
        {
            yield return Send(get);
            if (owner != walletOwner) yield break;
            if (get.result != UnityWebRequest.Result.Success)
            {
                WalletAccessDenied = get.responseCode == 401 || get.responseCode == 403;
                RetryConnection(); yield break;
            }
            WalletAccessDenied = false;
            state = Response(get) ?? new JObject();
        }
        bool noAds = (bool?)state["noAds"] == true;
        bool firstRead = !WalletReady;
        WalletCoins = (long?)state["coins"] ?? 0;
        OwnsNoAds = OwnsNoAds || noAds;
        if (OwnsNoAds) CheckingLegacyNoAds = false;
        else if (firstRead) CheckingLegacyNoAds = true;
        unlockedCursors.Clear();
        if (state["cursors"] is JObject cursors)
            foreach (var pair in cursors.Properties()) if ((bool?)pair.Value == true) unlockedCursors.Add(pair.Name);
        needsWalletRead = WalletRetrying = false; walletBusy = partOfWrite; WalletReady = true;
        if (firstRead)
        {
            string saved = PlayerPrefs.GetString(WalletKey + "selected", "classic");
            EquippedCursor = HasCursor(saved) && DashCursor.Find(saved) != null ? saved : "classic";
        }
        var ready = whenWalletReady; whenWalletReady = null;
        ready?.Invoke(); NotifyWallet();
    }

    // Currency and historical ad receipts have independent read permissions on older databases.
    private IEnumerator RestoreLegacyNoAds(string owner)
    {
        readingLegacyReceipts = true;
        string path = WalletUrl("purchases/" + uid);
        bool complete, purchased = false;
        long code;
        using (var request = UnityWebRequest.Get(path + "&orderBy=%22product%22&equalTo=%22no_ads%22&limitToFirst=1"))
        {
            yield return Send(request);
            if (owner != walletOwner) yield break;
            complete = request.result == UnityWebRequest.Result.Success;
            code = request.responseCode;
            if (complete) purchased = Response(request)?.HasValues == true;
        }
        if (!complete && code == 400)
        {
            using (var request = UnityWebRequest.Get(path))
            {
                yield return Send(request);
                if (owner != walletOwner) yield break;
                complete = request.result == UnityWebRequest.Result.Success;
                purchased = complete && Response(request)?.Properties().Any(p => p.Value is JObject receipt && (string)receipt["product"] == DummyIAP.NoAdsId) == true;
            }
        }
        OwnsNoAds |= purchased;
        CheckingLegacyNoAds = !complete && !OwnsNoAds;
        readingLegacyReceipts = false;
        nextLegacyAttempt = Time.unscaledTimeAsDouble + 15;
        NotifyWallet();
    }

    private IEnumerator WriteWallet(string owner, WalletEntry entry)
    {
        walletBusy = true;
        string user = uid;
        bool acknowledged, denied;
        using (var patch = Request("PATCH", WalletUrl(""), entry.Changes(user).ToString(Formatting.None), "application/json"))
        {
            yield return Send(patch);
            if (owner != walletOwner) yield break;
            acknowledged = patch.result == UnityWebRequest.Result.Success;
            denied = patch.responseCode == 401 || patch.responseCode == 403 || patch.responseCode == 400;
        }
        if (!acknowledged)
        {
            using (var receipt = UnityWebRequest.Get(WalletUrl("walletEvents/" + user + "/" + entry.id)))
            {
                yield return Send(receipt);
                if (owner != walletOwner) yield break;
                if (receipt.result != UnityWebRequest.Result.Success)
                {
                    WalletAccessDenied = receipt.responseCode == 401 || receipt.responseCode == 403;
                    RetryConnection(); yield break;
                }
                acknowledged = entry.Matches(Response(receipt));
            }
            if (!acknowledged && !denied) { RetryConnection(); yield break; }
        }
        // Keep the receipt in the outbox until the committed balance and ownership can be read back.
        needsWalletRead = true;
        yield return ReadWallet(owner, true);
        if (owner != walletOwner || needsWalletRead) yield break;
        walletQueue.Remove(entry);
        walletBusy = false;
        SaveWalletQueue();
        LastWalletEvent = (acknowledged ? "ok:" : "failed:") + entry.id;
        if (walletCallbacks.TryGetValue(entry.id, out var callback))
        { walletCallbacks.Remove(entry.id); callback(acknowledged); }
        NotifyWallet();
    }
}
