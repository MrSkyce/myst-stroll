using System.Linq;
using UnityEngine;

/// How finely the standalone app draws: a very fine screen halves the frame rate for little to see. Picked in the menu (H), and remembered.
public static class ScreenSize
{
    const string Key = "ScreenHeight";
    const int Usual = 1440, Full = 0; // Full: all the screen has

    static int Native => Display.main.systemHeight;

    /// Heights to choose from, the screen's own last.
    public static readonly int[] Choices = new[] { 1080, 1440 }.Where(h => h < Native).Append(Full).ToArray();
    public static readonly string[] Names = Choices.Select(h => h == Full ? Native == 2160 ? "4K" : Native + "p" : h + "p").ToArray();

    static int height;
    public static int Chosen => Mathf.Max(0, System.Array.IndexOf(Choices, height));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (Application.isEditor) return;
        var args = System.Environment.GetCommandLineArgs();
        height = Screen.height < Native ? Screen.height : Full;
        if (args.Contains("-screen-height")) return; // asked for this time only
        height = args.Contains("-benchmark") ? Full : PlayerPrefs.GetInt(Key, Usual);
        if (!Choices.Contains(height)) height = Full;
        Apply();
    }

    public static void Choose(int index)
    {
        height = Choices[index];
        PlayerPrefs.SetInt(Key, height);
        PlayerPrefs.Save();
        Apply();
    }

    static void Apply()
    {
        int h = height == Full ? Native : height;
        Screen.SetResolution(Mathf.RoundToInt((float)Display.main.systemWidth * h / Native), h, FullScreenMode.FullScreenWindow);
    }
}
