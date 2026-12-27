using UnityEngine;

/// Works a group of doors from a distance: a button, a lever.
public class Handle : Usable
{
    public string group, on = "open", off = "close";

    Door Target => Door.All.Find(d => d.group == group);

    public override string Prompt => Target.moved ? off : on;
    public override float Distance(Vector3 point) => Target == null || !Target.Settled ? float.MaxValue : Vector3.Distance(point, transform.position);
    public override void Use() { Door.Move(group, !Target.moved); }
}
