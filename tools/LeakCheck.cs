using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Lamps whose light goes through walls and shows on surfaces that can be seen from outdoors.
public static class LeakCheck
{
    /// Every surface along the ray, including several of one object (the inside and the outside of a wall).
    static System.Collections.Generic.IEnumerable<(RaycastHit, float)> Hits(Vector3 p, Vector3 d, float range)
    {
        float t = 0;
        for (int i = 0; i < 30 && Physics.Raycast(p + d * t, d, out var h, range - t); i++) { t += h.distance; yield return (h, t); t += .002f; if (t >= range) break; }
    }

    /// Sees the sky, straight up or slantwise: walls sheltered by a roof count too.
    static bool Outdoors(Vector3 p, Vector3 n)
    {
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6; var d = i == 0 ? new Vector3(.1f, 1, .07f) : new Vector3(Mathf.Cos(a), .35f, Mathf.Sin(a)).normalized;
            if (Vector3.Dot(d, n) > .1f && !Physics.Raycast(p, d, 80)) return true;
        }
        return false;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var z = Object.FindFirstObjectByType<UndergroundZones>(); z.Apply(z.hideOutside, new GameObject[0], true);
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) c.enabled = false;
        var lamps = GameObject.Find("Lights").GetComponentsInChildren<Light>(true).Where(l => l.intensity > 0).ToArray();
        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r.forceRenderingOff || r.name == "Sea" || r.sharedMaterials.Any(m => m == null || m.renderQueue >= 2450)) continue;
            r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; n++;
        }
        Physics.queriesHitBackfaces = true; Physics.SyncTransforms();
        Debug.Log($"LEAKS {lamps.Length} lamps, {n} surfaces, {clock.Elapsed.TotalSeconds:F0}s");
        const int rays = 400;
        foreach (var l in lamps)
        {
            Vector3 p = l.transform.position; float direct = 0, leak = 0; var where = new System.Collections.Generic.Dictionary<string, float>();
            for (int i = 0; i < rays; i++)
            {
                float y = 1 - 2 * (i + .5f) / rays, a = i * 2.399963f, s = Mathf.Sqrt(1 - y * y); var d = new Vector3(s * Mathf.Cos(a), y, s * Mathf.Sin(a));
                if (l.type == LightType.Spot && Vector3.Angle(d, l.transform.forward) > l.spotAngle / 2) continue;
                bool first = true;
                foreach (var (h, distance) in Hits(p, d, l.range))
                {
                    float x = distance / l.range, w = l.intensity * Mathf.Max(0, -Vector3.Dot(h.normal, d)) * (1 - x) / (1 + 25 * x * x);
                    if (w > .02f && Outdoors(h.point + h.normal * .03f, h.normal))
                    {
                        if (first) direct += w; else { leak += w; where.TryGetValue(h.collider.name, out var o); where[h.collider.name] = o + w; }
                    }
                    first = false;
                }
            }
            if (leak > .5f) Debug.Log($"LEAK {leak:F1} direct {direct:F1} {l.name} {p:F1} {l.type} range {l.range:F1} int {l.intensity:F1} zone {z.Next(z.Next(-1, p), p)} on {string.Join(", ", where.OrderByDescending(k => k.Value).Take(3).Select(k => $"{k.Key} {k.Value:F1}"))}");
        }
        Debug.Log($"LEAKS done {clock.Elapsed.TotalSeconds:F0}s");
    }
}
