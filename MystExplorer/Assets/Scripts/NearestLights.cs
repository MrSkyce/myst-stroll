using UnityEngine;

/// The scene has hundreds of lights: keeps the closest ones on, fading them in and out so that none pops.
public class NearestLights : MonoBehaviour
{
    public int maxActive = 40;
    public float fadeDistance = 6;

    Light[] lights;
    float[] full, distances, sorted, level;

    void Start()
    {
        lights = GetComponentsInChildren<Light>(true);
        full = System.Array.ConvertAll(lights, l => l.intensity);
        distances = new float[lights.Length];
        sorted = new float[lights.Length];
        level = System.Array.ConvertAll(lights, l => 1f);
        foreach (var l in lights) { l.intensity = 0; l.enabled = false; }
        // Unity otherwise demotes lights beyond the first few to a coarse mode, which also pops.
        QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 12);
    }

    /// Puts some of the lamps out (0) or on (1).
    public void Dim(Light[] which, float to)
    {
        if (level == null) return; // not playing
        foreach (var l in which) level[System.Array.IndexOf(lights, l)] = to;
    }

    void Update()
    {
        if (Camera.main == null || lights.Length == 0) return;
        var eye = Camera.main.transform.position;
        for (int i = 0; i < lights.Length; i++)
            sorted[i] = distances[i] = Mathf.Max(0, Vector3.Distance(eye, lights[i].transform.position) - lights[i].range);
        System.Array.Sort(sorted);
        // A light reaches zero exactly where it would drop out of the closest ones.
        float limit = Mathf.Max(sorted[Mathf.Min(maxActive, sorted.Length - 1)], .5f);
        float fade = Mathf.Min(fadeDistance, limit);
        for (int i = 0; i < lights.Length; i++)
        {
            float target = full[i] * level[i] * Mathf.Clamp01((limit - distances[i]) / fade);
            lights[i].intensity = Mathf.MoveTowards(lights[i].intensity, target, full[i] * 1.5f * Time.deltaTime);
            lights[i].enabled = lights[i].intensity > .001f;
        }
    }
}
