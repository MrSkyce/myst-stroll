using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Two underground areas cross each other in space, so only the one the player walked into may exist at a time.
public class UndergroundZones : MonoBehaviour
{
    [System.Serializable] public class Zone
    {
        public int from = -1; // the zone this one is entered from; -1: from anywhere
        public Bounds entrance;
        public Bounds[] extent; // the zone lasts while the player is in any of these
        public GameObject[] hideInside; // everything that would get in the way while in this zone
        public bool seesOutside; // also hide what is hidden outdoors
        public bool sunless; // no sunlight at all
        public bool closed; // caves without a window: black behind any crack
        public GameObject[] keep = new GameObject[0]; // exceptions, when whole groups are hidden
    }

    public Zone[] zones;
    public GameObject[] hideOutside = new GameObject[0]; // parts of the caves that stick out of the ground or the sea
    public Light sun;
    readonly Dictionary<Renderer, ShadowCastingMode> modes = new Dictionary<Renderer, ShadowCastingMode>();
    readonly List<Collider> passable = new List<Collider>();
    public int Current { get; private set; } = -1;

    void Start() { Apply(hideOutside, new GameObject[0], true); }

    void LateUpdate()
    {
        if (Camera.main != null) Enter(Next(Current, ExplorerController.Where));
    }

    public int Next(int current, Vector3 eye)
    {
        if (current >= 0 && System.Array.Exists(zones[current].extent, b => b.Contains(eye))) return current;
        int parent = current >= 0 ? zones[current].from : -1;
        if (parent >= 0 && System.Array.Exists(zones[parent].extent, b => b.Contains(eye))) return parent;
        return System.Array.FindIndex(zones, z => (z.from < 0 || z.from == current) && z.entrance.Contains(eye));
    }

    public void Enter(int zone)
    {
        if (zone == Current) return;
        foreach (var r in modes) { r.Key.shadowCastingMode = r.Value; r.Key.forceRenderingOff = false; }
        foreach (var c in passable) c.enabled = true;
        modes.Clear(); passable.Clear();
        bool sunless = zone >= 0 && zones[zone].sunless;
        if (sun != null) sun.enabled = !sunless;
        if (Camera.main != null)
        {
            Camera.main.backgroundColor = Color.black;
            Camera.main.clearFlags = zone >= 0 && zones[zone].closed ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
        }
        if (zone >= 0) Apply(zones[zone].hideInside, zones[zone].keep, sunless);
        if (zone < 0 || zones[zone].seesOutside) Apply(hideOutside, new GameObject[0], true);
        Current = zone;
        Physics.SyncTransforms();
    }

    public void Apply(GameObject[] hide, GameObject[] keep, bool shadowToo = false)
    {
        var kept = new HashSet<GameObject>(keep);
        foreach (var g in hide)
        {
            // Scenery hidden from a sunlit place keeps its shadow.
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (modes.ContainsKey(r) || kept.Contains(r.gameObject)) continue;
                modes[r] = r.shadowCastingMode;
                if (shadowToo || r.shadowCastingMode == ShadowCastingMode.Off) r.forceRenderingOff = true;
                else r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            foreach (var c in g.GetComponentsInChildren<Collider>(true))
                if (c.enabled && !(c is CharacterController) && !kept.Contains(c.gameObject)) { c.enabled = false; passable.Add(c); }
        }
    }
}
