using UnityEngine;

/// The player's steps, by what is underfoot, and the rungs of a ladder.
public class Footsteps : MonoBehaviour
{
    const int Variants = 5;
    static readonly string[] Wood = { "floor0", "Floor_Arena", "portfloor", "FullDock", "woodhut", "WoodHut", "Door25:", "ship_", "ShipColl", "imagerstair", "CollideHallEnd", "yuka", "bed" };
    static readonly string[] Metal = { "my_tower_elev", "Door10:", "clockgear", "normalgear", "geargatehole", "gearinfloor", "spacebody", "ship", "Door13:", "Door15:", "Door17:", "Door18:", "Door2", "Turning:my_tower_balcony" };
    static readonly string[] Earth = { "base", "MystIslandDepthSkirt", "portfloorbank", "PortFloorBank", "gearHill", "mt_tr" };

    AudioSource source;
    CharacterController body;
    float walked, aloft, climbed;
    int last;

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
            if (Mathf.Abs(y - climbed) > .42f) { climbed = y; Play("metal", .3f); }
            aloft = 0;
            return;
        }
        climbed = y;
        if (!body.enabled) { walked = aloft = 0; return; } // flying or sitting
        if (!body.isGrounded) { aloft += Time.deltaTime; return; }
        if (aloft > .3f) { walked = 0; Play(Ground(), .75f); }
        aloft = 0;
        var v = body.velocity; // its own moves only, not those of the elevator it stands on
        float speed = new Vector2(v.x, v.z).magnitude;
        if (speed < .3f) { walked = .5f; return; } // the first step comes soon after setting off
        walked += speed * Time.deltaTime;
        if (walked < Mathf.Lerp(.95f, 1.75f, Mathf.InverseLerp(2.5f, 6, speed))) return;
        walked = 0;
        Play(Ground(), Mathf.Lerp(.4f, .6f, Mathf.InverseLerp(2.5f, 6, speed)));
    }

    string Ground() => Physics.Raycast(body.transform.position, Vector3.down, out var hit, 1.6f, ~4, QueryTriggerInteraction.Ignore) ? Kind(hit.collider.name, hit.point) : "stone";

    /// The solid parts have no material of their own: their names tell.
    public static string Kind(string part, Vector3 at)
    {
        bool Any(string[] names) => System.Array.Exists(names, n => part.StartsWith(n));
        if (part == "floor") return at.x < -20 ? "metal" : "wood"; // the rocket's; the library's and the cabin's
        return Any(Earth) ? "earth" : Any(Wood) ? "wood" : Any(Metal) ? "metal" : "stone";
    }

    void Play(string ground, float volume)
    {
        last = (last + Random.Range(1, Variants)) % Variants; // never the same twice in a row
        source.pitch = Random.Range(.93f, 1.07f);
        source.PlayOneShot(Resources.Load<AudioClip>($"Sounds/step_{ground}{last}"), volume);
    }
}
