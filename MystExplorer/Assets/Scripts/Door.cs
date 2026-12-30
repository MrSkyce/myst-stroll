using System.Collections.Generic;
using UnityEngine;

/// Moves a set of parts between a start and an end pose around a pivot: a door, or anything else that goes back and forth
/// (elevator, rising ship). Those of the same group move together, and take along what they carry: other doors, and the player.
public class Door : Usable
{
    public string group;
    public Vector3 pivot, endPivot;
    public Quaternion endRotation = Quaternion.identity;
    public float seconds = 1;
    public Transform[] parts;
    public bool moved;
    public bool remote; // worked by a handle elsewhere, not by hand
    public bool opened; // stands open in the start pose
    public Bounds[] keepOpen = new Bounds[0]; // opens by itself, and cannot be closed, while the player is in any of these
    public Door[] carried = new Door[0];
    public Collider[] barriers = new Collider[0], footing = new Collider[0]; // there until the end pose is reached; only there then
    public Collider[] away = new Collider[0]; // there except in the start pose
    public Renderer[] shed = new Renderer[0]; // crumbles away on the way to the end pose

    public static readonly List<Door> All = new List<Door>();
    Vector3[] positions;
    Quaternion[] rotations;
    float t;
    /// Where this one's own carrier was, and is.
    Vector3 carrierFrom, carrierTo;
    Quaternion carrierTurn = Quaternion.identity;

    /// Not on its way to a pose.
    public bool Settled => t == (moved ? 1 : 0); // exactly: MoveTowards gets there, and what depends on the end pose waits for it

    protected override void OnEnable() { base.OnEnable(); All.Add(this); }
    protected override void OnDisable() { base.OnDisable(); All.Remove(this); }

    void Update()
    {
        if (!moved && HoldsPlayer()) moved = true;
        if (Settled) return;
        var floor = Underfoot(out var spot);
        SetPose(Mathf.MoveTowards(t, moved ? 1 : 0, Time.deltaTime / seconds));
        if (floor != null) ExplorerController.Player.Carry(floor.TransformPoint(spot) - ExplorerController.Where);
    }

    bool HoldsPlayer() => keepOpen.Length > 0 && Camera.main != null && System.Array.Exists(keepOpen, a => a.Contains(ExplorerController.Where));

    /// The part the player stands on, if any, and where the player is relative to it.
    Transform Underfoot(out Vector3 spot)
    {
        spot = Vector3.zero;
        if (ExplorerController.Player == null || !Physics.Raycast(ExplorerController.Where, Vector3.down, out var hit, 1.4f) || !Moves(hit.transform)) return null;
        spot = hit.transform.InverseTransformPoint(ExplorerController.Where);
        return hit.transform;
    }

    /// Ground that may go away.
    public static bool Carries(Transform part) => All.Exists(d => d.Moves(part) || System.Array.Exists(d.footing, c => c.transform == part));
    bool Moves(Transform part) => System.Array.IndexOf(parts, part) >= 0 || System.Array.Exists(carried, d => d.Moves(part));

    public void SetPose(float value)
    {
        if (positions == null)
        {
            positions = System.Array.ConvertAll(parts, p => p.position);
            rotations = System.Array.ConvertAll(parts, p => p.rotation);
        }
        t = value;
        foreach (var c in barriers) c.enabled = t < 1;
        foreach (var c in footing) c.enabled = t >= 1;
        foreach (var c in away) c.enabled = t > 0;
        foreach (var r in shed)
        {
            var look = new MaterialPropertyBlock();
            look.SetFloat("_Cutoff", Mathf.Lerp(.05f, 1, t));
            r.SetPropertyBlock(look);
            r.enabled = t < 1;
        }
        float s = Mathf.SmoothStep(0, 1, t);
        var turn = carrierTurn * Quaternion.Slerp(Quaternion.identity, endRotation, s);
        var at = carrierTo + carrierTurn * (Vector3.Lerp(pivot, endPivot, s) - carrierFrom);
        for (int i = 0; i < parts.Length; i++)
            parts[i].SetPositionAndRotation(at + turn * (positions[i] - pivot), turn * rotations[i]);
        foreach (var d in carried)
        {
            d.carrierFrom = pivot; d.carrierTo = at; d.carrierTurn = turn;
            d.SetPose(d.t);
        }
    }

    /// Distance from a point to the door, measured to its solid or visible parts.
    public override float Distance(Vector3 point)
    {
        float best = float.MaxValue;
        if (!remote)
            foreach (var p in parts)
            {
                var r = p.GetComponent<Renderer>();
                if (r != null) best = Mathf.Min(best, Mathf.Sqrt(r.bounds.SqrDistance(point)));
            }
        return best;
    }

    public override string Prompt => moved != opened ? "close" : "open";
    public override void Use() { Move(group, !moved); }

    public static void Move(string group, bool to)
    {
        foreach (var d in All) if (d.group == group) d.moved = to;
    }
}
