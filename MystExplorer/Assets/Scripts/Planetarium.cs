using UnityEngine;

/// The switch by the planetarium's door: puts the lamps out, and stars come up on the dome.
public class Planetarium : Usable
{
    public TimeOfDay time;
    public NearestLights lights;
    public DateDisplay date;
    public Light[] lamps;
    public MeshRenderer dome, stars;
    public Renderer[] glows, beams; // what shines in the lamps, and the light in the air below them
    public int[] glowParts; // which material of each
    public Vector3 middle;
    public float radius = 3.7f, seconds = 3;

    bool dark;
    float t, near; // from lit (0) to dark (1), and from outside (0) to inside (1)

    public override string Prompt => dark ? "turn on the lights" : "turn off the lights";
    /// Looking at it puts it before the door and the chair, which are closer from almost anywhere. Out of reach through the wall.
    public override float Distance(Vector3 point)
    {
        var to = transform.position - point;
        if (to.magnitude > 2 || new Vector2(point.x - middle.x, point.z - middle.z).magnitude > 3) return float.MaxValue;
        return to.magnitude * (Vector3.Angle(Camera.main.transform.forward, to) < 20 ? .1f : 1);
    }
    public override void Use() { dark = !dark; }

    void Update()
    {
        var off = ExplorerController.Where - middle;
        bool inside = Mathf.Abs(off.y) < 3 && new Vector2(off.x, off.z).magnitude < radius;
        float goal = dark ? 1 : 0, place = inside ? 1 : 0;
        if (t == goal && near == place) return;
        t = Mathf.MoveTowards(t, goal, Time.deltaTime / seconds);
        near = Mathf.MoveTowards(near, place, Time.deltaTime / .7f);
        Show(t, near);
    }

    public void Show(float t, float near)
    {
        float s = Mathf.SmoothStep(0, 1, t);
        lights.Dim(lamps, 1 - s);
        time.shade = s * near; // the light from all around is the same everywhere: spare the island
        Tint(dome, 0, "baseColorFactor", new Color(1 - s, 1 - s, 1 - s), t);
        for (int i = 0; i < glows.Length; i++) Tint(glows[i], glowParts[i], "emissiveFactor", glows[i].sharedMaterials[glowParts[i]].GetColor("emissiveFactor") * (1 - s), t);
        date.Dim(Mathf.Lerp(1, .3f, s)); // readable, without outshining the stars
        foreach (var b in beams) b.enabled = t < .5f;
        stars.enabled = t > 0;
        var look = new MaterialPropertyBlock();
        look.SetFloat("_Show", Mathf.Clamp01(t * 2 - 1)); // once it is dark enough
        stars.SetPropertyBlock(look);
    }

    static void Tint(Renderer r, int part, string what, Color color, float t)
    {
        var look = new MaterialPropertyBlock();
        look.SetColor(what, color);
        r.SetPropertyBlock(t > 0 ? look : null, part);
    }
}
