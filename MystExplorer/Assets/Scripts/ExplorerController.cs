using UnityEngine;

/// First-person walk, with a fly mode (F) that ignores collisions, e.g. to pass closed doors.
[RequireComponent(typeof(CharacterController))]
public class ExplorerController : MonoBehaviour
{
    public Transform view;
    public float walkSpeed = 2.5f, runSpeed = 6f, flySpeed = 12f, jumpSpeed = 3.5f, gravity = 9.81f, mouseSensitivity = 2f;

    /// Where the player is, for zones and doors: the body's pivot, about 1 m above the ground (the eyes are higher).
    public static Vector3 Where => Camera.main.transform.parent.position;

    CharacterController body;
    Vector3 spawn;
    float pitch, vertical, eyeHeight, lag, idle;
    bool flying, running;
    public float reach = 2, climbSpeed = 1.8f;
    Usable target;
    Vector3[] way; // the ladder being climbed
    public Seat Seat { get; private set; } // the one being sat in, sitting down and getting up included
    bool gettingUp;
    float settled; // from standing (0) to seated (1)
    Vector3 stood; // where to get up
    Vector2 lookFrom; // heading and pitch when the move began
    const float Afloat = -8; // the body's height with the water at the chest
    UndergroundZones zones;
    Vector3 ashore; // last place on firm ground
    int step;
    public static ExplorerController Player { get; private set; }
    public bool Climbing => way != null;
    float nextSearch;

    void Awake()
    {
        Player = this;
        gameObject.layer = 2; // Ignore Raycast: looking for the ground from inside the body must not find the body
    }

