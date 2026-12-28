using UnityEngine;

/// Turns the top of the tower so that its narrow window faces the next landmark. Worked from the map in the library.
public class TurningTower : Usable
{
    public Transform[] parts; // the room at the top and the elevator's shaft
    public Vector3 centre;
    public Transform outside; // the same tower as seen from the island
    public Door cabin; // the elevator
    public string[] landmarks;
    public float[] angles; // for each landmark, in degrees
    public float speed = 30; // over before one can run there
    public int facing = -1; // the landmark it faces or turns to

    Vector3[] positions;
    Quaternion[] rotations;
    Quaternion outsideRest;
    float angle;

    int Next => (facing + 1) % angles.Length;
    bool Turning => facing >= 0 && angle != angles[facing];

    public override string Prompt => "turn the tower towards " + landmarks[Next];
    public override float Distance(Vector3 point) => Turning ? float.MaxValue : Vector3.Distance(point, transform.position);
    public override void Use() { facing = Next; }

    void Update()
    {
        if (!Turning) return;
        float left = Mathf.DeltaAngle(angle, angles[facing]), step = speed * Time.deltaTime;
        SetAngle(Mathf.Abs(left) <= step ? angles[facing] : angle + Mathf.Sign(left) * step);
    }

    public void SetAngle(float value)
    {
        if (positions == null)
        {
            positions = System.Array.ConvertAll(parts, p => p.position);
            rotations = System.Array.ConvertAll(parts, p => p.rotation);
            outsideRest = outside.rotation;
        }
        angle = value;
        var turn = Quaternion.AngleAxis(angle, Vector3.up);
        for (int i = 0; i < parts.Length; i++)
            parts[i].SetPositionAndRotation(centre + turn * (positions[i] - centre), turn * rotations[i]);
        outside.rotation = turn * outsideRest;
        cabin.Turn(centre, turn);
    }
}
