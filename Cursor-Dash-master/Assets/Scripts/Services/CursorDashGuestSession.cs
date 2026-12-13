using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>The current Firebase player, shared by the login and gameplay scenes.</summary>
public sealed partial class CursorDashGuestSession : MonoBehaviour
{
    public enum SyncState { Offline, Checking, Saved, Empty, Retry, OutOfRange }
    public static CursorDashGuestSession Instance { get; private set; }
    public bool SignedIn => !string.IsNullOrEmpty(idToken);
    public bool SigningIn { get; private set; }
    public bool NeedsNewGuest { get; private set; }
    public string LoginError { get; private set; } = "";
    public string GuestNumber => SignedIn ? uid.Substring(0, Math.Min(6, uid.Length)) : "";
    public long? ServerBest { get; private set; }
    public SyncState State { get; private set; }
    public event Action Changed;

    private const string Map = "Cyberpunk";
    // Firebase JSON numbers must also round-trip exactly through a browser.
    public const long MaxOnlineScore = 9007199254740991L;
    private string apiKey, database, uid, refreshToken, idToken;
    private double expiresAt;
    private bool syncing, syncAgain;
    private bool scoreRead;
    private BigInteger? sessionBest;
    private string Prefix => "CursorDash.Firebase.v1." + new Uri(database).Host + ".";
    private string BestKey => Prefix + "best." + uid;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    internal bool UsesGoogleBest(string map) => map == Map && SignedIn && IsGoogle;
    private BigInteger? PendingBest => PlayerPrefs.HasKey(BestKey)
        ? BigInteger.Max(sessionBest.GetValueOrDefault(), CursorDashPointsRecord.Parse(PlayerPrefs.GetString(BestKey)))
        : sessionBest;
    internal BigInteger? AccountBest => PendingBest ?? (scoreRead || PlayerPrefs.HasKey(ProfileReadyKey) ? BigInteger.Zero : (BigInteger?)null);

    public static CursorDashGuestSession Open()
    {
        if (Instance == null)
        {
            var root = new GameObject("CursorDash guest session");
            Instance = root.AddComponent<CursorDashGuestSession>();
            DontDestroyOnLoad(root);
        }
        return Instance;
    }

    public void Login(bool replaceRevoked = false)
    {
        if (SigningIn || SignedIn) return;
        if (replaceRevoked && NeedsNewGuest && database != null)
        {
            ForgetGuest(uid);
            uid = refreshToken = null;
        }
        SigningIn = true;
        LoginError = "";
        NeedsNewGuest = false;
        Changed?.Invoke();
        StartCoroutine(SignIn());
    }

    private IEnumerator SignIn()
    {
        yield return LoadConfiguration();
        if (database == null) LoginError = CursorDashGuestCopy.Text(CursorDashGuestCopy.Line.Setup);
        else
        {
            var stored = Parse(PlayerPrefs.GetString(Prefix + "identity", ""));
            uid = (string)stored?["uid"];
            refreshToken = (string)stored?["refresh"];
            yield return Authenticate();
        }
        yield return FinishSignIn();
    }

