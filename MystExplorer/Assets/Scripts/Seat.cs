using UnityEngine;

/// Something to sit in with E. One gets up with E again, or by walking, and is back where one stood.
public class Seat : Usable
{
    public Bounds shape; // what to stand next to
    public Vector3 over; // the eyes when sitting down, before leaning back
    public Vector3 eyes; // the eyes once settled
    public float heading, pitch; // where one looks then, in degrees; up is negative
    public float turn = 100, lowest = 35; // how far the head turns to each side, and down

    bool Taken => ExplorerController.Player.Seat == this;

    public override string Prompt => Taken ? "get up" : "sit down";
    public override float Distance(Vector3 point) => Taken ? 0 : ExplorerController.Player.Seat != null ? float.MaxValue : Mathf.Sqrt(shape.SqrDistance(point));

    public override void Use()
    {
        if (Taken) ExplorerController.Player.GetUp();
        else ExplorerController.Player.Sit(this);
    }
}
