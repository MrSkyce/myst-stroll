using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class RouteCheck
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        var doors = Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
        var b = Object.FindFirstObjectByType<CharacterController>();
        var zones = Object.FindFirstObjectByType<UndergroundZones>(); var dir = System.Environment.GetEnvironmentVariable("ISLAND_CHECK_OUT");
        var w = new[]{V(-12.5f,.3f,-5.4f), V(-14.6f,0,-5.65f), V(-16.2f,0,-5.8f), V(-18,0,-5.9f), V(-20.6f,0,-6.1f), V(-24,0,-3.4f), V(-27.5f,0,-3.4f), V(-31,0,-3.7f)};
        foreach (var open in new[]{1f})
        {
            foreach (var d in doors) if (d.group == "library-secret") d.SetPose(open);
            Physics.SyncTransforms();
            foreach (var r in new[]{w, w.Reverse().ToArray()})
            {
                if (open == 0) r[0].y = .6f; b.enabled = false; b.transform.position = V(r[0].x, .6f, r[0].z); b.enabled = true;
                for (int i = 0; i < 40; i++) b.Move(Vector3.down * .03f);
                Debug.Log($"ROUTE open={open} start {b.transform.position:F2}"); int k = 1, stuck = 0;
                while (k < r.Length)
                {
                    var p = b.transform.position; var d = r[k] - p; d.y = 0; zones.Enter(zones.Next(zones.Current, p));
                    if (d.magnitude < .25f) { Debug.Log($"ROUTE   reached {r[k].x} at {p:F2} nearestDoor {doors.Where(x => x.group == "library-secret").Min(x => x.Distance(p)):F1}"); k++; continue; }
                    b.Move(d.normalized * .04f + Vector3.down * .04f);
                    if ((b.transform.position - p).magnitude > .012f) { stuck = 0; continue; }
                    if (++stuck < 20) continue;
                    var c = p + b.center + d.normalized * .1f;
                    Debug.Log($"ROUTE   BLOCKED at {p:F2} before {r[k].x} by " + string.Join(", ", Physics.OverlapCapsule(c + Vector3.up * .21f, c - Vector3.up * .15f, .32f).Where(x => x != b).Select(x => x.name).Distinct().Take(8))); break;
                }
            }
        }
        b.enabled = false;
        var cam = Camera.main; cam.depthTextureMode |= DepthTextureMode.Depth; QualitySettings.pixelLightCount = 12;
        var views = new (string, Vector3, Vector3)[]{ ("tree", V(22,-3.8f,-1), V(14,-2.5f,4)), ("dome", V(-12.8f,.5f,5), V(-13.2f,6,5.8f)), ("walk", V(-5.5f,-.9f,-12), V(-16,-2.2f,-16)), ("walk2", V(-12.5f,-.9f,-14), V(-24,0,-24)),
            ("sea", V(-6,-3,-19), V(-14,-9,-30)), ("sea2", V(-32,2,14), V(-50,-9,-15)), ("shore", V(3,-2.5f,-18), V(3,-8.5f,-25)), ("control", V(-2.6f,-12.2f,-8.9f), V(-12,-13,-16)), ("imager", V(0,-11.5f,-13.5f), V(0,-12,-20)),
            ("elevator", V(-31.5f,.6f,-3.6f), V(-37,1.2f,-4.2f)), ("cabin", V(12.2f,-3,11.5f), V(8,-3,6)), ("dockstairs", V(.13f,-5.2f,16.8f), V(.13f,-6.3f,5)) };
        foreach (var (n, from, to) in views)
        {
            zones.Enter(n == "stairs up" || n == "control" ? 1 : n == "imager" ? 3 : n == "dockstairs" ? 2 : n == "tunnel" ? 0 : zones.Next(-1, from)); foreach (var v in Object.FindObjectsByType<VisibleInside>(FindObjectsSortMode.None)) v.Refresh(from);
            if (n == "elevator") foreach (var v in Object.FindObjectsByType<VisibleInside>(FindObjectsSortMode.None)) Debug.Log($"TOWER {v.name} children {v.transform.childCount} active {v.GetComponentsInChildren<MeshRenderer>().Length} zone {zones.Current}");
            cam.transform.SetPositionAndRotation(from + Vector3.up * .76f, Quaternion.LookRotation(to - from - Vector3.up * .76f));
            foreach (var l in GameObject.Find("Lights").GetComponentsInChildren<Light>(true)) l.enabled = Vector3.Distance(l.transform.position, from) < l.range + 6;
            var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(960, 540, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); t.Apply();
            System.IO.File.WriteAllBytes($"{dir}/v_{n}.png", t.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
        }
    }
}
