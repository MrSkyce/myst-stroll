using UnityEngine;

/// Shows the standalone app's pictures at a steady pace: about 60 a second, each for the same number of the screen's refreshes.
/// A faster screen would show some twice as long as others, since few places can be drawn at 120 a second: moving then feels jerky.
public static class FramePace
{
    const float Aim = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (Application.isEditor) return;
        double refresh = Screen.currentResolution.refreshRateRatio.value;
        QualitySettings.vSyncCount = refresh > 0 ? Mathf.Clamp(Mathf.RoundToInt((float)refresh / Aim), 1, 4) : 1;
    }
}
