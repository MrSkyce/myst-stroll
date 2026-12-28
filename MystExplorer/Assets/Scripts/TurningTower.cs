using UnityEngine;

/// Turns the top of the tower so that its narrow window faces the next landmark. Worked from the map in the library,
/// where a red line shows the way it faces.
public class TurningTower : Usable
{
    /// The room lies beside the mountain, not in the tower one sees from the island: each needs its own angle.
    [System.Serializable] public struct Aim
    {
        public string landmark;
        public float inside, outside; // degrees from the start
        public float onMap; // clockwise from north
    }

    public Transform[] parts; // the room at the top and the elevator's shaft
    public Vector3 centre;
    public Transform outside; // the same tower as seen from the island
    public Door cabin; // the elevator
    public Aim[] aims;
    public Aim now; // where it stands
    public float speed = 30; // over before one can run there
    public Transform line; // on the map, its length along the y axis
    public Vector3 mapCentre, mapEast, mapFront; // the tower on the map, and which way the map lies
    public Rect mapArea; // around the tower, east and up

    Vector3[] positions;
    Quaternion[] rotations;
    Quaternion outsideRest;
    int facing = -1; // the landmark it faces or turns to
    Aim from;
    float progress = 1;

    int Next => (facing + 1) % aims.Length;

    public override string Prompt => "turn the tower towards " + aims[Next].landmark;
    public override float Distance(Vector3 point) => progress < 1 ? float.MaxValue : Vector3.Distance(point, transform.position);
    public override void Use() { facing = Next; from = now; progress = 0; }

    void Update()
    {
        if (progress >= 1) return;
        var to = aims[facing];
        float way = Mathf.Abs(Mathf.DeltaAngle(from.inside, to.inside));
        progress = Mathf.MoveTowards(progress, 1, speed * Time.deltaTime / Mathf.Max(way, .1f));
        Show(new Aim
        {
            inside = Mathf.LerpAngle(from.inside, to.inside, progress),
            outside = Mathf.LerpAngle(from.outside, to.outside, progress),
            onMap = Mathf.LerpAngle(from.onMap, to.onMap, progress),
        });
    }

    public void Show(Aim aim)
    {
        if (positions == null)
        {
            positions = System.Array.ConvertAll(parts, p => p.position);
            rotations = System.Array.ConvertAll(parts, p => p.rotation);
            outsideRest = outside.rotation;
        }
        now = aim;
        var turn = Quaternion.AngleAxis(aim.inside, Vector3.up);
        for (int i = 0; i < parts.Length; i++)
            parts[i].SetPositionAndRotation(centre + turn * (positions[i] - centre), turn * rotations[i]);
        outside.rotation = Quaternion.AngleAxis(aim.outside, Vector3.up) * outsideRest;
        cabin.Turn(centre, turn);
        DrawLine(aim.onMap);
    }

    /// From the tower to the edge of the map. South is up on it.
    public void DrawLine(float heading)
    {
        float east = Mathf.Sin(heading * Mathf.Deg2Rad), up = -Mathf.Cos(heading * Mathf.Deg2Rad);
        float Reach(float d, float min, float max) => Mathf.Abs(d) < 1e-4f ? float.MaxValue : (d > 0 ? max : min) / d;
        float length = Mathf.Min(Reach(east, mapArea.xMin, mapArea.xMax), Reach(up, mapArea.yMin, mapArea.yMax));
        var along = mapEast * east + Vector3.up * up;
        line.SetPositionAndRotation(mapCentre + along * length / 2, Quaternion.LookRotation(mapFront, along));
        line.localScale = new Vector3(.007f, length, .002f);
    }
}
