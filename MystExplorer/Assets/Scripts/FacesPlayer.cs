using UnityEngine;

/// Flat pictures that always show their front: flames stay upright, halos face the eye.
public class FacesPlayer : MonoBehaviour
{
    public Transform[] upright, full;

    void LateUpdate() { if (Camera.main != null) Face(Camera.main.transform.position); }

    public void Face(Vector3 eye)
    {
        foreach (var t in full) t.rotation = Quaternion.LookRotation(t.position - eye);
        foreach (var t in upright)
        {
            var away = t.position - eye;
            away.y = 0;
            if (away.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(away);
        }
    }
}