    private IEnumerator LoadConfiguration()
    {
        if (database == null)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "cursordash-firebase.json");
            string url = Path.IsPathRooted(path) ? new Uri(path).AbsoluteUri : path;
            using (var config = UnityWebRequest.Get(url))
            {
                yield return Send(config);
                var json = Response(config);
                string key = (string)json?["apiKey"];
                if (!string.IsNullOrWhiteSpace(key) && TryDatabase((string)json?["databaseURL"], out var address))
                {
                    apiKey = key.Trim();
                    database = address;
                    googleClientId = (string)json["googleWebClientId"];
                }
            }
        }
    }

    private IEnumerator FinishSignIn(bool linkedGuest = false)
    {
        if (SignedIn)
        {
            LoadAdOutbox();
            var owner = Prefix + "localOwner";
            if (!PlayerPrefs.HasKey(owner))
            {
                PlayerPrefs.SetString(owner, uid);
                if (!IsGoogle && PlayerPrefs.HasKey(CursorDashPointsRecord.Key(Map)))
                    KeepBest(CursorDashPointsRecord.Read(Map));
                PlayerPrefs.Save();
            }
            LoadLocalProgress(!IsGoogle && PlayerPrefs.GetString(owner) == uid);
            if (IsGoogle)
            {
                State = SyncState.Checking;
                yield return SyncRecord();
                if (State == SyncState.Checking) State = SyncState.Retry;
                yield return SyncProgress(true);
                if (guideRead && scoreRead)
                {
                    if (!PlayerPrefs.HasKey(ProfileReadyKey))
                    {
                        try { PlayerPrefs.SetInt(ProfileReadyKey, 1); PlayerPrefs.Save(); }
                        catch (PlayerPrefsException) { /* The current session has already read both server records. */ }
                    }
                }
                else if (!linkedGuest && !PlayerPrefs.HasKey(ProfileReadyKey))
                {
                    // On a new device an unreadable save must not start a fresh tutorial or show a false zero.
                    ClearIdentity();
                    LoginError = CursorDashGuestCopy.Text(CursorDashGuestCopy.Line.AccountLoadFailed);
                }
            }
        }
        SigningIn = false;
        Changed?.Invoke();
        if (SignedIn && (!IsGoogle || syncAgain || leaderboardRequested)) RequestSync();
    }

    internal static bool TryDatabase(string value, out string origin)
    {
        origin = null;
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var url) || url.Scheme != "https" ||
            !url.IsDefaultPort || url.UserInfo.Length != 0 || url.Query.Length != 0 ||
            url.Fragment.Length != 0 || url.AbsolutePath != "/" ||
            !(url.Host.EndsWith(".firebaseio.com", StringComparison.OrdinalIgnoreCase) ||
              url.Host.EndsWith(".firebasedatabase.app", StringComparison.OrdinalIgnoreCase))) return false;
        origin = url.GetLeftPart(UriPartial.Authority);
        return true;
    }

    private IEnumerator Authenticate()
    {
        bool returning = !string.IsNullOrEmpty(refreshToken);
        string endpoint = returning ? "https://securetoken.googleapis.com/v1/token" :
            "https://identitytoolkit.googleapis.com/v1/accounts:signUp";
        string body = returning ? "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(refreshToken) :
            "{\"returnSecureToken\":true}";
        using (var req = Request("POST", endpoint + "?key=" + Uri.EscapeDataString(apiKey), body,
                   returning ? "application/x-www-form-urlencoded" : "application/json"))
        {
            yield return Send(req);
            var data = Response(req);
            string nextUid = (string)data?[returning ? "user_id" : "localId"];
            string nextToken = (string)data?[returning ? "id_token" : "idToken"];
            string nextRefresh = (string)data?[returning ? "refresh_token" : "refreshToken"];
            if (string.IsNullOrEmpty(nextUid) || string.IsNullOrEmpty(nextToken) ||
                string.IsNullOrEmpty(nextRefresh) || (returning && uid != nextUid))
            {
                var error = Parse(req.downloadHandler?.text)?["error"] as JObject;
                var code = (string)error?["message"];
                NeedsNewGuest = returning && !IsGoogle && (code == "TOKEN_EXPIRED" || code == "USER_NOT_FOUND" || code == "INVALID_REFRESH_TOKEN");
                LoginError = CursorDashGuestCopy.Text(NeedsNewGuest ? CursorDashGuestCopy.Line.Revoked :
                    req.responseCode == 0 ? CursorDashGuestCopy.Line.Network : CursorDashGuestCopy.Line.LoginFailed);
                yield break;
            }
            if (returning && !IsGoogle)
            {
                // A guest can have linked Google in another tab since this credential was saved.
                // Guest login must never reopen that Google account without the account picker.
                using (var lookup = IdentityRequest("lookup", new JObject { ["idToken"] = nextToken }))
                {
                    yield return Send(lookup);
                    var account = Response(lookup)?["users"]?.First as JObject;
                    if (account == null || (string)account["localId"] != nextUid)
                    {
                        LoginError = CursorDashGuestCopy.Text(CursorDashGuestCopy.Line.Network);
                        yield break;
                    }
                    if (account["providerUserInfo"] is JArray providers && providers.Count > 0)
                    {
                        ForgetGuest(nextUid);
                        uid = refreshToken = idToken = null;
                        ServerBest = null;
                        ResetLeaderboard();
                        NeedsNewGuest = true;
                        LoginError = CursorDashGuestCopy.Text(CursorDashGuestCopy.Line.UseGoogle);
                        yield break;
                    }
                }
            }
            if (!IsGoogle)
            {
                var identity = new JObject { ["uid"] = nextUid, ["refresh"] = nextRefresh }.ToString(Formatting.None);
                LoginError = "";
                try { PlayerPrefs.SetString(Prefix + "identity", identity); PlayerPrefs.Save(); }
                catch (PlayerPrefsException) { LoginError = CursorDashGuestCopy.Text(CursorDashGuestCopy.Line.LoginFailed); }
                if (LoginError.Length != 0) yield break;
            }
            SetTokens(nextUid, nextToken, nextRefresh, (string)data[returning ? "expires_in" : "expiresIn"]);
        }
    }

    private void SetTokens(string nextUid, string token, string refresh, string lifetime)
    {
        uid = nextUid;
        idToken = token;
        refreshToken = refresh;
        LoginError = "";
        double.TryParse(lifetime, NumberStyles.None, Invariant, out var life);
        expiresAt = Time.realtimeSinceStartupAsDouble + Math.Max(1, (life > 0 ? life : 3600) - 60);
        DummyIAP.Init(nextUid, token, null);
        CursorDashAnalytics.SignedIn(database, nextUid, token, IsGoogle);
    }

    public void SignOut()
    {
        StopAllCoroutines();
        CloseGooglePicker();
        ClearIdentity();
        Changed?.Invoke();
    }

    private void ClearIdentity()
    {
        CursorDashAnalytics.SignedOut();
        ResetAdOutbox();
        IsGoogle = false;
        GoogleDisplayName = "";
        SigningIn = syncing = syncAgain = NeedsNewGuest = false;
        uid = refreshToken = idToken = null;
        ResetWallet();
        expiresAt = 0;
        ServerBest = null;
        sessionBest = null;
        scoreRead = guideRead = GuideSyncFailed = false;
        GuideProgress = remoteProgress = default;
        State = SyncState.Offline;
        ResetLeaderboard();
        LoginError = "";
        // Keep UID-scoped pending checkpoints and the explicitly saved anonymous identity on disk.
    }

    public void Settle(string map, BigInteger score)
    {
        if (map != Map || !SignedIn) return;
        KeepBest(score);
        RequestSync();
    }

    private void KeepBest(BigInteger score)
    {
        var best = PendingBest;
        if (score.Sign < 0 || (best.HasValue && score <= best.Value)) return;
        sessionBest = score;
        try { PlayerPrefs.SetString(BestKey, score.ToString(Invariant)); PlayerPrefs.Save(); }
        catch (PlayerPrefsException) { /* Keep the candidate for the server write even if local storage is full. */ }
    }

    public void RequestSync()
    {
        if (!SignedIn) return;
        if (SigningIn) { syncAgain = true; return; }
        if (syncing) { syncAgain = true; return; }
        syncing = true;
        StartCoroutine(SyncLoop());
    }

    private IEnumerator SyncLoop()
    {
        do
        {
            syncAgain = false;
            State = SyncState.Checking;
            Changed?.Invoke();
            yield return SyncRecord();
            if (State == SyncState.Checking) State = SyncState.Retry;
            if (IsGoogle && (leaderboardRequested || GuideSyncFailed || !guideRead || GuideProgress.Bits != remoteProgress.Bits))
                yield return SyncProgress(leaderboardRequested || !guideRead);
            if (leaderboardRequested)
            {
                leaderboardRequested = false;
                yield return LoadLeaderboard();
            }
        } while (SignedIn && (leaderboardRequested || (syncAgain && State != SyncState.Retry)));
        syncing = false;
        Changed?.Invoke();
    }

    private IEnumerator SyncRecord()
    {
        // A rejected write may also mean another tab raised the record after our GET.
        // Re-read once; the database rule is the final guard against a lower overwrite.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            if (Time.realtimeSinceStartupAsDouble >= expiresAt)
            {
                yield return Authenticate();
                if (LoginError.Length != 0) yield break;
            }
            string url = database + "/scores/" + Uri.EscapeDataString(uid) + ".json?auth=" + Uri.EscapeDataString(idToken);
            string remoteName = null;
            using (var read = UnityWebRequest.Get(url))
            {
                yield return Send(read);
                if (read.responseCode == 401 && attempt == 0) { expiresAt = 0; continue; }
                if (read.result != UnityWebRequest.Result.Success) yield break;
                string raw = read.downloadHandler.text.Trim();
                if (raw == "null") ServerBest = null;
                else
                {
                    var record = Parse(raw);
                    remoteName = (string)record?["name"];
                    var score = record?["score"];
                    if (score == null || score.Type != JTokenType.Integer ||
                        !long.TryParse(score.ToString(), NumberStyles.None, Invariant, out var remote) || remote > MaxOnlineScore)
                        yield break;
                    ServerBest = remote;
                    KeepBest(remote);
                }
                scoreRead = true;
            }
            var pending = PendingBest;
            if (!pending.HasValue) { State = SyncState.Empty; yield break; }
            var best = pending.Value;
            if (best > MaxOnlineScore) { State = SyncState.OutOfRange; yield break; }
            long candidate = (long)best;
            bool onlyName = ServerBest.HasValue && ServerBest.Value >= candidate;
            string name = !string.IsNullOrEmpty(GoogleDisplayName) ? GoogleDisplayName : remoteName;
            if (string.IsNullOrEmpty(name)) name = "손님 " + GuestNumber;
            if (onlyName && remoteName == name) { State = SyncState.Saved; yield break; }
            var payload = new JObject { ["name"] = name };
            if (!onlyName) payload["score"] = candidate;
            using (var write = Request(onlyName ? "PATCH" : "PUT", url, payload.ToString(Formatting.None), "application/json"))
            {
                yield return Send(write);
                if (write.result == UnityWebRequest.Result.Success)
                {
                    if (!onlyName) ServerBest = candidate;
                    State = SyncState.Saved;
                    yield break;
                }
                if (attempt != 0 || (write.responseCode != 401 && write.responseCode != 403)) yield break;
                expiresAt = 0;
            }
        }
    }

    private static UnityWebRequest Request(string method, string url, string body, string contentType)
    {
        var request = new UnityWebRequest(url, method, new DownloadHandlerBuffer(), new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)));
        request.SetRequestHeader("Content-Type", contentType);
        return request;
    }

    private static UnityWebRequestAsyncOperation Send(UnityWebRequest request)
    {
        request.timeout = 12;
        return request.SendWebRequest();
    }

    private static JObject Response(UnityWebRequest request) =>
        request.result == UnityWebRequest.Result.Success ? Parse(request.downloadHandler.text) : null;

    private static JObject Parse(string value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try { return JObject.Parse(value); }
        catch (JsonException) { return null; }
    }

    private void OnDestroy() { if (Instance == this) { CloseGooglePicker(); Instance = null; } }
}
