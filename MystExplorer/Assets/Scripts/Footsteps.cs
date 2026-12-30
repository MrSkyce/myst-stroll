using UnityEngine;

/// The player's steps, by what is underfoot, and the rungs of a ladder.
public class Footsteps : MonoBehaviour
{
    const int Variants = 8;
    static readonly string[] Wood = { "floor0", "Floor_Arena", "portfloor", "FullDock", "woodhut", "WoodHut", "Door25:", "ship_", "ShipColl", "imagerstair", "CollideHallEnd", "yuka", "bed" };
    static readonly string[] Metal = { "my_tower_elev", "Door10:", "clockgear", "normalgear", "geargatehole", "gearinfloor", "spacebody", "ship", "Door13:", "Door15:", "Door17:", "Door18:", "Door2", "Turning:my_tower_balcony" };
    static readonly string[] Tile = { "passage_floor", "my_tower_floor", "library", "Library", "planetbase", "clocktower" }; // and marble; "library": around it, not inside
    static readonly string[] Earth = { "base", "MystIslandDepthSkirt", "portfloorbank", "PortFloorBank", "gearHill", "mt_tr" };

    AudioSource source;
    CharacterController body;
    float walked, aloft, climbed;
    int last;
    bool left;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (ExplorerController.Player != null) new GameObject("Footsteps").AddComponent<Footsteps>();
    }

    void Start()
    {
        body = ExplorerController.Player.GetComponent<CharacterController>();
        source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0;
        climbed = body.transform.position.y;
    }

    void Update()
    {
        float y = body.transform.position.y;
        if (ExplorerController.Player.Climbing)
        {
            if (Mathf.Abs(y - climbed) > .42f) { climbed = y; Play("metal", .16f); }
            aloft = 0;
            return;
        }
        climbed = y;
        if (!body.enabled) { walked = aloft = 0; return; } // flying or sitting
        if (!body.isGrounded) { aloft += Time.deltaTime; return; }
        if (aloft > .3f) { walked = 0; Play(Ground(), .4f); }
        aloft = 0;
        var v = body.velocity; // its own moves only, not those of the elevator it stands on
        float speed = new Vector2(v.x, v.z).magnitude;
        if (speed < .3f) { walked = .5f; return; } // the first step comes soon after setting off
        walked += speed * Time.deltaTime;
        if (walked < Mathf.Lerp(.95f, 1.75f, Mathf.InverseLerp(2.5f, 6, speed))) return;
        walked = 0;
        Play(Ground(), Mathf.Lerp(.32f, .46f, Mathf.InverseLerp(2.5f, 6, speed)));
    }

    string Ground() => Physics.Raycast(body.transform.position, Vector3.down, out var hit, 1.6f, ~4, QueryTriggerInteraction.Ignore) ? Kind(hit.collider.name, hit.point) : "stone";

    /// The solid parts have no material of their own: their names tell.
    public static string Kind(string part, Vector3 at)
    {
        bool Any(string[] names) => System.Array.Exists(names, n => part.StartsWith(n));
        if (part == "floor") return at.x < -20 ? "metal" : "wood"; // the rocket's; the library's and the cabin's
        return Any(Earth) ? "earth" : Any(Tile) ? "tile" : Any(Wood) ? "wood" : Any(Metal) ? "metal" : "stone";
    }

    void Play(string ground, float volume)
    {
        last = (last + Random.Range(1, Variants)) % Variants; // never the same twice in a row
        source.pitch = Random.Range(.94f, 1.06f);
        source.panStereo = left ? -.08f : .08f; // one foot, then the other
        left = !left;
        volume *= Random.Range(.7f, 1) * Mathf.Lerp(1, .85f, Ambience.Quiet); // the sea and the wind no longer cover them indoors
        source.PlayOneShot(Resources.Load<AudioClip>($"Sounds/step_{ground}{last}"), volume);
    }
}
