using System;
using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;
using static CursorDashGuestCopy;

public sealed partial class CursorDashGuestSession
{
    public bool IsGoogle { get; private set; }
    public string GoogleDisplayName { get; private set; } = "";

    private string googleClientId, pickerReply;
    private int pickerSerial;
    private bool pickerOpen;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int CDGoogleOpen(string receiver, int serial, string url, string clientId, string language, int link);
    [DllImport("__Internal")] private static extern void CDGoogleClose();
#endif

    // The login screen signs into the selected Google identity. Only the ranking button
    // requests a link to the active guest, which must return that exact Firebase UID.
    public void BeginGoogle()
    {
        if (SigningIn || IsGoogle) return;
        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoginError = Text(Line.GoogleWebOnly);
            Changed?.Invoke();
            return;
        }
        string guestToLink = SignedIn ? uid : null;
        SigningIn = true;
        LoginError = "";
        Changed?.Invoke();
        StartCoroutine(GoogleSignIn(guestToLink));
    }

    private IEnumerator GoogleSignIn(string guestToLink)
    {
        while (syncing) yield return null;
        yield return LoadConfiguration();
        if (database == null || string.IsNullOrEmpty(googleClientId) ||
            !googleClientId.EndsWith(".apps.googleusercontent.com", StringComparison.Ordinal))
            LoginError = Text(Line.GoogleSetup);
        else
        {
            yield return PickGoogle(guestToLink != null);
            string reply = pickerReply;
            pickerReply = null;
            if (reply != null && reply.StartsWith("ok\n", StringComparison.Ordinal))
            {
                if (guestToLink != null && Time.realtimeSinceStartupAsDouble >= expiresAt)
                    yield return Authenticate();
                if (guestToLink != null && (!SignedIn || guestToLink != uid))
                    LoginError = Text(Line.UseGoogle);
                if (LoginError.Length == 0)
                    yield return ExchangeGoogle(reply.Substring(3), guestToLink);
            }
            else if (reply != "cancel") LoginError = Text(Line.GoogleUnavailable);
        }
        if (guestToLink != null && SignedIn) leaderboardRequested = true;
        yield return FinishSignIn(guestToLink != null && IsGoogle);
    }

    private IEnumerator PickGoogle(bool link)
    {
        pickerReply = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        pickerOpen = true;
        string url = Application.streamingAssetsPath.TrimEnd('/') + "/cursordash-google.html";
        if (CDGoogleOpen(gameObject.name, ++pickerSerial, url, googleClientId, CursorDashTuning.MenuLanguage, link ? 1 : 0) != 0)
            while (pickerOpen && pickerReply == null) yield return null;
        pickerOpen = false;
#endif
        yield break;
    }

    [Preserve]
    public void ReceiveGoogle(string message)
    {
        if (!pickerOpen || pickerReply != null || string.IsNullOrEmpty(message)) return;
        int end = message.IndexOf('\n');
        if (end < 1 || !int.TryParse(message.Substring(0, end), NumberStyles.None, Invariant, out int serial) || serial != pickerSerial) return;
        pickerReply = message.Substring(end + 1);
    }

    private void CloseGooglePicker()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (pickerOpen) CDGoogleClose();
