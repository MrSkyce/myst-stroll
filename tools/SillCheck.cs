using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Height of the player while crossing each doorway, to spot hops.
public static class SillCheck
{
    static Vector3 V(float x, float z) => new Vector3(x, 0, z);
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) if (d.group != "library" && d.group != "elevator") d.SetPose(1);
        var zones = Object.FindFirstObjectByType<UndergroundZones>(); zones.Apply(zones.hideOutside, new GameObject[0]); Physics.SyncTransforms();
        var b = Object.FindFirstObjectByType<CharacterController>(); var x = b.GetComponent<ExplorerController>(); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(ExplorerController).GetField("body", F).SetValue(x, b); var settle = typeof(ExplorerController).GetMethod("Settle", F); var lag = typeof(ExplorerController).GetField("lag", F);
        foreach (var (n, y, w) in new (string, float, Vector3[])[] {
            ("cabin", -2.5f, new[]{V(20.5f,6.7f), V(16.5f,7.2f)}), ("planetarium", 1f, new[]{V(-8.2f,4), V(-10.5f,5.8f)}), ("library", .6f, new[]{V(-6,-4.8f), V(-10.5f,-5.2f)}),
            ("hut", -2.6f, new[]{V(19.6f,-5.9f), V(18.4f,-9.6f)}), ("rocket", 0f, new[]{V(-24.4f,-24.6f), V(-27.5f,-25.8f)}), ("dock", -5f, new[]{V(.13f,17), V(.13f,13)}) })
            foreach (var r in new[]{w, w.Reverse().ToArray()})
            {
                b.enabled = false; b.transform.position = new Vector3(r[0].x, y, r[0].z); b.enabled = true; b.Move(Vector3.down * .01f); for (int i = 0; i < 200 && !b.isGrounded; i++) b.Move(Vector3.down * .03f);
                string log = ""; float worst = 0; lag.SetValue(x, 0f); int stuck = 0;
                while (stuck < 20)
                {
                    zones.Enter(zones.Next(zones.Current, b.transform.position));
                    var p = b.transform.position; var d = r[1] - p; d.y = 0; if (d.magnitude < .2f) break;
                    float eye = p.y + (float)lag.GetValue(x); b.Move(d.normalized * .04f + Vector3.down * .017f); settle.Invoke(x, new object[]{p.y, .0167f}); worst = Mathf.Max(worst, Mathf.Abs(b.transform.position.y + (float)lag.GetValue(x) - eye)); var q = b.transform.position; stuck = (q - p).magnitude < .012f ? stuck + 1 : 0;
                    if (Mathf.Abs(q.y - p.y) > .03f) { Physics.Raycast(q + Vector3.down * .5f + d.normalized * .1f, Vector3.down, out var h, 1.5f, ~0, QueryTriggerInteraction.Ignore); log += $" {q.y - p.y:+0.00;-0.00}@({q.x:F1},{q.z:F1})[{h.collider?.name}]"; }
                }
                Debug.Log($"SILL {n}{(r == w ? " in " : " out")} {(stuck >= 20 ? "STUCK at " + b.transform.position.ToString("F1") : "ok")} eye moves at most {worst:F2} m per frame:{log}"); zones.Enter(-1);
            }
    }
}
