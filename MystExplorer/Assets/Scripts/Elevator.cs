using System.Collections;
using UnityEngine;

/// The tower's elevator: closes its door, travels, opens its door. Worked by the button inside, or called from either floor.
public class Elevator : Usable
{
    public Door cabin;
    public Transform button;
    public Transform[] calls; // where it can be called from: below, above
    public string doors;
    bool busy;

    bool Inside(Vector3 point) => Vector3.Distance(point, button.position) < 1.5f;
    int Floor => cabin.moved ? 1 : 0;

    public override string Prompt => cabin.moved ? "go down" : "go up";

    public override float Distance(Vector3 point)
    {
        if (busy) return float.MaxValue;
        float away = Vector3.Distance(point, calls[1 - Floor].position);
        return Mathf.Min(away, Inside(point) ? Vector3.Distance(point, button.position) * .5f : float.MaxValue); // rather the button than the door next to it
    }

    public override void Use() { StartCoroutine(Travel()); }

    IEnumerator Travel()
    {
        busy = true;
        Lock(true);
        Door.Move(doors, false);
        yield return new WaitUntil(() => Door.All.TrueForAll(d => d.group != doors || d.Settled));
        yield return new WaitForSeconds(.4f);
        cabin.moved = !cabin.moved;
        yield return new WaitUntil(() => cabin.Settled);
        yield return new WaitForSeconds(.4f);
        Door.Move(doors, true);
        Lock(false);
        busy = false;
    }

    /// No opening the door between two floors.
    void Lock(bool on)
    {
        foreach (var d in Door.All) if (d.group == doors) d.remote = on;
    }
}
