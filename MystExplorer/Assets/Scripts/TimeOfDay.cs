using UnityEngine;

/// Moves the sun with the computer's clock, or to the hour picked in the menu,
/// and tints the sky, haze, sea and ambient light to match. A faint moon takes over at night.
public class TimeOfDay : MonoBehaviour
{
    public Light sun;
    public Renderer sea;
    public UndergroundZones caves;
    public float sunrise = 6, sunset = 20, highest = 60; // hours, and the sun's height at midday in degrees
    public float duskAzimuth = 54.5f; // where the sun sets, in degrees
    public bool followClock = true;
    [Range(0, 24)] public float hour = 17.25f;
    public Transform hourHand, minuteHand; // of the clock tower, both at twelve in the scene
    public Vector3 clockFront; // the way its face looks
    [System.NonSerialized] public float shade; // how much of the light from all around a dark room takes away

    /// The look for one height of the sun; the scene blends between the two closest.
    struct Look
    {
        public float height, light, stars, sea;
        public Color sun, horizon, zenith, cloud, glow, sky, equator, ground;
    }

    static Color C(float r, float g, float b) => new Color(r, g, b);

    static readonly Look[] looks =
    {
        new Look { height = -14, light = 0, stars = 1, sea = .22f, sun = C(1, .5f, .3f), horizon = C(.13f, .15f, .21f), zenith = C(.04f, .05f, .10f), cloud = C(.15f, .17f, .23f), glow = C(.35f, .42f, .55f), sky = C(.46f, .52f, .66f), equator = C(.38f, .43f, .54f), ground = C(.25f, .27f, .33f) },
        new Look { height = -5, light = 0, stars = .25f, sea = .42f, sun = C(1, .5f, .3f), horizon = C(.42f, .31f, .33f), zenith = C(.15f, .17f, .27f), cloud = C(.38f, .29f, .33f), glow = C(.7f, .4f, .3f), sky = C(.51f, .50f, .60f), equator = C(.44f, .41f, .48f), ground = C(.28f, .26f, .29f) },
        new Look { height = 2, light = .6f, stars = 0, sea = .75f, sun = C(1, .58f, .34f), horizon = C(.72f, .50f, .39f), zenith = C(.36f, .36f, .45f), cloud = C(.86f, .60f, .48f), glow = C(1, .6f, .32f), sky = C(.60f, .54f, .55f), equator = C(.53f, .45f, .43f), ground = C(.34f, .28f, .26f) },
        new Look { height = 30, light = 1.33f, stars = 0, sea = 1, sun = C(1, .83f, .62f), horizon = C(.70f, .60f, .53f), zenith = C(.50f, .50f, .52f), cloud = C(.85f, .76f, .68f), glow = C(1, .80f, .55f), sky = C(.74f, .69f, .66f), equator = C(.62f, .55f, .50f), ground = C(.40f, .34f, .30f) },
        new Look { height = 60, light = 1.48f, stars = 0, sea = 1.08f, sun = C(1, .92f, .80f), horizon = C(.76f, .70f, .64f), zenith = C(.50f, .55f, .62f), cloud = C(.92f, .87f, .81f), glow = C(1, .88f, .7f), sky = C(.78f, .77f, .77f), equator = C(.65f, .61f, .57f), ground = C(.43f, .38f, .34f) },
    };
    static readonly Look day = looks[3];
    static readonly string[] seaColors = { "_Deep", "_Shallow", "_Foam" };

    Material skyMaterial, seaMaterial;
    Color[] seaDay;
    Color seaSkyDay;
    Quaternion hourRest, minuteRest;
    float indoor, buried, reflections;

    void Start() { Prepare(); }

    /// Works on copies, so that playing never changes the project's materials.
    public void Prepare()
    {
        RenderSettings.skybox = skyMaterial = new Material(RenderSettings.skybox);
        sea.sharedMaterial = seaMaterial = new Material(sea.sharedMaterial);
        seaDay = System.Array.ConvertAll(seaColors, n => seaMaterial.GetColor(n));
        seaSkyDay = seaMaterial.GetColor("_Sky");
        reflections = RenderSettings.reflectionIntensity;
        hourRest = hourHand.rotation;
        minuteRest = minuteHand.rotation;
        indoor = Indoor();
        buried = Buried();
    }

