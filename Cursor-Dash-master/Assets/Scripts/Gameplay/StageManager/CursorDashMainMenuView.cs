using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Authored prompt/caption. SpaceFlow supplies only relative presentation values.</summary>
public sealed class CursorDashMainMenuView : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform promptPlacement;
    [SerializeField] private CanvasGroup promptAnimation;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private RectTransform captionPlacement;
    [SerializeField] private RectTransform captionAnimation;
    [SerializeField] private CanvasGroup captionOpacity;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private TMP_Text guestLabel;
    [SerializeField] private Button resultReward;
    [SerializeField] private TMP_Text rewardLabel;
    private int presentedMultiplier;
    private float rewardLineWidth;
    private TMP_FontAsset authoredGuestFont;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private string bestLabel = "BEST";
    [SerializeField] private string newBestLabel = "NEW BEST";
    [SerializeField] private string finalLabel = "이번 점수";
    [SerializeField] private string excludedFinalLabel = "이번 점수 · 기록 제외";
    [SerializeField] private float captionScoreGap = 22;
    private CursorDashViewFonts fonts;

    public bool IsConfigured => canvas != null && promptPlacement != null && promptAnimation != null && prompt != null && captionPlacement != null && captionAnimation != null && captionOpacity != null && caption != null;
    public Canvas Canvas => canvas;
    public TMP_Text Prompt => prompt;
    public TMP_Text Caption => caption;
    public RectTransform PromptPlacement => promptPlacement;
    public RectTransform CaptionPlacement => captionPlacement;
    public GameObject PauseButton => pauseButton;
    public float CaptionScoreGap => captionScoreGap;

    public void PrepareRendering()
    {
        if (fonts != null) return;
        fonts = new CursorDashViewFonts(); fonts.Bind(prompt); fonts.Bind(caption);
        if (guestLabel != null) authoredGuestFont = guestLabel.font;
    }

    public void BindResultReward(UnityAction reward)
    {
        if (resultReward != null) resultReward.onClick.AddListener(reward);
        if (rewardLabel != null) fonts?.Bind(rewardLabel);
        PresentResultReward(false, 0);
    }

    public void PresentResultReward(bool ready, int multiplier)
    {
        if (resultReward != null && resultReward.gameObject.activeSelf != ready)
            resultReward.gameObject.SetActive(ready);
        if (ready && rewardLabel != null && multiplier != presentedMultiplier)
        {
            rewardLabel.text = $"▷  광고 보고 점수 ×{multiplier}";
            rewardLineWidth = rewardLabel.preferredWidth + 48f;
            presentedMultiplier = multiplier;
        }
    }

    public void PlaceResultReward(Vector2 scoreBottom, Rect safePixels)
    {
        if (resultReward == null || !resultReward.gameObject.activeSelf) return;
        var root = (RectTransform)canvas.transform;
        var camera = EventCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, scoreBottom, camera, out var bottom);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safePixels.min, camera, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safePixels.max, camera, out var max);
        if (max.x <= min.x || max.y <= min.y) return;

        // The transparent hit area follows the lettering and leaves the rest of the score screen tappable.
        var box = (RectTransform)resultReward.transform;
        float width = Mathf.Min(rewardLineWidth, max.x - min.x);
        float height = Mathf.Min(144f, max.y - min.y);
        box.sizeDelta = new Vector2(width, height);
        box.anchoredPosition = new Vector2(
            Mathf.Clamp(bottom.x, min.x + width * .5f, max.x - width * .5f),
            Mathf.Clamp(bottom.y - captionScoreGap, min.y + height, max.y)) - root.rect.center;
    }

    private Camera EventCamera => canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

    // The board reads pointer-down directly; the selected reward consumes its click on pointer-up.
    public bool HitsResultReward(Vector2 screen) =>
        resultReward != null && resultReward.isActiveAndEnabled && resultReward.IsInteractable() && rewardLabel != null &&
        RectTransformUtility.RectangleContainsScreenPoint(rewardLabel.rectTransform, screen, EventCamera);

    public void SetVisible(bool visible) => canvas.enabled = visible;
    public void PresentGuest(bool main)
    {
        if (guestLabel == null) return;
        var session = CursorDashGuestSession.Instance;
        bool show = main && session != null && session.SignedIn;
        guestLabel.gameObject.SetActive(show);
        if (!show) return;
        string lang = CursorDashTuning.MenuLanguage;
        var regional = lang == "ja" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI J Menu SDF") :
            lang == "zh-Hans" ? Resources.Load<TMP_FontAsset>("CursorDash/Fonts/Sarasa UI SC Menu SDF") : authoredGuestFont;
        fonts?.Bind(guestLabel, regional);
        guestLabel.richText = false;
        guestLabel.parseCtrlCharacters = false;
        guestLabel.text = CursorDashGuestCopy.Name(session);
    }
    public void PresentPrompt(float alpha) => promptAnimation.alpha = Mathf.Clamp01(alpha);

    public void PresentCaption(Vector2 canvasPoint, bool final, bool eligible, bool record, float pulse, float alpha)
    {
        captionAnimation.anchoredPosition = canvasPoint;
        captionAnimation.localScale = Vector3.one * (1 + .10f * pulse);
        captionOpacity.alpha = Mathf.Clamp01(alpha);
        caption.text = final ? (eligible ? finalLabel : excludedFinalLabel) : record ? newBestLabel : bestLabel;
    }

    private void OnDestroy() { fonts?.Dispose(); fonts = null; }
}
