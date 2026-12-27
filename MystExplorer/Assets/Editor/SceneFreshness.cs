using System.IO;
using System.Linq;
using UnityEditor;

/// Pressing Play on a scene older than what it is built from offers to build it again: otherwise changes silently have no effect.
[InitializeOnLoad]
static class SceneFreshness
{
    const string Scene = "Assets/Scenes/Island.unity", Declined = "SceneFreshness.declined";

    static SceneFreshness() { EditorApplication.playModeStateChanged += Check; }

    public static bool IsStale() => File.Exists(Scene) && Newest() > File.GetLastWriteTimeUtc(Scene);

    static System.DateTime Newest() => new[] { "Assets/Editor/IslandBuilder.cs" }
        .Concat(Directory.Exists("Assets/Island") ? Directory.GetFiles("Assets/Island").Where(f => f.EndsWith(".gltf") || f.EndsWith(".json")) : new string[0])
        .Where(File.Exists).Max(f => File.GetLastWriteTimeUtc(f));

    static void Check(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingEditMode || UnityEngine.Application.isBatchMode || !IsStale()) return;
        string version = Newest().Ticks.ToString();
        if (SessionState.GetString(Declined, "") == version) return;
        if (!EditorUtility.DisplayDialog("Island", "The scene is older than its builder or the extracted files, so recent changes will not show.\n\nBuild it again now? This replaces any change made to the scene by hand.", "Build and play", "Play as is"))
        {
            SessionState.SetString(Declined, version);
            return;
        }
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => { IslandBuilder.Build(); EditorApplication.isPlaying = true; };
    }
}
