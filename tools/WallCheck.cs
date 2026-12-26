using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Lists every place outdoors where the walking capsule is stopped, with the colliders responsible. check_walls.py then keeps those with nothing visible.
public static class WallCheck
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity"); var zones = Object.FindFirstObjectByType<UndergroundZones>(); zones.Apply(zones.hideOutside, new GameObject[0]); Physics.SyncTransforms();
        var b = Object.FindFirstObjectByType<CharacterController>(); var I = System.Globalization.CultureInfo.InvariantCulture;
        for (int i = 0; i < 60; i++) b.Move(Vector3.down * .03f);
        (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.x / .5f), Mathf.RoundToInt(p.y / .8f), Mathf.RoundToInt(p.z / .5f));
        var seen = new HashSet<(int, int, int)> { Key(b.transform.position) }; var queue = new Queue<Vector3>(); queue.Enqueue(b.transform.position);
        var lines = new List<string>(); var clock = System.Diagnostics.Stopwatch.StartNew();
        while (queue.Count > 0 && clock.Elapsed.TotalSeconds < 25)
        {
            var p = queue.Dequeue();
            for (int a = 0; a < 8; a++)
            {
                b.enabled = false; b.transform.position = p; b.enabled = true;
                var d = Quaternion.Euler(0, a * 45, 0) * Vector3.forward; float len = a % 2 == 0 ? .5f : .707f;
                for (int i = 0; i < 12; i++) b.Move(d * len / 12 + Vector3.down * .03f);
                for (int i = 0; i < 20 && !b.isGrounded; i++) b.Move(Vector3.down * .3f);
                var q = b.transform.position; float gone = Vector3.Dot(q - p, d);
                if (gone < len * .5f)
                {
                    var c = q + b.center + d * .12f;
                    var hit = Physics.OverlapCapsule(c + Vector3.up * .21f, c - Vector3.up * .1f, b.radius).Where(x => x != b).Select(x => x.name).Distinct().ToArray();
                    if (hit.Length > 0) lines.Add(string.Format(I, "{0:F2} {1:F2} {2:F2} {3:F3} {4:F3} {5}", q.x, q.y, q.z, d.x, d.z, string.Join("|", hit).Replace(' ', '_')));
                }
                if (!b.isGrounded || q.y < p.y - 3 || q.y < -7.6f || seen.Contains(Key(q))) continue;
                seen.Add(Key(q)); queue.Enqueue(q);
            }
        }
        // Round the ship basin both ways, then down the path to the shore.
        foreach (var way in new[]{1, -1, 0})
        {
            var pts = way == 0 ? new[]{new Vector3(9.5f,0,-3), new Vector3(14,0,-2.5f), new Vector3(20,0,-1), new Vector3(26,0,0), new Vector3(31,0,2.5f), new Vector3(34,0,2.8f)}
                : Enumerable.Range(0, 17).Select(i => new Vector3(6 - 2.4f * Mathf.Cos(i * way * Mathf.PI / 8), 0, -3.7f + 2.4f * Mathf.Sin(i * way * Mathf.PI / 8))).ToArray();
            var s0 = seen.Count; b.enabled = false; b.transform.position = pts[0] + Vector3.up * .5f; b.enabled = true; for (int i = 0; i < 200 && !b.isGrounded; i++) b.Move(Vector3.down * .03f);
            int k = 1, stuck = 0; string log = "";
            while (k < pts.Length && stuck < 30)
            {
                var p = b.transform.position; var d = pts[k] - p; d.y = 0; if (d.magnitude < .3f) { k++; stuck = 0; continue; }
                b.Move(d.normalized * .04f + Vector3.down * .04f); if ((b.transform.position - p).magnitude > .012f) { stuck = 0; continue; }
                stuck++; if (stuck == 30) { var c = b.transform.position + b.center + d.normalized * .12f; log = $" STOPPED at {b.transform.position:F2} by " + string.Join(", ", Physics.OverlapCapsule(c + Vector3.up * .21f, c - Vector3.up * .1f, b.radius).Where(x => x != b).Select(x => x.name).Distinct()); }
            }
            Debug.Log($"WALK {(way == 0 ? "path to shore" : "round basin " + way)}: {k}/{pts.Length}{log}");
        }
        File.WriteAllLines(System.Environment.GetEnvironmentVariable("ISLAND_CHECK_OUT") + "/walls.txt", lines);
        Debug.Log($"WALLS cells {seen.Count} blocked {lines.Count} left {queue.Count}");
    }
}
