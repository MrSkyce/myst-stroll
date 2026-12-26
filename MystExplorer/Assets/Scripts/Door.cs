using System.Collections.Generic;
using UnityEngine;

/// Moves a set of parts between a start and an end pose around a pivot. Doors of the same group move together.
public class Door : MonoBehaviour
{
    public string group;
    public Vector3 pivot, endPivot;
    public Quaternion endRotation = Quaternion.identity;
    public float seconds = 1;
    public Transform[] parts;
    public bool moved;
    public Bounds keepOpen; // opens by itself, and cannot be closed, while the player is in here

    public static readonly List<Door> All = new List<Door>();
    Vector3[] positions;
    Quaternion[] rotations;
    float t;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        if (!moved && HoldsPlayer()) moved = true;
        float goal = moved ? 1 : 0;
        if (!Mathf.Approximately(t, goal)) SetPose(Mathf.MoveTowards(t, goal, Time.deltaTime / seconds));
    }

    bool HoldsPlayer() => keepOpen.size != Vector3.zero && Camera.main != null && keepOpen.Contains(ExplorerController.Where);

    public void SetPose(float value)
    {
        if (positions == null)
        {
            positions = System.Array.ConvertAll(parts, p => p.position);
            rotations = System.Array.ConvertAll(parts, p => p.rotation);
        }
        t = value;
        float s = Mathf.SmoothStep(0, 1, t);
        var turn = Quaternion.Slerp(Quaternion.identity, endRotation, s);
        var at = Vector3.Lerp(pivot, endPivot, s);
        for (int i = 0; i < parts.Length; i++)
            parts[i].SetPositionAndRotation(at + turn * (positions[i] - pivot), turn * rotations[i]);
    }

    /// Distance from a point to the door, measured to its solid or visible parts.
    public float Distance(Vector3 point)
    {
        float best = float.MaxValue;
        foreach (var p in parts)
        {
            var r = p.GetComponent<Renderer>();
            if (r != null) best = Mathf.Min(best, Mathf.Sqrt(r.bounds.SqrDistance(point)));
        }
        return best;
    }

    public static Door Nearest(Vector3 point, float reach)
    {
        Door found = null;
        foreach (var d in All)
        {
            float x = d.Distance(point);
            if (x < reach) { reach = x; found = d; }
        }
        return found;
    }

    public void Toggle()
    {
        bool to = !moved;
        foreach (var d in All) if (d.group == group) d.moved = to;
    }
}
