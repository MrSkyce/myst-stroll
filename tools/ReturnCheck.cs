using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
/// Walks down into both caves and back up, switching zones as in play.
public static class ReturnCheck
{
    static Vector3 V(float x, float z) => new Vector3(x, 0, z);
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) if (d.group != "library" && d.group != "elevator") d.SetPose(1);
        var zones = Object.FindFirstObjectByType<UndergroundZones>(); zones.Apply(zones.hideOutside, new GameObject[0]); Physics.SyncTransforms();
        var b = Object.FindFirstObjectByType<CharacterController>();
        foreach (var (n, y, w) in new (string, float, Vector3[])[] {
            ("generator", -2.9f, new[]{V(19,-10.2f), V(17.4f,-10.6f), V(14,-11.3f), V(11,-11.3f), V(9.6f,-7.6f), V(7,-5.4f), V(3,-6.5f), V(-1.9f,-8.6f)}),
            ("dock room", -5f, new[]{V(.13f,16.8f), V(.13f,12), V(.13f,3), V(.13f,-3), V(.13f,-9), V(.13f,-13)}) })
        {
            b.enabled = false; b.transform.position = new Vector3(w[0].x, y, w[0].z); b.enabled = true; for (int i = 0; i < 80 && !b.isGrounded; i++) b.Move(Vector3.down * .03f);
            string log = "";
            foreach (var r in new[]{w, w.Reverse().ToArray()})
            {
                int k = 1, stuck = 0;
                while (k < r.Length && stuck < 30)
                {
                    zones.Enter(zones.Next(zones.Current, b.transform.position));
                    var p = b.transform.position; var d = r[k] - p; d.y = 0; if (d.magnitude < .3f) { log += $" [{zones.Current}]{p.y:F1}"; k++; stuck = 0; continue; }
                    b.Move(d.normalized * .04f + Vector3.down * .04f); if ((b.transform.position - p).magnitude > .012f) { stuck = 0; continue; }
                    if (++stuck == 30) { var c = p + b.center + d.normalized * .12f; log += $" STOPPED {p:F2} by " + string.Join(",", Physics.OverlapCapsule(c + Vector3.up * .21f, c - Vector3.up * .1f, b.radius).Where(x => x != b).Select(x => x.name).Distinct()); }
                }
                log += k == r.Length ? " OK |" : " FAIL |";
            }
            Debug.Log($"RETURN {n}: {log}"); zones.Enter(-1);
        }
    }
}
