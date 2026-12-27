using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Renders the island at several hours (Run), and plays it for a few seconds to see that the clock is followed (Play).
public static class TimeCheck
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity"); var dir = System.Environment.GetEnvironmentVariable("ISLAND_CHECK_OUT");
        var cam = Camera.main; cam.depthTextureMode |= DepthTextureMode.Depth; QualitySettings.pixelLightCount = 12;
        var z = Object.FindFirstObjectByType<UndergroundZones>(); z.Apply(z.hideOutside, new GameObject[0], true);
        foreach (var v in Object.FindObjectsByType<VisibleInside>(FindObjectsInactive.Include, FindObjectsSortMode.None)) v.Refresh(Vector3.zero);
        var lamps = GameObject.Find("Lights").GetComponentsInChildren<Light>(true); var time = Object.FindFirstObjectByType<TimeOfDay>();
        Vector3 dockE = new Vector3(.13f, -4.3f, 17.3f), dockT = new Vector3(8, -2.5f, 4), seaE = new Vector3(-8.2f, .1f, -13), seaT = new Vector3(-14, -.5f, -15.5f);
        Color[] Shot(string n, Vector3 e, Vector3 to)
        {
            cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(to - e)); var near = lamps.OrderBy(l => Vector3.Distance(e, l.transform.position) - l.range).Take(40).ToArray(); foreach (var l in lamps) l.enabled = near.Contains(l);
            var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(960, 540, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); t.Apply();
            System.IO.File.WriteAllBytes($"{dir}/v_{n}.png", t.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null; return t.GetPixels();
        }
        var before = Shot("h_ref", dockE, dockT); var rot = time.sun.transform.rotation; time.Prepare(); time.Show(17.25f, 0);
        var after = Shot("h_1715", dockE, dockT); Debug.Log($"TIME 17:15 against the old look: mean difference {before.Zip(after, (a, b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)).Average() / 3:F4}, sun turned {Quaternion.Angle(rot, time.sun.transform.rotation):F1} deg");
        foreach (var h in new[] { 0f, 6.4f, 9, 13, 19.3f, 20.6f }) { time.Show(h, 0); Shot($"h_{h * 100:0000}", dockE, dockT); Shot($"s_{h * 100:0000}", seaE, seaT); }
        foreach (var (n, zone, e, to) in new[] { ("tower", 5, new Vector3(-31.5f, .8f, -3.5f), new Vector3(-37, 1.2f, -4.2f)), ("round", 3, new Vector3(0, -11.5f, -13.5f), new Vector3(0, -12, -20)), ("lib", 4, new Vector3(-10, .8f, -5.4f), new Vector3(-15, .6f, -5.6f)) })
        {
            if (z.zones[zone].from >= 0) z.Enter(z.zones[zone].from); z.Enter(zone); foreach (var v in Object.FindObjectsByType<VisibleInside>(FindObjectsInactive.Include, FindObjectsSortMode.None)) v.Refresh(e);
            float indoor = z.zones[zone].sunless ? 1 : .5f; time.Show(17.25f, indoor); var d = Shot("d_" + n, e, to).Average(c => c.grayscale); time.Show(1, indoor); Debug.Log($"TIME {n} brightness by day {d:F3}, at night {Shot("n_" + n, e, to).Average(c => c.grayscale):F3}");
        }
        z.Enter(-1);
        float last = -1; Vector3 dir0 = Vector3.zero; float jump = 0, turn = 0; string at = "";
        for (float h = 0; h <= 24; h += 1 / 60f) { time.Show(h, 0); var s = time.sun; if (last >= 0) { if (Mathf.Abs(s.intensity - last) > jump) { jump = Mathf.Abs(s.intensity - last); at = $"{h:F2}"; } if (s.intensity > .03f) turn = Mathf.Max(turn, Vector3.Angle(dir0, s.transform.forward)); } last = s.intensity; dir0 = s.transform.forward; if (s.transform.forward.y > .02f && s.intensity > .1f) Debug.Log($"TIME light from below at {h:F2}"); }
        Debug.Log($"TIME biggest change of light in a minute {jump:F3} at {at}, biggest turn while lit {turn:F2} deg");
    }
    public static void Play() { EditorSceneManager.OpenScene("Assets/Scenes/Island.unity"); SessionState.SetBool("TimeCheck", true); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume()
    {
        if (!SessionState.GetBool("TimeCheck", false)) return; int frames = 0;
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying || ++frames < 200) return;
            var t = Object.FindFirstObjectByType<TimeOfDay>(); Debug.Log($"PLAY frame {Time.frameCount} time {Time.time:F1}s hour {t.hour:F2} computer {System.DateTime.Now:HH:mm} sun {t.sun.intensity:F2} enabled {t.sun.enabled} fog {RenderSettings.fogColor} player {Camera.main.transform.position:F1}");
            EditorApplication.Exit(0);
        };
    }
}