    void Start()
    {
        body = GetComponent<CharacterController>();
        spawn = transform.position;
        eyeHeight = view.localPosition.y;
        view.GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth; // used by the water
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        if (Input.GetMouseButtonDown(0) && !TimeOfDay.UnderPointer && !OverQuit) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * mouseSensitivity, 0);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -89, 89);
            view.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
        if (Input.GetKeyDown(KeyCode.F)) { flying = !flying; body.enabled = !flying; vertical = 0; way = null; Seat = null; }
        if (Time.time > nextSearch) { nextSearch = Time.time + .15f; target = Usable.Nearest(view.position, reach); }
        if (target != null && Input.GetKeyDown(KeyCode.E)) { target.Use(); target = null; }
        if (Input.GetKeyDown(KeyCode.R) || transform.position.y < -60) { Respawn(); return; }
        if (Climbing) { FollowLadder(); return; }
        if (Seat != null) { StaySeated(); return; }
        if (!flying && FellInTheSea()) return;

        var input = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1);
        // Running starts when Shift goes down and ends when it goes up or the player stops: a missed key release cannot keep it on.
        idle = input == Vector3.zero ? idle + Time.deltaTime : 0;
        if (Input.GetKeyDown(KeyCode.LeftShift)) { running = true; idle = 0; }
        if (!Input.GetKey(KeyCode.LeftShift) || idle > .25f) running = false;
        bool fast = running;
        if (flying)
        {
            var move = view.TransformDirection(input);
            if (Input.GetKey(KeyCode.Space)) move += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl)) move += Vector3.down;
            view.localPosition = new Vector3(0, eyeHeight, 0); lag = 0;
            transform.position += move * (flySpeed * (fast ? 3 : 1) * Time.deltaTime);
            return;
        }
        bool walking = body.isGrounded && !Input.GetKeyDown(KeyCode.Space);
        float before = transform.position.y;
        if (body.isGrounded) vertical = walking ? -1f : jumpSpeed;
        else vertical -= gravity * Time.deltaTime;
        body.Move((transform.TransformDirection(input) * (fast ? runSpeed : walkSpeed) + Vector3.up * vertical) * Time.deltaTime);
        if (walking) Settle(before, Time.deltaTime);
        else lag = Mathf.MoveTowards(lag, 0, Time.deltaTime * 2);
        view.localPosition = new Vector3(0, eyeHeight + lag, 0);
    }

    /// Keeps the feet on steps going down, and lets the eyes follow steps smoothly instead of hopping.
    void Settle(float before, float dt)
    {
        if (!body.isGrounded)
        {
            float y = transform.position.y;
            body.Move(Vector3.down * body.stepOffset);
            if (!body.isGrounded) body.Move(Vector3.up * (y - transform.position.y)); // a real drop: let gravity act
        }
        lag = Mathf.Clamp(lag - (transform.position.y - before), -.6f, .6f);
        lag *= Mathf.Exp(-dt * 9);
    }

    /// Puts the player who fell in the sea back on firm ground: neither the ship nor the bridge, which may have sunk.
    bool FellInTheSea()
    {
        if (zones == null) zones = FindFirstObjectByType<UndergroundZones>();
        if (zones == null || zones.Current >= 0) return false;
        if (transform.position.y < Afloat && ashore != Vector3.zero)
        {
            body.enabled = false;
            transform.position = ashore;
            body.enabled = true;
            vertical = 0;
            return true;
        }
        if (body.isGrounded && transform.position.y > Afloat + .5f && Physics.Raycast(transform.position, Vector3.down, out var hit, 1.4f) && !Door.Carries(hit.transform)) ashore = transform.position;
        return false;
    }

    /// Goes along with what moves under the feet. Not by body.Move: walls that move too would stop it.
    public void Carry(Vector3 by)
    {
        transform.position += by;
        Physics.SyncTransforms();
    }

    public void Climb(Vector3[] path)
    {
        way = path; step = 0; vertical = 0; flying = false;
        body.enabled = false;
    }

    void FollowLadder()
    {
        transform.position = Vector3.MoveTowards(transform.position, way[step], climbSpeed * Time.deltaTime);
        if (transform.position == way[step] && ++step == way.Length) { way = null; body.enabled = true; }
    }

    public void Sit(Seat seat)
    {
        Seat = seat; gettingUp = false; settled = 0; stood = transform.position; vertical = 0; lag = 0;
        flying = false; body.enabled = false;
        view.localPosition = new Vector3(0, eyeHeight, 0);
        lookFrom = new Vector2(transform.eulerAngles.y, pitch);
    }

    public void GetUp()
    {
        if (gettingUp || Seat == null) return;
        gettingUp = true;
        lookFrom = new Vector2(transform.eulerAngles.y, pitch);
    }

    void StaySeated()
    {
        if (settled == 1 && !gettingUp)
        {
            // Only the head moves.
            Look(Seat.heading + Mathf.Clamp(Mathf.DeltaAngle(Seat.heading, transform.eulerAngles.y), -Seat.turn, Seat.turn), Mathf.Min(pitch, Seat.lowest));
            if (Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0) GetUp();
            return;
        }
        settled = Mathf.MoveTowards(settled, gettingUp ? 0 : 1, Time.deltaTime / 1.6f);
        // Over the seat first, then back.
        float s = Mathf.SmoothStep(0, 1, settled), done = gettingUp ? 1 - s : s;
        var toEyes = Vector3.up * eyeHeight;
        transform.position = Vector3.Lerp(Vector3.Lerp(stood, Seat.over - toEyes, s), Vector3.Lerp(Seat.over - toEyes, Seat.eyes - toEyes, s), s);
        Look(Mathf.LerpAngle(lookFrom.x, Seat.heading, done), Mathf.Lerp(lookFrom.y, gettingUp ? 0 : Seat.pitch, done));
        if (!gettingUp || settled > 0) return;
        transform.position = stood;
        Seat = null;
        body.enabled = true;
    }

    void Look(float heading, float up)
    {
        transform.rotation = Quaternion.Euler(0, heading, 0);
        pitch = up;
        view.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    void Respawn()
    {
        way = null; Seat = null;
        body.enabled = false;
        transform.position = spawn;
        vertical = 0; flying = false; lag = 0;
        body.enabled = true;
    }

    /// The pointer is over the app's Quit button: a click there must not capture the mouse first.
    static bool OverQuit => !Application.isEditor && Cursor.lockState != CursorLockMode.Locked && new Rect(16, 44, 80, 26).Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / TimeOfDay.Scale);

    void OnGUI()
    {
        float scale = TimeOfDay.Scale; // readable on a very fine screen too
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (target != null) GUI.Label(new Rect(Screen.width / scale / 2 - 60, Screen.height / scale * .7f, 400, 24), "E: " + target.Prompt);
        if (!Application.isEditor && Cursor.lockState != CursorLockMode.Locked && GUI.Button(new Rect(16, 44, 80, 26), "Quit")) Application.Quit();
        if (Time.timeSinceLevelLoad < 12)
            GUI.Label(new Rect(16, 12, 1150, 24), "ZQSD/WASD: move   Shift: run   Space: jump   E: use   F: fly through walls   H: time of day   R: respawn   Esc: free mouse" + (Application.isEditor ? "" : ", quit"));
    }
}