#endif
        pickerOpen = false;
        pickerReply = null;
    }

    private UnityWebRequest IdentityRequest(string method, JObject body) =>
        Request("POST", "https://identitytoolkit.googleapis.com/v1/accounts:" + method + "?key=" + Uri.EscapeDataString(apiKey),
            body.ToString(Formatting.None), "application/json");

    private IEnumerator ExchangeGoogle(string credential, string guestToLink)
    {
        if (string.IsNullOrEmpty(credential) || !Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var page))
        {
            LoginError = Text(Line.LoginFailed);
            yield break;
        }
        var body = new JObject {
            ["requestUri"] = page.GetLeftPart(UriPartial.Authority) + "/",
            ["postBody"] = "providerId=google.com&id_token=" + Uri.EscapeDataString(credential),
            ["returnSecureToken"] = true
        };
        if (guestToLink != null) body["idToken"] = idToken;
        using (var request = IdentityRequest("signInWithIdp", body))
        {
            yield return Send(request);
            var reply = Response(request);
            string user = (string)reply?["localId"], token = (string)reply?["idToken"], refresh = (string)reply?["refreshToken"];
            if (reply == null || (bool?)reply["needConfirmation"] == true || (string)reply["providerId"] != "google.com" ||
                string.IsNullOrEmpty(user) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(refresh) ||
                (guestToLink != null && guestToLink != user))
            {
                var error = Parse(request.downloadHandler?.text)?["error"] as JObject;
                string code = ((string)error?["message"] ?? "").Split(':')[0].Trim();
                bool collision = (bool?)reply?["needConfirmation"] == true || code == "FEDERATED_USER_ID_ALREADY_LINKED" ||
                    code == "CREDENTIAL_ALREADY_IN_USE" || code == "EMAIL_EXISTS" || code == "ACCOUNT_EXISTS_WITH_DIFFERENT_CREDENTIAL";
                LoginError = Text(collision ? (guestToLink != null ? Line.GoogleConflict : Line.GoogleOtherProvider)
                    : code == "OPERATION_NOT_ALLOWED" || code == "UNAUTHORIZED_DOMAIN" ? Line.GoogleSetup
                    : request.responseCode == 0 ? Line.Network : Line.LoginFailed);
                yield break;
            }
            // Read only Firebase's verified provider response. The browser supplies no profile fields.
            string name = PublicGoogleName((string)reply["displayName"]);
            if (name.Length == 0) name = PublicGoogleName((string)reply["fullName"]);
            if (name.Length == 0) name = PublicGoogleName((string)Parse((string)reply["rawUserInfo"])?["name"]);
            if (name.Length == 0)
            {
                using (var lookup = IdentityRequest("lookup", new JObject { ["idToken"] = token }))
                {
                    yield return Send(lookup);
                    var account = Response(lookup)?["users"]?.First as JObject;
                    if ((string)account?["localId"] == user && account["providerUserInfo"] is JArray providers)
                        foreach (var provider in providers)
                            if ((string)provider["providerId"] == "google.com") name = PublicGoogleName((string)provider["displayName"]);
                }
            }
            GoogleDisplayName = name;
            IsGoogle = true;
            SetTokens(user, token, refresh, (string)reply["expiresIn"]);
            NeedsNewGuest = false;
            ForgetGuest(user);
        }
    }

    private void ForgetGuest(string user)
    {
        if (database == null) return;
        string key = Prefix + "identity";
        if ((string)Parse(PlayerPrefs.GetString(key, ""))?["uid"] != user) return;
        PlayerPrefs.DeleteKey(key);
        // A storage failure cannot undo a completed provider link. On the next guest
        // login Firebase lookup also rejects a saved identity with a linked provider.
        try { PlayerPrefs.Save(); } catch (PlayerPrefsException) { }
    }

    internal static string PublicGoogleName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.IndexOf('@') >= 0) return "";
        var result = new StringBuilder();
        bool gap = false;
        var parts = StringInfo.GetTextElementEnumerator(value);
        while (parts.MoveNext())
        {
            string part = parts.GetTextElement();
            if (char.IsWhiteSpace(part, 0)) { gap = result.Length > 0; continue; }
            var category = CharUnicodeInfo.GetUnicodeCategory(part, 0);
            if (category == UnicodeCategory.Control || category == UnicodeCategory.Format || category == UnicodeCategory.Surrogate) continue;
            if (result.Length + part.Length + (gap ? 1 : 0) > 32) break;
            if (gap) result.Append(' ');
            result.Append(part);
            gap = false;
        }
        return result.ToString();
    }
}
