using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Flood-fills the island by walking the real player capsule from the start, without jumping. Env STEP = step height.
public static class ReachCheck
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        Physics.SyncTransforms();
        var b = Object.FindFirstObjectByType<CharacterController>();
        var env = System.Environment.GetEnvironmentVariable("STEP");
        if (!string.IsNullOrEmpty(env)) b.stepOffset = float.Parse(env, System.Globalization.CultureInfo.InvariantCulture);
        foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) if (System.Environment.GetEnvironmentVariable("OPEN") == "1" && d.group != "library" && d.group != "elevator") d.SetPose(1);
        Physics.SyncTransforms();
        const float cell = .5f;
        (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.x / cell), Mathf.RoundToInt(p.y / .8f), Mathf.RoundToInt(p.z / cell));
        var zones = Object.FindFirstObjectByType<UndergroundZones>(); var seen = new Dictionary<(int, (int, int, int)), Vector3>(); var queue = new Queue<(int, Vector3)>(); var falls = new List<(Vector3, Vector3, int)>(); var from = new Dictionary<Vector3, Vector3>(); var overboard = new List<(Vector3, Vector3)>();
        b.enabled = false; b.enabled = true;
        for (int i = 0; i < 60; i++) b.Move(Vector3.down * .03f);
        zones.Apply(zones.hideOutside, new GameObject[0]); queue.Enqueue((-1, b.transform.position)); seen[(-1, Key(b.transform.position))] = b.transform.position;
        var ladders = Object.FindObjectsByType<Ladder>(FindObjectsSortMode.None);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (queue.Count > 0 && clock.Elapsed.TotalSeconds < 30)
        {
            var (zone, p) = queue.Dequeue(); zones.Enter(zone);
            foreach (var l in ladders) foreach (var (e, o) in new[] { (l.transform.TransformPoint(l.path[0]), l.transform.TransformPoint(l.path[l.path.Length - 1])), (l.transform.TransformPoint(l.path[l.path.Length - 1]), l.transform.TransformPoint(l.path[0])) }) if (Vector3.Distance(p, e) < 1.5f && !seen.ContainsKey((zone, Key(o)))) { seen[(zone, Key(o))] = o; from[o] = p; queue.Enqueue((zone, o)); }
            for (int a = 0; a < 8; a++)
            {
                b.enabled = false; b.transform.position = p; b.enabled = true;
                var d = Quaternion.Euler(0, a * 45, 0) * Vector3.forward * (a % 2 == 0 ? cell : cell * 1.414f) / 12;
                for (int i = 0; i < 12; i++) b.Move(d + Vector3.down * .03f);
                for (int i = 0; i < 40 && !b.isGrounded; i++) b.Move(Vector3.down * .5f);
                var q = b.transform.position;
                if (!b.isGrounded || q.y < p.y - 3) { falls.Add((p, q, zone)); continue; }
                if (zone < 0 && zones.Next(zone, q) < 0 && q.y < -7.6f && p.y > -7.6f && Mathf.Abs(q.y - p.y) < 1) continue; // into the sea
                if (zone < 0 && zones.Next(zone, q) < 0 && q.y < -7.6f && p.y > -7.6f) { overboard.Add((p, q)); continue; } // off an edge into the sea, from where all of the sea floor would follow
                int z = zones.Next(zone, q);
                if (seen.ContainsKey((z, Key(q)))) continue;
                seen[(z, Key(q))] = q; from[q] = p; queue.Enqueue((z, q));
            }
        }
        string Under(Vector3 p) => Physics.SphereCast(p, .2f, Vector3.down, out var h, 1.5f) ? h.collider.name : "?";
        if (overboard.Count > 0) { var p = overboard[0].Item1; var way = ""; for (int i = 0; i < 24; i++) { way = $"{p:F1}{Under(p)} > " + way; if (!from.TryGetValue(p, out p)) break; } Debug.Log("OVERBOARD way: " + way); }
        foreach (var g in overboard.GroupBy(o => (Mathf.Round(o.Item1.x / 2), Mathf.Round(o.Item1.z / 2))).OrderByDescending(g => g.Count()).Take(25)) Debug.Log($"OVERBOARD x{g.Count()} from {g.First().Item1:F1} to {g.First().Item2:F1}");
        Debug.Log($"REACH step={b.stepOffset} cells {seen.Count} left {queue.Count} time {clock.Elapsed.TotalSeconds:F0}s");
        foreach (var g in seen.GroupBy(c => c.Key.Item1)) Debug.Log($"REACH zone {g.Key} cells {g.Count()} x {g.Min(c => c.Value.x):F1}..{g.Max(c => c.Value.x):F1} y {g.Min(c => c.Value.y):F1}..{g.Max(c => c.Value.y):F1} z {g.Min(c => c.Value.z):F1}..{g.Max(c => c.Value.z):F1}");
        // Who stops the capsule around the deepest tunnel cells?
        foreach (var (zone, box) in new[]{(1, new Bounds(new Vector3(8, -9, -9), new Vector3(20, 14, 10))), (3, new Bounds(new Vector3(0, -9, -6), new Vector3(4, 12, 30)))})
        {
            zones.Enter(zone);
            foreach (var p in seen.Where(c => c.Key.Item1 == zone && box.Contains(c.Value)).Select(c => c.Value).OrderBy(c => c.y).Take(4))
            {
                var c = p + b.center;
                Debug.Log($"EDGE zone {zone} {p:F1}: " + string.Join(", ", Physics.OverlapCapsule(c + Vector3.up * .3f, c - Vector3.up * .05f, .6f).Where(x => x != b).Select(x => x.transform.parent.name + "/" + x.name).Distinct()));
            }
        }
        zones.Enter(-1);
        foreach (var (n, x, y, w) in new[]{("landing",-10f,-3f,12f),("gears",-29f,1.7f,16f),("plaza",-3.5f,-1f,1f),("library door",-6.4f,.1f,-4.9f),("library inside",-12f,0f,-5.5f),("planetarium door",-8.5f,0f,3.9f),("planetarium inside",-12f,0f,6.7f),("big tree",12.6f,-2f,14f),("cabin inside",15.5f,-3.2f,7.2f),("rocket",-25f,-.5f,-25f),("generator hut",18f,-4f,-9.5f),("clock shore",33f,-7f,3f),("underground room",0f,-12f,-14f),("tower interior",-37f,.3f,-4f),("library passage",-22f,.3f,-5f),("ship cabin",.7f,-6.9f,24f),("clock inside",46f,-6.8f,5.6f),("rocket inside",-27.5f,-.6f,-25.5f),("generator control",-2.3f,-12.6f,-8.6f),("tunnel",5f,-10.8f,-6f),("tunnel top",15f,-6f,-11.3f),("dock stairs",.1f,-6.7f,3f)})
        {
            var near = seen.Values.OrderBy(v => (v - new Vector3(x, y, w)).sqrMagnitude).First();
            Debug.Log($"REACH {n}: {((near - new Vector3(x, y, w)).magnitude < 1.8f ? "yes" : "NO")} nearest {near:F1}");
        }
        foreach (var g in falls.Where(f => f.Item2.y < -9.5f).GroupBy(f => (Mathf.RoundToInt(f.Item1.x / 3), Mathf.RoundToInt(f.Item1.z / 3))).OrderByDescending(g => g.Count()).Take(12))
            Debug.Log($"FALL zone {g.First().Item3} x{g.Count()} from {g.First().Item1:F1} to {g.First().Item2:F1}");
    }
}
