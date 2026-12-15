using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public sealed class SicklePickup : MonoBehaviour
{
    [SerializeField] private Text hint;
    [SerializeField] private Material surface;
    [SerializeField] private float pickupRange = 2.5f;
    [SerializeField] private float swingDuration = 0.48f;
    [SerializeField] private KeyCode pickupKey = KeyCode.F;
    [SerializeField] private KeyCode dropKey = KeyCode.G;
    [SerializeField] private float swingReach = 2.65f;
    [SerializeField] private Vector3 gripAngles = new Vector3(-10, -80, -12);

    private Transform item;
    private Transform mount;
    private Behaviour movement;
    private bool firstPerson, held;
    private float swing;
    private Vector3 rest;
    private readonly System.Collections.Generic.List<Material> colors = new();

    private void Start()
    {
        var player = GetComponent<PlayerMovement>();
        firstPerson = player != null;
        movement = firstPerson ? (Behaviour)player : GetComponent<TempPlayerController>();
        mount = firstPerson ? player.playerCamera : transform;
        rest = firstPerson ? new Vector3(.31f,-.17f,.69f) : new Vector3(.77f,.14f,.27f);
        var model = Resources.Load<GameObject>("HabibaSickle");
        if (!model || !mount) { enabled = false; Debug.LogError("Missing pickup model or mount.", this); return; }

        item = new GameObject("Sickle Pickup").transform;
        var mesh = Instantiate(model, item).transform;
        var parts = mesh.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) { enabled = false; return; }
        var bounds = parts[0].bounds;
        foreach (var part in parts)
        {
            bounds.Encapsulate(part.bounds);
            if (!surface) continue;
            var mats = part.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var original = mats[i];
                var mat = new Material(surface);
                mat.color = original && original.name.ToLowerInvariant().Contains("brown")
                    ? new Color(.48f,.22f,.08f) : new Color(.78f,.81f,.84f);
                colors.Add(mat);
                mats[i] = mat;
            }
            part.sharedMaterials = mats;
        }
        mesh.position -= bounds.center;
        var size = bounds.size;
        if (size.z > size.y && size.z > size.x) mesh.RotateAround(item.position, Vector3.right, -90);
        else if (size.x > size.y) mesh.RotateAround(item.position, Vector3.forward, 90);
        item.localScale = Vector3.one * ((firstPerson ? .58f : 1.05f) / Mathf.Max(.001f,size.x,size.y,size.z));
        Place(firstPerson ? 2.1f : 1.7f);
    }

    private void Place(float distance)
    {
        var origin = transform.position + Vector3.up * .35f;
        if (Physics.Raycast(origin, transform.forward, out var wall, distance, ~0, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(.65f, wall.distance - .25f);
        var point = origin + transform.forward * distance;
        if (!Physics.Raycast(point, Vector3.down, out var ground, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (held) return;
            ground.point = transform.position + transform.forward * distance;
        }
        item.SetParent(null, true);
        item.position = ground.point + Vector3.up * (firstPerson ? .64f : .62f);
        item.rotation = transform.rotation * Quaternion.Euler(0,90,0);
        held = false;
        swing = 0;
    }

    private bool carrying;
    public bool Held => held && !carrying;
    public bool Carrying => carrying;

    public void SetCarrying(bool value, Vector3 pickupPosition = default)
    {
        carrying = value;
        swing = 0;
        if (!value || !held || !item) return;
        item.SetParent(null,true);
        item.SetPositionAndRotation(pickupPosition, transform.rotation * Quaternion.Euler(0,90,0));
        held = false;
    }
    public bool CanTake => !carrying && item && !held && Nearby;
    private bool Ready => !carrying && (!(movement is PlayerMovement pm) || (pm.canMove && !pm.PanelOpen && !pm.UsedInput)) && Time.timeScale > 0 && movement && movement.isActiveAndEnabled;
    private bool Nearby => (item.position - transform.position).sqrMagnitude <= pickupRange * pickupRange;

    private void Update()
    {
        if (!Ready || !item) return;
        var pad = (movement as PlayerMovement)?.Pad;
        if (!held)
        {
            item.Rotate(Vector3.up, 45f * Time.deltaTime, Space.World);
            if (!Nearby || (!Input.GetKeyDown(pickupKey) && pad?.Pickup != true)) return;
            held = true;
            item.SetParent(mount, true);
        }
        else if (Input.GetKeyDown(dropKey) || pad?.Pickup == true) { Place(1.45f); return; }
        if (swing <= 0 && (pad?.Attack == true || (pad?.TouchMode != true && Input.touchCount == 0 && Input.GetMouseButtonDown(0))))
            swing = Mathf.Max(.1f, swingDuration);
        float impact = Mathf.Max(.1f, swingDuration) * .5f;
        float before = swing;
        swing = Mathf.Max(0, swing - Time.deltaTime);
        if (before > impact && swing <= impact) HitNearestGuard();
        float t = 1 - swing / Mathf.Max(.1f, swingDuration);
        float arc = t < .25f ? -0.25f * Mathf.SmoothStep(0,1,t/.25f)
            : t < .6f ? Mathf.SmoothStep(-.25f,1,(t-.25f)/.35f)
            : Mathf.SmoothStep(1,0,(t-.6f)/.4f);
        item.localPosition = rest + new Vector3(firstPerson ? -.43f : -.58f, .07f, firstPerson ? .13f : .75f) * arc;
        item.localRotation = Quaternion.Euler(48*arc, -30*arc, 68*arc) * Quaternion.Euler(gripAngles);
    }

    private void HitNearestGuard()
    {
        PyramidGuards target = null;
        float closest = swingReach;
        foreach (var guard in FindObjectsByType<PyramidGuards>(FindObjectsSortMode.None))
        {
            Vector3 delta = guard.transform.position - transform.position;
            delta.y = 0;
            if (delta.magnitude > closest || Vector3.Dot(transform.forward, delta.normalized) < .35f) continue;
            if (!guard.CanReach(transform)) continue;
            closest = delta.magnitude;
            target = guard;
        }
        if (target) target.TakeHit();
    }

    private void LateUpdate()
    {
        if (!hint) return;
        hint.enabled = Ready && item && (held || Nearby);
        if (!hint.enabled) return;

        hint.text = held ? $"{dropKey} - Drop    |    Left Click - Swing"
                         : $"{pickupKey} - Pick up";
    }

    private void OnDisable()
    {
        if (hint) hint.enabled = false;
    }

    private void OnDestroy()
    {
        if (item) Destroy(item.gameObject);
        foreach (var mat in colors) Destroy(mat);
    }
}
