using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Plays the scene and acts as the player would. PLAY: a file with one action a line:
/// at x y z | zone n | walk x z | use | wait seconds | look x y z [picture] | hour h | where text
public static class PlayCheck
{
    public static void Build() { IslandBuilder.Build(); Run(); }
    public static void Run() { EditorSceneManager.OpenScene("Assets/Scenes/Island.unity"); SessionState.SetBool("PlayCheck", true); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume()
    {
        if (!SessionState.GetBool("PlayCheck", false)) return; bool started = false; int frames = 0;
        EditorApplication.update += () => { if (!EditorApplication.isPlaying || started || ++frames < 20 || ExplorerController.Player == null) return; started = true; Time.captureFramerate = 50; ExplorerController.Player.StartCoroutine(Act()); };
    }
    static IEnumerator Act()
    {
        var p = ExplorerController.Player; var body = p.GetComponent<CharacterController>(); var inv = System.Globalization.CultureInfo.InvariantCulture; var zones = Object.FindFirstObjectByType<UndergroundZones>(); var time = Object.FindFirstObjectByType<TimeOfDay>(); var dir = System.Environment.GetEnvironmentVariable("ISLAND_CHECK_OUT"); time.followClock = false; time.hour = 15;
        foreach (var line in System.IO.File.ReadAllLines(System.Environment.GetEnvironmentVariable("PLAY")))
        {
            var w = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); if (w.Length == 0 || w[0][0] == '#') continue; float F(int i) => float.Parse(w[i], inv);
            if (w[0] == "at") { body.enabled = false; p.transform.position = new Vector3(F(1), F(2), F(3)); body.enabled = true; for (int i = 0; i < 40; i++) yield return null; }
            if (w[0] == "zone") { int q = (int)F(1); if (q >= 0 && zones.zones[q].from >= 0) zones.Enter(zones.zones[q].from); zones.Enter(q); Physics.SyncTransforms(); }
            if (w[0] == "hour") time.hour = F(1);
            if (w[0] == "wait") for (float t = 0; t < F(1); t += Time.deltaTime) yield return null;
            if (w[0] == "walk")
            {
                var to = new Vector3(F(1), 0, F(2)); float best = 1e9f, since = 0, low = 1e9f, high = -1e9f; Vector3 d;
                while (true) { d = to - p.transform.position; d.y = 0; if (d.magnitude < .15f || since > 1.2f) break; if (d.magnitude < best - .02f) { best = d.magnitude; since = 0; } else since += Time.deltaTime; body.Move(d.normalized * 2.5f * Time.deltaTime); low = Mathf.Min(low, p.transform.position.y); high = Mathf.Max(high, p.transform.position.y); yield return null; }
                string by = d.magnitude < .15f ? "" : " by " + string.Join(",", Physics.OverlapCapsule(p.transform.position + Vector3.down * .4f + d.normalized * .2f, p.transform.position + Vector3.up * .5f + d.normalized * .2f, .35f).Where(c => c != body).Select(c => c.name).Take(5));
                Debug.Log($"ACT {line}: {(d.magnitude < .15f ? "ok" : "STUCK")} at {p.transform.position:F2} height {low:F2}..{high:F2} zone {zones.Current}{by}");
            }
            if (w[0] == "use") { var u = Usable.Nearest(p.view.position, p.reach); Debug.Log($"ACT use {(u == null ? "NOTHING" : u.name + ": " + u.Prompt)} from {p.transform.position:F2}"); if (u != null) u.Use(); yield return null; }
            if (w[0] == "where") Debug.Log($"ACT {line}: {p.transform.position:F2} grounded {body.isGrounded} zone {zones.Current} near {Usable.Nearest(p.view.position, p.reach)?.Prompt} on {(Physics.Raycast(p.transform.position, Vector3.down, out var under, 1.4f) ? under.collider.name + (Door.Carries(under.transform) ? " (moves)" : "") : "nothing")}");
            if (w[0] == "look" || w[0] == "shot") // shot picture: what the player sees
            {
                if (w[0] == "look") p.view.rotation = Quaternion.LookRotation(new Vector3(F(1), F(2), F(3)) - p.view.position); if (w[0] == "look" && w.Length < 5) continue; yield return null; yield return null;
                var cam = p.view.GetComponent<Camera>(); var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(960, 540, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); t.Apply(); System.IO.File.WriteAllBytes($"{dir}/v_{w[w.Length - 1]}.png", t.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
            }
        }
        Debug.Log("ACT end"); EditorApplication.Exit(0);
    }
}
