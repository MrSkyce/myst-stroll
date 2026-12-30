using UnityEngine;

/// The sea and the wind outdoors, muffled under a roof, and the hush of the caves.
public class Ambience : MonoBehaviour
{
    const float SeaLevel = -8.1f;
    const int Rays = 24, Sides = 16;
    static readonly float[] Rings = { 4, 9, 16, 26 };

    AudioSource sea, wind, cave;
    AudioLowPassFilter seaTone, windTone;
    UndergroundZones zones;
    readonly bool[] covered = new bool[Rays];
    readonly float[] water = new float[Sides]; // how close the sea is on each side: 1 at the feet, 0 out of earshot
    int ray, side;
    float shelter, buried;

    /// How quiet it is around the player: from the open air (0) to a closed room (1).
    public static float Quiet { get; private set; }

    /// Not part of the scene, so that an older scene has it too.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (ExplorerController.Player != null) new GameObject("Ambience").AddComponent<Ambience>();
    }

    /// How loud everything is, kept from one visit to the next.
    public static float Volume
    {
        get => PlayerPrefs.GetFloat("volume", .8f);
        set { PlayerPrefs.SetFloat("volume", value); AudioListener.volume = value * value; }
    }

    void Start()
    {
        Volume = Volume;
        zones = FindFirstObjectByType<UndergroundZones>();
        sea = Loop("sea"); wind = Loop("wind"); cave = Loop("cave");
        seaTone = sea.gameObject.AddComponent<AudioLowPassFilter>();
        windTone = wind.gameObject.AddComponent<AudioLowPassFilter>();
        for (int i = 0; i < Rays; i++) Feel();
        for (int i = 0; i < Sides; i++) Listen();
        shelter = Shelter; buried = Buried;
    }

    AudioSource Loop(string name)
    {
        var s = new GameObject(name).AddComponent<AudioSource>();
        s.transform.SetParent(transform);
        s.clip = Resources.Load<AudioClip>("Sounds/" + name);
        s.loop = true; s.volume = 0; s.spatialBlend = 0;
        s.Play();
        return s;
    }

    float Buried => zones != null && zones.Current >= 0 && zones.zones[zones.Current].closed ? 1 : 0;

    /// From the open air (0) to a closed room (1).
    float Shelter
    {
        get
        {
            if (zones != null && zones.Current >= 0) return 1;
            int n = 0;
            foreach (var c in covered) if (c) n++;
            return Mathf.InverseLerp(.62f, .95f, n / (float)Rays);
        }
    }

    /// Looks for a roof or a wall in one more direction.
    void Feel()
    {
        ray = (ray + 1) % Rays;
        float y = .15f + .85f * (ray + .5f) / Rays, a = ray * 2.4f, flat = Mathf.Sqrt(1 - y * y);
        covered[ray] = Physics.Raycast(Camera.main.transform.position, new Vector3(flat * Mathf.Cos(a), y, flat * Mathf.Sin(a)), 14, ~4, QueryTriggerInteraction.Ignore);
    }

    /// Looks for the sea on one more side.
    void Listen()
    {
        side = (side + 1) % Sides;
        var eye = Camera.main.transform.position;
        var way = Quaternion.Euler(0, side * 360f / Sides, 0) * Vector3.forward;
        water[side] = 0;
        foreach (float far in Rings)
        {
            var at = eye + way * far;
            if (Physics.Raycast(new Vector3(at.x, 40, at.z), Vector3.down, 40 - SeaLevel, ~4, QueryTriggerInteraction.Ignore)) continue; // land
            water[side] = 1 - new Vector2(far, eye.y - SeaLevel).magnitude / 36;
            break;
        }
    }

    void Update()
    {
        if (Camera.main == null) return;
        Feel(); Listen();
        float dt = Time.deltaTime;
        shelter = Mathf.MoveTowards(shelter, Shelter, dt / 1.2f);
        buried = Mathf.MoveTowards(buried, Buried, dt / 1.5f);
        Quiet = shelter;

        float near = 0, pan = 0, all = .001f;
        var right = Camera.main.transform.right;
        for (int i = 0; i < Sides; i++)
        {
            float w = Mathf.Max(0, water[i]);
            near = Mathf.Max(near, w); all += w;
            pan += w * Vector3.Dot(right, Quaternion.Euler(0, i * 360f / Sides, 0) * Vector3.forward);
        }
        float open = 1 - buried, blend = 1 - Mathf.Exp(-dt * 1.5f);
        float height = Mathf.InverseLerp(-6, 24, Camera.main.transform.position.y);
        sea.volume = Mathf.Lerp(sea.volume, Mathf.Lerp(.24f, .95f, near) * Mathf.Lerp(1, .35f, shelter) * open, blend);
        sea.panStereo = Mathf.Lerp(sea.panStereo, .6f * pan / all * (1 - shelter), blend);
        wind.volume = Mathf.Lerp(wind.volume, Mathf.Lerp(.3f, .8f, height) * Mathf.Lerp(1, .3f, shelter) * open, blend);
        cave.volume = Mathf.Lerp(cave.volume, .7f * buried, blend);
        seaTone.cutoffFrequency = windTone.cutoffFrequency = Mathf.Lerp(16000, 600, Mathf.Sqrt(shelter));
    }
}
