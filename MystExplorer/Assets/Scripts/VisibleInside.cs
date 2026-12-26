using UnityEngine;

/// Shows this group only while the viewer is inside one of the areas: for interiors stored next to the outdoor scenery.
public class VisibleInside : MonoBehaviour
{
    public Bounds[] areas;
    public GameObject[] also = new GameObject[0]; // single objects that belong to the same interior
    public bool alwaysShow;

    void Update()
    {
        if (Camera.main != null) Refresh(ExplorerController.Where);
    }

    public void Refresh(Vector3 eye)
    {
        bool show = alwaysShow || System.Array.Exists(areas, a => a.Contains(eye));
        foreach (Transform child in transform)
            if (child.gameObject.activeSelf != show) child.gameObject.SetActive(show);
        foreach (var g in also)
            if (g.activeSelf != show) g.SetActive(show);
    }
}
