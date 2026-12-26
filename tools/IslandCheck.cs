using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Batch check: renders views and walks the player capsule. Output folder: env ISLAND_CHECK_OUT.
public static class IslandCheck
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        var dir = System.Environment.GetEnvironmentVariable("ISLAND_CHECK_OUT");
        var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        Debug.Log($"CHECK renderers {rs.Length} enabled {rs.Count(r => r.enabled)} nullMaterials {rs.Count(r => r.enabled && r.sharedMaterials.Any(m => m == null))} colorSpace {PlayerSettings.colorSpace} gpu {SystemInfo.graphicsDeviceName}");
        foreach (var g in rs.Where(r => r.enabled).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().GroupBy(m => m.shader.name + " supported=" + m.shader.isSupported))
            Debug.Log($"CHECK shader {g.Key}: {g.Count()}");
        foreach (var r in rs.Where(r => r.sharedMaterial != null && r.sharedMaterial.name == "Terrain"))
        {
            var me = r.GetComponent<MeshFilter>().sharedMesh; var uv = me.uv; var co = me.colors;
            Debug.Log($"CHECK terrain {r.name} uv {uv.Length} {(uv.Length > 0 ? uv.Min(x => x.x) : 0)}..{(uv.Length > 0 ? uv.Max(x => x.x) : 0)} colors {co.Length} tangents {me.tangents.Length} layer {r.sharedMaterial.GetTexture("_Layer2")}");
        }
        Debug.Log($"CHECK colliders without mesh {Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Count(c => c.sharedMesh == null)}");

        var body = Object.FindFirstObjectByType<CharacterController>();
        Physics.SyncTransforms();
        var start = body.transform.position;
        Drop(body);
        Debug.Log($"CHECK drop {start} -> {body.transform.position} grounded {body.isGrounded}");
        var ground = body.transform.position;
        for (int a = 0; a < 360; a += 45)
        {
            body.enabled = false; body.transform.position = ground; body.enabled = true;
            var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            for (int i = 0; i < 240; i++) body.Move(d * .05f + Vector3.down * .05f);
            Debug.Log($"CHECK walk {a} -> {body.transform.position} moved {Vector3.Distance(ground, body.transform.position):F1}");
        }
        Debug.Log($"CHECK tower groups {Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "MystTower")}");
        foreach (var q in new[] { new Vector3(-10, -2.8f, 12), new Vector3(-18, -2.8f, 12), new Vector3(1, -2.8f, 12), new Vector3(0, -12, -12), new Vector3(7, -12, -14), new Vector3(-17, -17, -19), new Vector3(46.4f, -2.8f, 5.6f) })
        {
            body.enabled = false; body.transform.position = q; body.enabled = true; Drop(body);
            Debug.Log($"CHECK floor {q} -> {body.transform.position} grounded {body.isGrounded}");
        }
        body.enabled = false; body.transform.position = ground;

        var cam = Camera.main;
        cam.depthTextureMode |= DepthTextureMode.Depth;
        foreach (var l in GameObject.Find("Lights").GetComponentsInChildren<Light>()) l.enabled = false;
        for (int a = 0; a < 360; a += 90) Shot(cam, ground, Quaternion.Euler(0, a, 0), $"{dir}/start_{a}.png");
        var from = new Vector3(75, 45, 75);
        Shot(cam, from, Quaternion.LookRotation(-from), dir + "/aerial.png");
        var v = Object.FindFirstObjectByType<VisibleInside>();
        v.Refresh(new Vector3(-26, .6f, -3.4f)); Debug.Log($"CHECK tower shown from passage {v.transform.GetChild(0).gameObject.activeSelf}");
        v.Refresh(Vector3.zero); Debug.Log($"CHECK tower shown outside {v.transform.GetChild(0).gameObject.activeSelf}");
        from = new Vector3(44, 30, 40);
        Shot(cam, from, Quaternion.LookRotation(new Vector3(-6, -4, 0) - from), dir + "/close.png");
        Shot(cam, new Vector3(-4, -1, 5), Quaternion.Euler(8, 60, 0), dir + "/ground.png");
        from = new Vector3(45, -3, 45);
        Shot(cam, from, Quaternion.LookRotation(new Vector3(0, 2, 0) - from), dir + "/sea.png");
    }

    static void Drop(CharacterController b) { for (int i = 0; i < 100; i++) b.Move(Vector3.down * .05f); }

    static void Shot(Camera cam, Vector3 p, Quaternion r, string path)
    {
        cam.transform.SetPositionAndRotation(p, r);
        var rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(960, 540, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
}
