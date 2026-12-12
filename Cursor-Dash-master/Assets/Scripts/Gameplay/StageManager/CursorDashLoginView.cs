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
    private Rect safePixels;
    private Vector2 canvasSize;
    private RectTransform safeLayout;

    private bool GoogleAvailable => Application.platform == RuntimePlatform.WebGLPlayer;

    private void Start()
    {
        BuildSafeLayout();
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
        ApplyLobbyStyle();
        offlineLabel.text = CursorDashGuestCopy.Text(Line.OfflinePlay);
        if (googleLabel != null) googleLabel.text = CursorDashGuestCopy.Text(GoogleAvailable ? Line.GoogleLogin : Line.GoogleBrowserLabel);
        session.Changed += Refresh;
        loginButton.onClick.AddListener(Login);
        if (googleButton != null) googleButton.onClick.AddListener(session.BeginGoogle);
        offlineButton.onClick.AddListener(Offline);
        Refresh();
    }

    // The existing scene supplies all placements in 540 × 960 design units.
    // Fit that composition inside the safe area on narrow phones and landscape windows.
    private void BuildSafeLayout()
    {
        var root = (RectTransform)transform;
        var content = new System.Collections.Generic.List<RectTransform>();
        foreach (Transform child in root)
            if (child is RectTransform rect && child.GetComponent<CursorDashLoginBackdrop>() == null) content.Add(rect);
        safeLayout = (RectTransform)new GameObject("Login safe area", typeof(RectTransform)).transform;
        safeLayout.SetParent(root, false);
        foreach (var item in content) item.SetParent(safeLayout, false);
        FitSafeArea();
    }

    private void LateUpdate() => FitSafeArea();

    private void FitSafeArea()
    {
        if (safeLayout == null) return;
        var root = (RectTransform)transform;
        var safe = Screen.safeArea;
        if (safe.width <= 0 || safe.height <= 0 || Screen.width <= 0 || Screen.height <= 0) return;
        if (safePixels == safe && canvasSize == root.rect.size) return;
        safePixels = safe; canvasSize = root.rect.size;
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        Vector2 usable = Vector2.Scale(canvasSize, safe.size / screen);
        float scale = CursorDashOptionStyle.ContentScale(canvasSize.y, usable);
        safeLayout.anchorMin = safeLayout.anchorMax = safe.center / screen;
        safeLayout.anchoredPosition = Vector2.zero;
        safeLayout.sizeDelta = usable / scale;
        safeLayout.localScale = Vector3.one * scale;
    }

    // Same buttons as the lobby: white fill for the main action, a white line for Google, quiet text for offline.
    private void ApplyLobbyStyle()
    {
        // The authored buttons tint their label; the plate is the Image beside it. No option is pre-highlighted.
        var plate = loginButton.GetComponent<Image>();
        if (plate != null) plate.color = Color.clear;
        CursorDashUiKit.Border(loginButton.transform, CursorDashUiKit.Ink, 2f).transform.SetAsFirstSibling();
        loginLabel.color = CursorDashUiKit.Ink;
        if (googleButton != null)
        {
            var googlePlate = googleButton.GetComponent<Image>();
            if (googlePlate != null) googlePlate.color = Color.clear;
            CursorDashUiKit.Border(googleButton.transform, CursorDashUiKit.Ink, 2f).transform.SetAsFirstSibling();
            if (googleLabel != null) googleLabel.color = CursorDashUiKit.Ink;
        }
        offlineLabel.color = CursorDashUiKit.Dim;
        status.color = CursorDashUiKit.Dim;
    }

    private void Login() => session.Login(session.NeedsNewGuest);
    private void Offline() { session.SignOut(); EnterMenu(); }

    private void Refresh()
    {
        if (entering) return;
        if (session.SignedIn && !session.SigningIn) { EnterMenu(); return; }
        loginButton.interactable = !session.SigningIn;
        offlineButton.interactable = !session.SigningIn;
        if (googleButton != null) googleButton.interactable = GoogleAvailable && !session.SigningIn;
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
