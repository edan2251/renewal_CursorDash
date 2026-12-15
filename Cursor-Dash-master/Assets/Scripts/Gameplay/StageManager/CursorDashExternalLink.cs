using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>Opens an https link in a new tab. On WebGL it opens on the release of the current press
/// (see CursorDashLinks.jslib), the only moment browsers allow a new tab; elsewhere it opens at once.</summary>
public static class CursorDashExternalLink
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int CDOpenLinkOnRelease(string url);
#endif

    public static void Open(string url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("https://")) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        CDOpenLinkOnRelease(url);
#else
        Application.OpenURL(url);
#endif
    }
}
