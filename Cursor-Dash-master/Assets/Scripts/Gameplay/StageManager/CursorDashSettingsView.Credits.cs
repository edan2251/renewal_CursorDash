using TMPro;
using UnityEngine;

public sealed partial class CursorDashSettingsView
{
    private TMP_Text musicCredit;
    /// <summary>CC BY 4.0 attribution for the Flame music (Resources/CursorDash/Audio/BGM/flame.ogg), added at
    /// runtime under the footer buttons so the authored settings layout stays untouched.</summary>
    private void EnsureMusicCredit()
    {
        if (musicCredit != null || languageButton == null || languageLabel == null) return;
        var go = new GameObject("Music credit", typeof(RectTransform)) { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(languageButton.transform.parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1); rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(440, 20); rect.anchoredPosition = new Vector2(0, -788);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = languageLabel.font; label.fontSharedMaterial = languageLabel.fontSharedMaterial;
        label.fontSize = 12; label.enableAutoSizing = false; label.color = new Color(.57f, .66f, .73f, .8f);
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = "BGM: Soul Ripper - Alexandr Zhelanov (CC BY 4.0)";
        musicCredit = label;
    }
}
