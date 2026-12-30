using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// Measures how smoothly the app runs: "MystExplorer.x86_64 -benchmark folder" looks around in fixed places by day and by night,
/// then tries lighter settings outdoors (not with "-benchmark folder tour"), writes results.csv and pictures in the folder, and quits.
public class Benchmark : MonoBehaviour
{
    struct Place
    {
        public string name;
        public int zone;
        public Vector3 eyes;
        public bool sky; // changes with the hour
        public Place(string name, int zone, float x, float y, float z, bool sky) { this.name = name; this.zone = zone; eyes = new Vector3(x, y, z); this.sky = sky; }
    }

    static readonly Place[] places =
    {
        new Place("dock", -1, .13f, -4.46f, 17.3f, true), new Place("garden", -1, -3.4f, .46f, 1.2f, true), new Place("wood", -1, 7.5f, .6f, 6, true),
        new Place("clock shore", -1, 33.3f, -5.4f, 3.2f, true), new Place("library", 4, -12.5f, .5f, -6.4f, true), new Place("tower", 5, -33, 1.3f, -2, false),
        new Place("planetarium", -1, -10.4f, 1.3f, 6, true), new Place("cabin", -1, 15.5f, -2.4f, 7, true), new Place("generators", 1, -2, -11.5f, -8.7f, false), new Place("round room", 3, .2f, -11.2f, -13, false),
    };

    const float Turn = 3; // seconds for a look all around
    string folder;
    bool tourOnly;
    readonly List<string> lines = new List<string> { "what,place,hour,frames,mean_ms,slow5_ms,worst_ms,fps,slow5_fps" };
    ExplorerController player;
    UndergroundZones zones;
    TimeOfDay time;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-benchmark");
        if (i < 0 || i + 1 >= args.Length) return;
        var b = new GameObject("Benchmark").AddComponent<Benchmark>();
        b.folder = args[i + 1];
        b.tourOnly = i + 2 < args.Length && args[i + 2] == "tour";
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        player = FindFirstObjectByType<ExplorerController>();
        zones = FindFirstObjectByType<UndergroundZones>();
        time = FindFirstObjectByType<TimeOfDay>();
        yield return null;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        Debug.Log($"BENCH {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, antialiasing {QualitySettings.antiAliasing}, lights {QualitySettings.pixelLightCount}");
        yield return new WaitForSecondsRealtime(3);

        foreach (float hour in new[] { 14f, 23f })
            foreach (var p in places)
                if (hour == 14 || p.sky) yield return Measure("tour", p, hour, true);

        var grass = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name.StartsWith("Grass")).ToArray();
        int lamps = QualitySettings.pixelLightCount, smooth = QualitySettings.antiAliasing, wide = Screen.width, high = Screen.height;
        float far = QualitySettings.shadowDistance;
        var shadows = QualitySettings.shadows;
        foreach (var p in places.Where(p => !tourOnly && (p.name == "dock" || p.name == "garden")))
        {
            yield return Measure("as is", p, 14, false);
            foreach (var g in grass) g.shadowCastingMode = ShadowCastingMode.Off;
            yield return Measure("grass without shadows", p, 14, false);
            foreach (var g in grass) g.forceRenderingOff = true;
            yield return Measure("no grass", p, 14, false);
            foreach (var g in grass) { g.forceRenderingOff = false; g.shadowCastingMode = ShadowCastingMode.On; }
            QualitySettings.shadowDistance = 60;
            yield return Measure("shadows up to 60 m", p, 14, false);
            QualitySettings.shadowDistance = far; QualitySettings.shadows = ShadowQuality.Disable;
            yield return Measure("no shadows", p, 14, false);
            QualitySettings.shadows = shadows; QualitySettings.pixelLightCount = 4;
            yield return Measure("4 lamps per object", p, 14, false);
            QualitySettings.pixelLightCount = lamps; QualitySettings.antiAliasing = 0;
            yield return Measure("no antialiasing", p, 14, false);
            QualitySettings.antiAliasing = smooth; Screen.SetResolution(wide / 2, high / 2, true);
            yield return new WaitForSecondsRealtime(1);
            yield return Measure($"in {Screen.width}x{Screen.height}", p, 14, false);
            Screen.SetResolution(wide, high, true);
            yield return new WaitForSecondsRealtime(1);
        }
        File.WriteAllLines(Path.Combine(folder, "results.csv"), lines);
        Debug.Log("BENCH end");
        Application.Quit();
    }

    IEnumerator Measure(string what, Place p, float hour, bool picture)
    {
        time.followClock = false;
        time.hour = hour;
        if (zones.Current != p.zone)
        {
            if (p.zone >= 0 && zones.zones[p.zone].from >= 0) zones.Enter(zones.zones[p.zone].from);
            zones.Enter(p.zone);
        }
        player.transform.position = p.eyes - Vector3.up * player.view.localPosition.y;
        player.view.localRotation = Quaternion.Euler(3, 0, 0);
        player.transform.rotation = Quaternion.identity;
        yield return new WaitForSecondsRealtime(picture ? 1.6f : .6f); // the lamps come on gradually
        if (picture)
        {
            yield return new WaitForEndOfFrame();
            var shot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, $"{p.name} {hour:00}h.jpg"), shot.EncodeToJPG(85));
            Destroy(shot);
            yield return new WaitForSecondsRealtime(.3f);
        }
        var frames = new List<float>();
        for (float t = 0; t < Turn; t += Time.unscaledDeltaTime)
        {
            player.transform.rotation = Quaternion.Euler(0, 360 * t / Turn, 0);
            yield return null;
            frames.Add(Time.unscaledDeltaTime * 1000);
        }
        frames.Sort();
        float mean = frames.Average(), slow = frames.Skip((int)(frames.Count * .95f)).Average();
        var line = System.FormattableString.Invariant($"{what},{p.name},{hour:00}h,{frames.Count},{mean:F1},{slow:F1},{frames[frames.Count - 1]:F1},{1000 / mean:F0},{1000 / slow:F0}");
        lines.Add(line);
        Debug.Log("BENCH " + line);
    }
}
