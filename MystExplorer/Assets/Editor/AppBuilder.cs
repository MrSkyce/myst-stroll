using System.IO;
using UnityEditor;
using UnityEngine;

/// Menu "Island > Build Linux App": the island without Unity, in build/ next to the project. It holds the game's files: for personal use, never to be published.
public static class AppBuilder
{
    const string Scene = "Assets/Scenes/Island.unity", Target = "../build/MystExplorer.x86_64";

    [MenuItem("Island/Build Linux App")]
    public static void Build()
    {
        if (!File.Exists(Scene) || SceneFreshness.IsStale()) IslandBuilder.Build();
        Directory.CreateDirectory(Path.GetDirectoryName(Target));
        var report = BuildPipeline.BuildPlayer(new[] { Scene }, Target, BuildTarget.StandaloneLinux64, BuildOptions.None);
        var s = report.summary;
        Debug.Log($"App: {s.result}, {s.totalErrors} errors, {s.totalSize >> 20} MB in {s.totalTime.TotalSeconds:F0} s, {Path.GetFullPath(Target)}");
        if (Application.isBatchMode && s.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
