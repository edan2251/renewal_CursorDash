using UnityEngine;

/// <summary>Receives the web page's SendMessage("CursorDashWebBridge", "LoaderGone"). It always exists, so the page's
/// message never misses (signed-in players skip login and the app-start entrance; then it does nothing).</summary>
public sealed class CursorDashWebBridge : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var bridge = new GameObject("CursorDashWebBridge") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(bridge);
        bridge.AddComponent<CursorDashWebBridge>();
    }

    public void LoaderGone() => CursorDashAppIntro.Begin();
}
