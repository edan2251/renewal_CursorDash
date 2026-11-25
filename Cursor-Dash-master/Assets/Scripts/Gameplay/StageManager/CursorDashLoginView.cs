using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static CursorDashGuestCopy;

public sealed class CursorDashLoginView : MonoBehaviour
{
    [SerializeField] private Button loginButton, offlineButton;
    [SerializeField] private TMP_Text loginLabel, offlineLabel, status;
    [SerializeField] private Button googleButton;
    [SerializeField] private TMP_Text googleLabel;
    private CursorDashGuestSession session;
    private CursorDashViewFonts fonts;
    private bool entering;

    private void Start()
    {
        session = CursorDashGuestSession.Open();
        fonts = new CursorDashViewFonts();
        string language = CursorDashTuning.MenuLanguage;
        var font = language == "ja" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI J Menu SDF") :
            language == "zh-Hans" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI SC Menu SDF") : null;
        foreach (var label in new[] { loginLabel, offlineLabel, status, googleLabel })
        {
            if (label == null) continue;
            if (font != null) fonts.Bind(label, font);
            else fonts.Bind(label);
        }
        offlineLabel.text = CursorDashGuestCopy.Text(Line.OfflinePlay);
        if (googleLabel != null) googleLabel.text = CursorDashGuestCopy.Text(Line.GoogleLogin);
        session.Changed += Refresh;
        loginButton.onClick.AddListener(Login);
        if (googleButton != null) googleButton.onClick.AddListener(session.BeginGoogle);
        offlineButton.onClick.AddListener(Offline);
        Refresh();
    }

    private void Login() => session.Login(session.NeedsNewGuest);
    private void Offline() { session.SignOut(); EnterMenu(); }

    private void Refresh()
    {
        if (entering) return;
        if (session.SignedIn && !session.SigningIn) { EnterMenu(); return; }
        loginButton.interactable = !session.SigningIn;
        offlineButton.interactable = !session.SigningIn;
        if (googleButton != null) googleButton.interactable = !session.SigningIn;
        loginLabel.text = CursorDashGuestCopy.Text(session.SigningIn ? Line.Connecting : session.NeedsNewGuest ? Line.NewGuest : Line.Login);
        status.text = session.LoginError;
    }

    private void EnterMenu()
    {
        if (entering) return;
        entering = true;
        loginButton.interactable = offlineButton.interactable = false;
        SceneManager.LoadSceneAsync("Cyberpunk");
    }

    private void OnDestroy()
    {
        if (session != null) session.Changed -= Refresh;
        if (loginButton != null) loginButton.onClick.RemoveListener(Login);
        if (googleButton != null && session != null) googleButton.onClick.RemoveListener(session.BeginGoogle);
        if (offlineButton != null) offlineButton.onClick.RemoveListener(Offline);
        fonts?.Dispose();
    }
}
