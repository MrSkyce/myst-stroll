using UnityEngine;

/// The panel over the planetarium's chair: from the chair, E while looking at it tips it out of the way of the sky, or back.
public class ChairPanel : Door
{
    public Seat seat;
    public Bounds face; // around the panel, in its start pose

    public override string Prompt => moved ? "pull the panel back" : "push the panel away";

    /// Comes before getting up when looked at, and is out of reach from anywhere but the chair.
    public override float Distance(Vector3 point)
    {
        if (ExplorerController.Player.Seat != seat) return float.MaxValue;
        var back = Quaternion.Inverse(parts[0].rotation * Quaternion.Inverse(start));
        var eye = Camera.main.transform;
        return face.IntersectRay(new Ray(pivot + back * (eye.position - pivot), back * eye.forward)) ? -1 : float.MaxValue;
    }

    Quaternion start;
    void Awake() { start = parts[0].rotation; }
}
