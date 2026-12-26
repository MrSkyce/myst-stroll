using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class AllChecks
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Island.unity");
        var g = Object.FindObjectsByType<Door>(FindObjectsSortMode.None).Where(d => d.group == "library-secret").ToArray();
        Door.All.Clear(); Door.All.AddRange(g);
        var up = typeof(Door).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
        var t = typeof(Door).GetField("t", BindingFlags.NonPublic | BindingFlags.Instance);
        var cam = Camera.main.transform.parent;
        string Tick() { foreach (var d in g) up.Invoke(d, null); return string.Join(" ", g.Select(d => d.moved ? 1 : 0)); }
        Debug.Log("DOOR dt " + Time.deltaTime);
        cam.position = new Vector3(-14.7f, .4f, -5.65f); Debug.Log("DOOR closed, player in front (want 0): " + Tick());
        g[0].Toggle(); Debug.Log("DOOR E in front (want 1): " + Tick());
        foreach (var x in new[]{-15.1f, -18f, -27f, -33f}) { cam.position = new Vector3(x, 1, x < -21 ? -3.5f : -5.9f); g[0].Toggle(); Debug.Log($"DOOR E at x={x} (want 1): " + Tick()); }
        cam.position = new Vector3(-12.5f, .4f, -5.4f); g[0].Toggle(); Debug.Log("DOOR E back in library (want 0): " + Tick());
        cam.position = new Vector3(-18, 1, -5.9f); Debug.Log("DOOR closed, player inside (want 1): " + Tick());
        Door.All.Clear();
        RouteCheck.Run(); ReachCheck.Run(); WallCheck.Run();
    }
}
