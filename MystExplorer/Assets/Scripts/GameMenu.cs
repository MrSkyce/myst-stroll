using UnityEngine;

/// The menu at the top right, opened and closed with Esc: the hour, the sound, and in the standalone app how finely it draws, and Quit.
/// The pointer is free while it is open. While it is closed, only the time shows, faintly.
public class GameMenu : MonoBehaviour
{
    static GameMenu current;
    TimeOfDay time;
    bool open;

    /// Not part of the scene, so that an older scene has it too.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var time = FindFirstObjectByType<TimeOfDay>();
        if (time == null) return;
        current = new GameObject("Menu").AddComponent<GameMenu>();
        current.time = time;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Open(!open);
        else if (open && Cursor.lockState == CursorLockMode.Locked) open = false; // the player clicked back into the game
    }

    void Open(bool show)
    {
        open = show;
        Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = show;
    }

    public static float Scale => Mathf.Max(1, Screen.height / 900f);

    /// The pointer, in the menu's units.
    static Vector2 Pointer => new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / Scale;

    /// To call first in OnGUI: larger texts and buttons on a very fine screen, and the right pointer for them.
    /// Unity misplaces it for buttons whenever the app draws less finely than the screen, so none could be clicked.
    public static void BeginGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        if (!Application.isEditor && Event.current.isMouse) Event.current.mousePosition = Pointer;
    }

    static Rect Panel => new Rect(Screen.width / Scale - 236, 8, 228, Application.isEditor ? 84 : 144);

    /// The pointer is over the open menu: a click there must not capture the mouse again.
    public static bool UnderPointer => current != null && current.open && Panel.Contains(Pointer);

    void OnGUI()
    {
        BeginGUI();
        int minutes = Mathf.FloorToInt(time.hour * 60) % 1440;
        string clock = $"{minutes / 60:00}:{minutes % 60:00}";
        if (!open)
        {
            GUI.color = new Color(1, 1, 1, .45f);
            GUI.Label(new Rect(Screen.width / Scale - 66, 8, 58, 24), clock);
            return;
        }
        var r = Panel;
        GUI.color = new Color(1, 1, 1, .85f);
        GUI.Box(r, GUIContent.none);
        GUI.Label(new Rect(r.x + 10, r.y + 5, 50, 22), clock);
        time.followClock = GUI.Toggle(new Rect(r.x + 66, r.y + 5, 130, 22), time.followClock, " Computer time");
        if (GUI.Button(new Rect(r.xMax - 26, r.y + 5, 20, 20), "x")) { Open(false); return; }
        float picked = GUI.HorizontalSlider(new Rect(r.x + 10, r.y + 36, r.width - 20, 16), time.hour, 0, 24);
        if (Mathf.Abs(picked - time.hour) > .001f) { time.hour = picked; time.followClock = false; }
        GUI.Label(new Rect(r.x + 10, r.y + 55, 50, 22), "Sound");
        float loud = GUI.HorizontalSlider(new Rect(r.x + 66, r.y + 61, r.width - 76, 16), Ambience.Volume, 0, 1);
        if (Mathf.Abs(loud - Ambience.Volume) > .001f) Ambience.Volume = loud;
        if (Application.isEditor) return;
        var row = new Rect(r.x + 10, r.y + 84, r.width - 20, 22);
        if (ScreenSize.Choices.Length == 1) GUI.Label(row, ScreenSize.Names[0] + ": the screen's only size");
        else
        {
            int size = GUI.Toolbar(row, ScreenSize.Chosen, ScreenSize.Names);
            if (size != ScreenSize.Chosen) ScreenSize.Choose(size);
        }
        row.y += 30;
        if (GUI.Button(row, "Quit")) Application.Quit();
    }
}
