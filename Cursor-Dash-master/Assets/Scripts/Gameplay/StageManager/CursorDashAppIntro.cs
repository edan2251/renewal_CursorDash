using UnityEngine;

/// <summary>
/// App-start entrance, run once when the first login opens. The web loading screen (dark, icon only) hands over to a
/// dark backdrop; then the gradient lights come up, the circuit lines draw back in, the lobby cursor grows in, the
/// wordmark glitches in and the login tiles follow. The page tells us when its loader is gone (LoaderGone), so the
/// entrance never plays underneath it; elsewhere it starts on its own.
/// </summary>
public static class CursorDashAppIntro
{
    public const float LightSeconds = 1.4f, CircuitFrom = .15f, CircuitSeconds = 1.1f, CircuitStagger = .03f;
    public const float CursorAt = .25f, TitleAt = .5f, EndAt = 2.2f;
    private const float EditorStartDelay = .35f, WebFallback = 3f;

    private static bool armed;
    private static float armedAt, startedAt = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { armed = false; startedAt = -1f; }

    /// <summary>True from the app-start login until the entrance has finished.</summary>
    public static bool Active => armed && (startedAt < 0f || Time.unscaledTime - startedAt < EndAt);
    /// <summary>Seconds since the entrance began; negative while still waiting for the web loader.</summary>
    public static float Elapsed
    {
        get
        {
            if (!armed) return EndAt;
            if (startedAt < 0f && Time.unscaledTime - armedAt >= (Application.platform == RuntimePlatform.WebGLPlayer ? WebFallback : EditorStartDelay)) Begin();
            return startedAt < 0f ? -1f : Time.unscaledTime - startedAt;
        }
    }
    /// <summary>Backdrop lights: 0 = the loader's dark navy, 1 = the full gradient.</summary>
    public static float Light => Active ? Smooth(Elapsed / LightSeconds) : 1f;
    public static bool HoldsCursor => Active && Elapsed < CursorAt;

    /// <summary>Called once by the app-start login.</summary>
    public static void Arm()
    {
        if (armed) return;
        armed = true; armedAt = Time.unscaledTime; startedAt = -1f;
    }

    public static void Begin() { if (armed && startedAt < 0f) startedAt = Time.unscaledTime; }

    /// <summary>Share of one circuit root drawn so far.</summary>
    public static double CircuitShare(int root, int roots)
    {
        if (!Active) return 1;
        float t = Elapsed - CircuitFrom - CircuitStagger * ((root * 3) % Mathf.Max(1, roots) % 14);
        return Smooth(t / CircuitSeconds);
    }

    private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
}
