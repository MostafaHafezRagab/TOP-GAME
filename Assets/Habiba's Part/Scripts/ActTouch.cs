using UnityEngine;
using UnityEngine.EventSystems;

// Each finger owns its action until release. Dragging across the HUD cannot fire other buttons.
[DefaultExecutionOrder(-100)]
public sealed class ActTouch : MonoBehaviour
{
    public Vector2 Move, Look;
    public bool Jump, Crouch, CrouchHeld, Pickup, Attack, Use, Run;
    public Vector2? WorldTap { get; private set; }
    public bool Preview { get; private set; }
    public bool TouchMode => Preview || Application.isMobilePlatform || Input.touchCount > 0;

    PlayerMovement player;
    SicklePickup pickup;
    PlayerQuicksand sand;
    TouchHud hud;
    const int Free = -999, Mouse = -2;
    int stick = Free, view = Free;
    Vector2 origin, viewStart;
#if UNITY_EDITOR || UNITY_STANDALONE
    Vector2 lastMouse;
#endif
    float viewTime;
    bool dragged, seenTouch;
    readonly int[] fingers = { Free, Free, Free, Free, Free };
    readonly Vector2[] centers = new Vector2[5];
    readonly float[] radii = { .69f, .54f, .48f, .6f, .51f };
    Rect area;
    float unit;
    bool Active => player && player.isActiveAndEnabled && player.useTouch &&
                   player.canMove && !player.PanelOpen && Time.timeScale > 0;

    void Awake()
    {
        player = GetComponent<PlayerMovement>();
        pickup = GetComponent<SicklePickup>();
        sand = GetComponent<PlayerQuicksand>();
#if UNITY_EDITOR || UNITY_STANDALONE
        Preview = player.useTouch && !Application.isMobilePlatform;
        if (Preview)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
#endif
        Layout();
    }

    void Layout()
    {
        area = Screen.safeArea;
        if (area.width < 1 || area.height < 1) area = new Rect(0,0,Screen.width,Screen.height);
        unit = Mathf.Max(1, Mathf.Min(area.width / 8.4f, area.height / 5.8f));
        var corner = new Vector2(area.xMax,area.yMin);
        centers[0] = corner + new Vector2(-1.04f,1.03f)*unit;
        centers[1] = corner + new Vector2(-.83f,2.5f)*unit;
        centers[2] = corner + new Vector2(-3.58f,.7f)*unit;
        centers[3] = corner + new Vector2(-2.14f,2.02f)*unit;
        centers[4] = corner + new Vector2(-2.37f,.7f)*unit;
    }

    void Clear()
    {
        Move = Look = Vector2.zero;
        WorldTap = null;
        Jump = Crouch = Pickup = Attack = Use = Run = CrouchHeld = false;
        stick = view = Free;
        for (int i=0;i<fingers.Length;i++) fingers[i] = Free;
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKeyDown(KeyCode.M) && Active)
        {
            Preview = !Preview;
            Cursor.lockState = Preview || !player.lockCursorOnStart ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
            Clear();
            return;
        }
#endif
        if (Screen.safeArea != area) { Layout(); Clear(); }
        if (!Active || !TouchMode) { Clear(); return; }
        WorldTap = null;
        Jump = Crouch = Pickup = Attack = Use = Run = false;
        Move = Look = Vector2.zero;
        if (Input.touchCount > 0) seenTouch = true;
        for (int i=0;i<Input.touchCount;i++)
        {
            var t = Input.GetTouch(i);
            Sample(t.fingerId,t.position,t.deltaPosition,t.phase);
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Preview && Input.touchCount == 0)
        {
            Vector2 p = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Sample(Mouse,p,Vector2.zero,TouchPhase.Began);
            else if (Input.GetMouseButtonUp(0)) Sample(Mouse,p,p-lastMouse,TouchPhase.Ended);
            else if (Input.GetMouseButton(0)) Sample(Mouse,p,p-lastMouse,TouchPhase.Moved);
            lastMouse = p;
        }
#endif
        if (Input.touchCount == 0 && !Preview) Clear();
        CrouchHeld = fingers[4] != Free;
    }

    void Sample(int id, Vector2 p, Vector2 delta, TouchPhase phase)
    {
        if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
        {
            if (stick == id) stick = Free;
            if (view == id)
            {
                if (phase == TouchPhase.Ended && !dragged && Time.unscaledTime-viewTime <= player.tapMaxTime &&
                    Vector2.Distance(p,viewStart) <= TapDistance) WorldTap = p;
                view = Free;
            }
            for (int i=0;i<fingers.Length;i++) if (fingers[i]==id) fingers[i]=Free;
            return;
        }
        if (phase == TouchPhase.Began)
        {
            if (!area.Contains(p)) return;
            for (int i=0;i<centers.Length;i++)
            {
                if (Vector2.Distance(p,centers[i]) > unit*radii[i]) continue;
                if (fingers[i] != Free) return;
                fingers[i] = id;
                switch (i)
                {
                    case 0: Attack = true; break;
                    case 1: Jump = true; break;
                    case 2: Pickup = true; break;
                    case 3: Use = true; break;
                    case 4: Crouch = true; break;
                }
                return;
            }
            if (p.x < area.xMin + area.width*.43f)
            {
                if (stick == Free) { stick=id; origin=p; }
            }
            else if (view == Free && (!EventSystem.current ||
                     !EventSystem.current.IsPointerOverGameObject(id == Mouse ? -1 : id)))
            {
                view=id; viewStart=p; viewTime=Time.unscaledTime; dragged=false;
            }
        }
        if (stick==id)
        {
            Vector2 axis = (p-origin)/unit;
            float strength = Mathf.InverseLerp(.09f,.8f,axis.magnitude);
            Move = axis.normalized * strength;
            Run = axis.y > .94f;
        }
        if (view==id && phase==TouchPhase.Moved)
        {
            if (!dragged && Vector2.Distance(p,viewStart) > TapDistance)
            {
                dragged = true;
                delta = p-viewStart;
            }
            if (dragged) Look = delta * (player.touchSensitivity * 65f / Mathf.Max(1,area.height));
        }
    }

    float TapDistance => Mathf.Min(player.tapMaxMove, unit*.09f);

    void LateUpdate()
    {
        bool mobile = player.useTouch && (Preview || seenTouch || Application.isMobilePlatform);
        bool escape = mobile && sand && sand.AwaitingEscape && Time.timeScale > 0;
        if (!mobile || (!Active && !escape))
        {
            hud?.Hide();
            return;
        }
        hud ??= new TouchHud();
        Vector2 center = stick == Free ? area.min + Vector2.one*(1.44f*unit) : origin;
        center.x = Mathf.Clamp(center.x,area.xMin+unit,area.xMax-unit);
        center.y = Mathf.Clamp(center.y,area.yMin+unit,area.yMax-unit);
        hud.Draw(unit,center,Move,centers,radii,fingers,Free,player,pickup,escape ? sand : null);
    }

    void OnApplicationFocus(bool focused) { if (!focused) Clear(); }
    void OnDisable() { Clear(); hud?.Hide(); }
    void OnDestroy() { hud?.Dispose(); }
}