    void Update()
    {
        if (followClock) hour = (float)System.DateTime.Now.TimeOfDay.TotalHours;
        indoor = Mathf.MoveTowards(indoor, Indoor(), Time.deltaTime / 2);
        buried = Mathf.MoveTowards(buried, Buried(), Time.deltaTime / 2);
        Show(hour, indoor, buried);
    }

    /// Caves look the same at any hour; rooms partly.
    float Indoor() => caves == null || caves.Current < 0 ? 0 : caves.zones[caves.Current].sunless ? 1 : .5f;

    /// Out of sight of the sky: the haze has nothing to do with it either.
    float Buried() => caves != null && caves.Current >= 0 && caves.zones[caves.Current].closed ? 1 : 0;

    /// Towards the sun or the moon, for its progress from rising (0) to setting (1).
    Vector3 Arc(float progress)
    {
        float a = progress * Mathf.PI, h = highest * Mathf.Deg2Rad;
        Vector3 west = Quaternion.Euler(0, duskAzimuth, 0) * Vector3.forward, south = Quaternion.Euler(0, duskAzimuth - 90, 0) * Vector3.forward;
        return -Mathf.Cos(a) * west + Mathf.Sin(a) * (Mathf.Sin(h) * Vector3.up + Mathf.Cos(h) * south);
    }

    static float Height(Vector3 d) => Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg;

    public void Show(float hour, float indoor, float buried = 0)
    {
        hourHand.rotation = Quaternion.AngleAxis(hour * 30, clockFront) * hourRest;
        minuteHand.rotation = Quaternion.AngleAxis(hour * 360, clockFront) * minuteRest;

        float length = sunset - sunrise, night = 24 - length, sinceSunset = Mathf.Repeat(hour - sunset, 24);
        bool isNight = sinceSunset < night;
        // The arc goes on below the horizon, at the pace of the night.
        var toSun = Arc(isNight ? 1 + sinceSunset / night : (hour - sunrise) / length);
        float height = Height(toSun);
        int i = 1;
        while (i < looks.Length - 1 && height > looks[i].height) i++;
        Look a = looks[i - 1], b = looks[i];
        float t = Mathf.Clamp01((height - a.height) / (b.height - a.height));

        float light = Mathf.Lerp(a.light, b.light, t) * Mathf.Clamp01((height + 1) / 3); // nothing from below the horizon
        if (light > .001f)
        {
            sun.color = Color.Lerp(a.sun, b.sun, t);
            sun.transform.rotation = Quaternion.LookRotation(-toSun);
        }
        else
        {
            var toMoon = Arc(sinceSunset / night);
            light = .75f * Mathf.Clamp01((Height(toMoon) - 4) / 14);
            sun.color = new Color(.62f, .74f, 1);
            sun.transform.rotation = Quaternion.LookRotation(-toMoon);
        }
        sun.intensity = Mathf.Max(light, .002f); // Unity drops a light at zero, and the sky needs its direction

        var horizon = Color.Lerp(a.horizon, b.horizon, t);
        skyMaterial.SetColor("_Horizon", horizon);
        skyMaterial.SetColor("_Zenith", Color.Lerp(a.zenith, b.zenith, t));
        skyMaterial.SetColor("_Cloud", Color.Lerp(a.cloud, b.cloud, t));
        skyMaterial.SetColor("_Glow", Color.Lerp(a.glow, b.glow, t));
        skyMaterial.SetFloat("_Stars", Mathf.Lerp(a.stars, b.stars, t));
        RenderSettings.fogColor = Color.Lerp(horizon, day.horizon, buried);

        float around = Mathf.Lerp(1, .1f, shade);
        RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(a.sky, b.sky, t), day.sky, indoor) * around;
        RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(a.equator, b.equator, t), day.equator, indoor) * around;
        RenderSettings.ambientGroundColor = Color.Lerp(Color.Lerp(a.ground, b.ground, t), day.ground, indoor) * around;

        float shine = Mathf.Lerp(a.sea, b.sea, t);
        RenderSettings.reflectionIntensity = reflections * Mathf.Lerp(Mathf.Min(shine, 1), 1, indoor) * around;
        for (int k = 0; k < seaColors.Length; k++) seaMaterial.SetColor(seaColors[k], seaDay[k] * shine);
        // The sea mirrors the haze: same colour ratio to it as in the reference look.
        seaMaterial.SetColor("_Sky", new Color(seaSkyDay.r * horizon.r / day.horizon.r, seaSkyDay.g * horizon.g / day.horizon.g, seaSkyDay.b * horizon.b / day.horizon.b));
    }
}
