using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Tools for looking at places: LOOK file lines "name hour zone ex ey ez tx ty tz [fov]" ; "pose group value" ; "turn landmark" ; "stars 1" (planetarium dark) ; "ray x y z" ; "names x y z r".
public static class Look
{
    public static void Build() { IslandBuilder.Build(); Run(); }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity"); var dir = System.Environment.GetEnvironmentVariable("ISLAND_CHECK_OUT"); var cam = Camera.main; QualitySettings.pixelLightCount = 12; cam.depthTextureMode |= DepthTextureMode.Depth;
        var z = Object.FindFirstObjectByType<UndergroundZones>(); var time = Object.FindFirstObjectByType<TimeOfDay>(); time.Prepare(); var lamps = GameObject.Find("Lights").GetComponentsInChildren<Light>(true); var vis = Object.FindObjectsByType<VisibleInside>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None); var inv = System.Globalization.CultureInfo.InvariantCulture;
        z.Apply(z.hideOutside, new GameObject[0], true);
        foreach (var line in System.IO.File.ReadAllLines(System.Environment.GetEnvironmentVariable("LOOK")))
        {
            var w = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); if (w.Length < 2) continue; float F(int i) => float.Parse(w[i], inv); Vector3 V(int i) => new Vector3(F(i), F(i + 1), F(i + 2));
            if (w[0] == "pose") { foreach (var d in doors) if (d.group == w[1]) d.SetPose(F(2)); Physics.SyncTransforms(); continue; }
            if (w[0] == "stars") { var pl = Object.FindFirstObjectByType<Planetarium>(); float v = F(1); foreach (var l in pl.lamps) l.intensity *= 1 - v; pl.Show(v, 1); continue; }
            if (w[0] == "turn") { Object.FindFirstObjectByType<TurningTower>().Show(Object.FindFirstObjectByType<TurningTower>().aims[(int)F(1)]); Physics.SyncTransforms(); continue; }
            if (w[0] == "zone") { int q = (int)F(1); if (q >= 0 && z.zones[q].from >= 0) z.Enter(z.zones[q].from); z.Enter(q); foreach (var v in vis) v.Refresh(w.Length > 4 ? V(2) : Vector3.zero); Physics.SyncTransforms(); continue; }
            if (w[0] == "ray") { Debug.Log($"RAY {V(1):F2}: " + string.Join(" ", Physics.RaycastAll(V(1), Vector3.down, 40).OrderBy(h => h.distance).Take(8).Select(h => $"{h.point.y:F2}:{h.collider.name}"))); continue; }
            if (w[0] == "see") // everything visible along a line, from the visual meshes
            {
                Vector3 a = V(1), b = V(4); var ray = new Ray(a, b - a); var got = new System.Collections.Generic.List<(float, string)>(); float len = Vector3.Distance(a, b);
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (!r.enabled || r.forceRenderingOff || !r.bounds.IntersectRay(ray, out var bd) || bd > len) continue; var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; bool q = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; if (c.Raycast(ray, out var h, len)) got.Add((h.distance, r.name + "/" + r.sharedMaterial.name)); Physics.queriesHitBackfaces = q; Object.DestroyImmediate(c); }
                Debug.Log($"SEE {a:F1}>{b:F1}: " + string.Join(" ", got.OrderBy(g => g.Item1).Take(12).Select(g => $"{g.Item1:F2}:{g.Item2}"))); continue;
            }
            if (w[0] == "side") { Debug.Log($"SIDE {V(1):F2}: " + string.Join(" ", Enumerable.Range(0, 16).Select(i => { var q = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward; return Physics.Raycast(V(1), q, out var h, 15) ? $"{i * 22.5f:F0}:{h.distance:F1}:{h.collider.name}" : $"{i * 22.5f:F0}:-"; }))); continue; }
            if (w[0] == "names") { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => Vector3.Distance(r.bounds.center, V(1)) < F(4)).OrderBy(r => r.name).Take(60)) Debug.Log($"NAME {r.name} {r.bounds.center:F2} {r.bounds.size:F2} {(r.enabled && r.gameObject.activeInHierarchy ? "" : "off")}"); continue; }
            int zone = (int)F(2); Vector3 e = V(3), to = V(6); if (zone != z.Current) { if (zone >= 0 && z.zones[zone].from >= 0) z.Enter(z.zones[zone].from); z.Enter(zone); } foreach (var v in vis) v.Refresh(e);
            time.Show(F(1), zone < 0 ? 0 : z.zones[zone].sunless ? 1 : .5f, zone >= 0 && z.zones[zone].closed ? 1 : 0); foreach (var f in Object.FindObjectsByType<FacesPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) f.Face(e); foreach (var d in Object.FindObjectsByType<DateDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.None)) d.Show(System.DateTime.Today, (int)(F(1) * 60)); cam.fieldOfView = w.Length > 9 ? F(9) : 60; cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(to - e)); var near = lamps.OrderBy(l => Vector3.Distance(e, l.transform.position) - l.range).Take(40).ToArray(); foreach (var l in lamps) l.enabled = near.Contains(l);
            var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(960, 540, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); t.Apply(); System.IO.File.WriteAllBytes($"{dir}/v_{w[0]}.png", t.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }
    }
}
