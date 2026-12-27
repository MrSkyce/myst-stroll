using System.Collections.Generic;
using UnityEngine;

/// Something the player can act on with E from close by.
public abstract class Usable : MonoBehaviour
{
    static readonly List<Usable> present = new List<Usable>();

    protected virtual void OnEnable() { present.Add(this); }
    protected virtual void OnDisable() { present.Remove(this); }

    /// What E does now, shown on screen.
    public abstract string Prompt { get; }
    public abstract float Distance(Vector3 point);
    public abstract void Use();

    public static Usable Nearest(Vector3 point, float reach)
    {
        Usable found = null;
        foreach (var u in present)
        {
            float x = u.Distance(point);
            if (x < reach) { reach = x; found = u; }
        }
        return found;
    }
}
