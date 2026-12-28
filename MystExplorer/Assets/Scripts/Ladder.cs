using UnityEngine;

/// Climbed as a whole with E, from either end.
public class Ladder : Usable
{
    public Vector3[] path; // where the player's body goes, from the bottom to the top, relative to this object

    Vector3 At(int i) => transform.TransformPoint(path[i]);
    float ToBottom => Vector3.Distance(ExplorerController.Where, At(0));
    float ToTop => Vector3.Distance(ExplorerController.Where, At(path.Length - 1));
    bool Below => ToBottom < ToTop;

    public override string Prompt => Below ? "climb up" : "climb down";
    public override float Distance(Vector3 point) => ExplorerController.Player.Climbing ? float.MaxValue : Mathf.Min(ToBottom, ToTop);

    public override void Use()
    {
        var way = System.Array.ConvertAll(path, p => transform.TransformPoint(p));
        if (!Below) System.Array.Reverse(way);
        ExplorerController.Player.Climb(way);
    }
}
