using UnityEngine;

/// Climbed as a whole with E, from either end.
public class Ladder : Usable
{
    public Vector3[] path; // where the player's body goes, from the bottom to the top

    bool Below => Vector3.Distance(ExplorerController.Where, path[0]) < Vector3.Distance(ExplorerController.Where, path[path.Length - 1]);

    public override string Prompt => Below ? "climb up" : "climb down";
    public override float Distance(Vector3 point) => ExplorerController.Player.Climbing ? float.MaxValue : Mathf.Min(Vector3.Distance(ExplorerController.Where, path[0]), Vector3.Distance(ExplorerController.Where, path[path.Length - 1]));

    public override void Use()
    {
        var way = (Vector3[])path.Clone();
        if (!Below) System.Array.Reverse(way);
        ExplorerController.Player.Climb(way);
    }
}
