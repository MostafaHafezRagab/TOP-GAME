using UnityEngine;

// Capture a finger on press so sliding across a button never triggers it.
[DefaultExecutionOrder(-100)]
public sealed class ActTouch : MonoBehaviour
{
    public Vector2 Move, Look;
    public bool Jump, Crouch, Pickup, Attack, Use, Run;
    PlayerMovement player;
    SicklePickup pickup;
    int stick = -1, view = -1;
    Vector2 origin;
    bool visible;
    readonly string[] labels = { "Hit", "Jump", "Take", "Use", "Crouch" };
    float Unit => Mathf.Min(Screen.safeArea.width / 8f, Screen.safeArea.height / 5.8f);

    void Awake()
    {
        player = GetComponent<PlayerMovement>();
        pickup = GetComponent<SicklePickup>();
        visible = Application.isMobilePlatform;
    }

    Rect Button(int i)
    {
        var area = Screen.safeArea;
        float u = Unit;
        return new Rect(area.xMax - (1.15f + i % 2 * 1.1f) * u,
            area.yMin + (.2f + i / 2 * 1.03f) * u, u, .88f * u);
    }

    int ActionAt(Vector2 point)
    {
        for (int i = 0; i < labels.Length; i++)
            if (Button(i).Contains(point)) return i;
        return -1;
    }

    public bool Reserved(Vector2 point) =>
        point.x < Screen.width * .43f || ActionAt(point) >= 0;

    bool Active => player && player.isActiveAndEnabled && player.canMove &&
                   !player.PanelOpen && Time.timeScale > 0;

    void Update()
    {
        Jump = Crouch = Pickup = Attack = Use = Run = false;
        Move = Look = Vector2.zero;
        if (!Active || Input.touchCount == 0)
        {
            stick = view = -1;
            return;
        }
        visible = true;
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            int id = t.fingerId;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                if (stick == id) stick = -1;
                if (view == id) view = -1;
                continue;
            }
            if (t.phase == TouchPhase.Began)
            {
                switch (ActionAt(t.position))
                {
                    case 0: Attack = true; continue;
                    case 1: Jump = true; continue;
                    case 2: Pickup = true; continue;
                    case 3: Use = true; continue;
                    case 4: Crouch = true; continue;
                }
                if (Reserved(t.position))
                {
                    if (stick < 0) { stick = id; origin = t.position; }
                }
                else if (view < 0) view = id;
            }
            if (stick == id)
            {
                Vector2 axis = (t.position - origin) / Mathf.Max(1, Unit * .8f);
                Run = axis.magnitude > 1.25f;
                Move = Vector2.ClampMagnitude(axis, 1);
            }
            if (view == id && t.phase == TouchPhase.Moved)
                Look = t.deltaPosition * (65f / Screen.height);
        }
    }

    static Rect Flip(Rect rect)
    {
        rect.y = Screen.height - rect.yMax;
        return rect;
    }

    void OnGUI()
    {
        if (!visible || !Active || Event.current.type != EventType.Repaint) return;
        float u = Unit;
        var style = new GUIStyle(GUI.skin.box) {
            fontSize = Mathf.RoundToInt(.21f * u), alignment = TextAnchor.MiddleCenter
        };
        labels[2] = pickup && pickup.Held ? "Drop" : "Take";
        for (int i = 0; i < labels.Length; i++)
            GUI.Box(Flip(Button(i)), labels[i], style);
        Vector2 center = stick < 0 ? Screen.safeArea.min + Vector2.one * (1.25f * u) : origin;
        GUI.Box(Flip(new Rect(center - Vector2.one * (.9f*u), Vector2.one * (1.8f*u))),
            stick < 0 ? "Move" : Run ? "Run" : "", style);
        if (stick >= 0)
            GUI.Box(Flip(new Rect(center + Move * (.7f*u) - Vector2.one * (.2f*u),
                Vector2.one * (.4f*u))), "", style);
    }
}
