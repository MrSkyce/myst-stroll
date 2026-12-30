using System;
using System.Collections.Generic;
using UnityEngine;

/// What doors and machines sound like while they move, and when they stop. The parts of one group sound once.
public class DoorSounds : MonoBehaviour
{
    class Voice
    {
        public Door door; // stands for its group
        public AudioSource source, stop; // apart: the stop goes on once the movement has faded
        public float volume;
        public bool moving;
    }

    static DoorSounds current;
    readonly List<Voice> voices = new List<Voice>();
    AudioSource hand;
    TurningTower tower;
    AudioSource turning;
    float facing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (ExplorerController.Player != null) current = new GameObject("Door sounds").AddComponent<DoorSounds>();
    }

    void Start()
    {
        hand = gameObject.AddComponent<AudioSource>();
        hand.spatialBlend = 0;
        var known = new HashSet<string>();
        foreach (var d in Door.All)
        {
            if (!known.Add(d.group)) continue;
            var (loop, end, volume, range) = Kind(d.group);
            var at = d.group == "ship-lift" ? new Vector3(-4.6f, -6, 20) : d.transform.position; // where the ship comes out of the water, not where it lies
            voices.Add(new Voice { door = d, volume = volume, source = Source(loop, at, range), stop = Source(end, at, range) });
        }
        tower = FindFirstObjectByType<TurningTower>();
        if (tower == null) return;
        turning = Source("grind", tower.centre, 70);
        facing = tower.now.inside;
    }

    static (string loop, string end, float volume, float range) Kind(string group) => group switch
    {
        "library-secret" => ("grind", "shut_stone", .7f, 25),
        "ship-lift" => ("grind", "shut_stone", .9f, 60),
        "clock-bridge" => ("grind", "shut_metal", .8f, 45),
        "elevator" => ("motor", "shut_metal", .5f, 30),
        "elevator-door" => ("slide", "shut_metal", .35f, 15),
        "rocket" => ("slide", "shut_metal", .5f, 20),
        "safe" => ("slide", "shut_metal", .35f, 12),
        "generator" => ("slide", "shut_metal", .5f, 20),
        "planetarium-panel" => ("motor", "click", .22f, 10),
        _ => ("creak", "shut_wood", .4f, 20),
    };

    AudioSource Source(string clip, Vector3 at, float range)
    {
        var s = new GameObject(clip).AddComponent<AudioSource>();
        s.transform.SetParent(transform);
        s.transform.position = at;
        s.clip = Resources.Load<AudioClip>("Sounds/" + clip);
        s.loop = Array.IndexOf(new[] { "creak", "grind", "slide", "motor" }, clip) >= 0; s.playOnAwake = false; s.volume = 0;
        s.spatialBlend = .9f; s.dopplerLevel = 0;
        s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2; s.maxDistance = range;
        return s;
    }

    static Vector3 Middle(Door door)
    {
        foreach (var p in door.parts) if (p.TryGetComponent<Renderer>(out var r)) return r.bounds.center;
        return door.transform.position;
    }

    void Update()
    {
        foreach (var v in voices)
        {
            bool moving = !v.door.Settled;
            if (v.door.group == "elevator") v.source.transform.position = v.stop.transform.position = Middle(v.door);
            if (v.moving && !moving)
            {
                // Falls shut, or only comes to rest.
                v.stop.volume = v.volume * (v.door.moved == v.door.opened ? 1.6f : .6f);
                v.stop.Play();
            }
            v.moving = moving;
            Fade(v.source, moving, v.volume);
        }
        if (tower == null) return;
        Fade(turning, tower.now.inside != facing, .8f);
        facing = tower.now.inside;
    }

    readonly Dictionary<AudioSource, float> levels = new Dictionary<AudioSource, float>();

    /// Starts anywhere in the clip, so that a door does not sound the same each time.
    void Fade(AudioSource s, bool on, float volume)
    {
        levels.TryGetValue(s, out float level);
        levels[s] = level = Mathf.MoveTowards(level, on ? 1 : 0, Time.deltaTime / .12f);
        s.volume = volume * level;
        if (level > 0 && !s.isPlaying) { s.time = UnityEngine.Random.value * s.clip.length * .9f; s.Play(); }
        if (level == 0 && s.isPlaying) s.Stop();
    }

    /// A button or a switch under the finger.
    public static void Click() { if (current != null) current.hand.PlayOneShot(Resources.Load<AudioClip>("Sounds/click"), .5f); }
}
