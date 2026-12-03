using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

// PUT THIS SCRIPT ON THE PLAYER (it needs a Collider on the same object).
// Every quicksand mesh needs: its normal Mesh Collider (not a trigger) and the tag "Quicksand".
//
// HOW IT WORKS
// 1. DETECT:  rays shoot down from the player's center AND from a ring of points around
//             its "feet" (Raycast, Section 23). The QTE starts only when the player is
//             standing on the ground and EVERY ray finds Quicksand.
// 2. QTE:     the player sinks and must press SPACE (or tap) 'pressesNeeded' times
//             within 'timeLimit' seconds.
// 3. SUCCESS: the player is flung back out ("yeet") in a low, wide arc toward the solid
//             ground he came from, with no control until he lands (Coroutine, Section 20).
// 4. TOO DEEP: if he is farther than 'maxYeetDistance' from solid ground there is no QTE:
//             he just sinks slowly to his death.
// 5. FAIL:    the player dies.
public class PlayerQuicksand : MonoBehaviour
{
    // ----- Detection -----
    [SerializeField] private float footSize = 0.9f;          // 1 = the player's full width must be over sand
    [SerializeField] private float groundTolerance = 0.1f;   // how close to the ground counts as "standing"
    [SerializeField] private float slopeAllowance = 0.5f;    // extra ray length so sloped sand still works

    // ----- QTE -----
    [SerializeField] private float timeLimit = 3f;
    [SerializeField] private int pressesNeeded = 10;

    // ----- Sinking -----
    [SerializeField] private float sinkDepth = 1.5f;         // how deep you are when time runs out
    [SerializeField] private float liftPerPress = 0.1f;      // each press pulls you up a little

    // ----- Escape ("yeet") -----
    [SerializeField] private float maxYeetDistance = 6f;     // farther than this from solid ground = no escape
    [SerializeField] private float landingMargin = 1.5f;     // how far past the sand edge we try to land
    [SerializeField] private float yeetSpeed = 8f;           // flying speed (units per second)
    [SerializeField] private float arcHeight = 0.6f;         // small = low, wide arc
    [SerializeField] private float escapeCooldown = 1f;      // seconds you can't be caught again after landing

    // ----- No way out -----
    [SerializeField] private float doomedSinkTime = 5f;      // seconds of the slow death
    [SerializeField] private float doomedDepth = 2f;

    // Drag here every script that must stop while you are stuck or flying (movement, jump...)
    [SerializeField] private MonoBehaviour[] scriptsToDisable;

    // Optional on-screen text (TextMeshPro)
    [SerializeField] private TMP_Text promptText;

    // Hook sounds, effects or a Game Over panel here in the Inspector (Section 27)
    public UnityEvent onStuck;
    public UnityEvent onYeet;
    public UnityEvent onEscaped;
    public UnityEvent onDeath;

    private Rigidbody rb;
    private CharacterController characterController;
    private Collider playerCollider;
    private RigidbodyConstraints originalConstraints;

    private bool isStuck = false;        // sinking (QTE or slow death)
    private bool isDoomed = false;       // too deep: no QTE
    private bool isYeeting = false;      // flying out of the sand
    private bool isDead = false;

    private float timer;
    private float cooldownTimer = 0f;
    private int pressCount;

    private Vector3 startPosition;       // where the sand caught us
    private Vector3 lastSafePosition;    // last spot where we stood on solid ground
    private float lastSafeGroundY;       // height of that solid ground
    private Vector3 yeetDirection;       // flat direction toward where we came from
    private float pivotHeight;           // how high the player's pivot sits above the ground

    // Measured once from the collider, so it works for a sphere, a capsule, a character...
    private Vector3 centerOffset;
    private float halfHeight;
    private float footRadius;
    private Vector3[] footDirections;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        characterController = GetComponent<CharacterController>();
        playerCollider = GetComponent<Collider>();

        // 8 flat directions around the feet
        footDirections = new Vector3[]
        {
            new Vector3(0, 0, 1),  new Vector3(0, 0, -1),
            new Vector3(1, 0, 0),  new Vector3(-1, 0, 0),
            new Vector3(1, 0, 1).normalized,   new Vector3(1, 0, -1).normalized,
            new Vector3(-1, 0, 1).normalized,  new Vector3(-1, 0, -1).normalized
        };
    }

    private void Start()
    {
        if (playerCollider == null)
        {
            Debug.LogError("PlayerQuicksand needs a Collider on the player.");
            enabled = false;
            return;
        }

        // Measure the player's size ONCE. (A collider's bounds can lag behind Transform moves,
        // so we don't read them every frame. SyncTransforms makes sure they are up to date now.)
        Physics.SyncTransforms();
        Bounds b = playerCollider.bounds;
        centerOffset = b.center - transform.position;
        halfHeight = b.extents.y;
        footRadius = Mathf.Min(b.extents.x, b.extents.z) * footSize;

        lastSafePosition = transform.position;
        lastSafeGroundY = transform.position.y - halfHeight;
        ClearPrompt();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (!isStuck && !isYeeting && !isDead && cooldownTimer <= 0f)
            CheckForQuicksand();

        if (!isStuck) return;

        // 1. Countdown
        timer -= Time.deltaTime;
        timer = Mathf.Max(timer, 0f);

        // Too deep: no QTE, just sink slowly
        if (isDoomed)
        {
            DoomedSink();
            return;
        }

        // 2. Count presses
        if (PressedThisFrame())
            pressCount++;

        // 3. Sink over time, and get pulled up a little by each press
        float timeUsed = timeLimit - timer;
        float depth = (timeUsed / timeLimit) * sinkDepth - pressCount * liftPerPress;
        depth = Mathf.Max(depth, 0f);
        transform.position = startPosition + Vector3.down * depth;

        // 4. Show the prompt
        if (promptText != null)
        {
            promptText.text = "THE SANDS HUNGER!\nMASH [SPACE]: " + pressCount + " / " + pressesNeeded
                              + "\nTime: " + Mathf.CeilToInt(timer);
        }

        // 5. Win or lose
        if (pressCount >= pressesNeeded)
            Escape();
        else if (timer <= 0f)
            Die(sinkDepth);
    }

    // ---------------------------------------------------------------- DETECTION

    private void CheckForQuicksand()
    {
        Vector3 center = transform.position + centerOffset;

        // 1. Are we standing on something? (short ray from the center)
        RaycastHit centerHit;
        if (!RayDown(center, halfHeight + groundTolerance, out centerHit))
            return;   // in the air: do nothing (this is what stops the "floating" start)

        // 2. Solid ground: remember this spot, nothing else to do
        if (!centerHit.collider.CompareTag("Quicksand"))
        {
            lastSafePosition = transform.position;
            lastSafeGroundY = centerHit.point.y;
            return;
        }

        // 3. Sand under the center: is the WHOLE foot on sand?
        if (AllFeetOnSand(center))
            StartQuicksand(centerHit);
    }

    private bool AllFeetOnSand(Vector3 center)
    {
        for (int i = 0; i < footDirections.Length; i++)
        {
            Vector3 origin = center + footDirections[i] * footRadius;

            RaycastHit hit;
            if (!RayDown(origin, halfHeight + slopeAllowance, out hit))
                return false;                          // nothing below this point
            if (!hit.collider.CompareTag("Quicksand"))
                return false;                          // this part of the foot is on solid ground
        }
        return true;
    }

    // A ray straight down that ignores trigger colliders
    private bool RayDown(Vector3 origin, float length, out RaycastHit hit)
    {
        return Physics.Raycast(origin, Vector3.down, out hit, length,
                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // ---------------------------------------------------------------- STUCK

    private void StartQuicksand(RaycastHit centerHit)
    {
        isStuck = true;

        // Sit exactly on the sand surface (removes any small gap)
        startPosition = transform.position;
        float gap = centerHit.distance - halfHeight;
        if (gap > 0f)
            startPosition += Vector3.down * gap;
        transform.position = startPosition;
        pivotHeight = startPosition.y - centerHit.point.y;

        // How far into the sand did we get? = flat distance back to the last solid ground
        Vector3 toSafe = lastSafePosition - startPosition;
        toSafe.y = 0f;
        float distanceCovered = toSafe.magnitude;

        if (distanceCovered > 0.05f)
            yeetDirection = toSafe.normalized;
        else
            yeetDirection = -transform.forward;

        // Too deep (middle of a pit, far end by the pyramid...): there is no way out
        isDoomed = distanceCovered > maxYeetDistance;
        timer = isDoomed ? doomedSinkTime : timeLimit;
        pressCount = 0;

        SetScriptsEnabled(false);   // no walking or jumping while stuck

        if (characterController != null)
            characterController.enabled = false;   // lets us move the transform directly

        if (rb != null)
        {
            originalConstraints = rb.constraints;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }

        onStuck?.Invoke();

        if (isDoomed)
        {
            if (promptText != null)
                promptText.text = "THE SANDS CLAIM YOU...";
            Debug.Log("Too deep in the quicksand... there is no way out.");
        }
        else
        {
            Debug.Log("Quicksand! Press SPACE repeatedly to escape!");
        }
    }

    private void DoomedSink()
    {
        float timeUsed = doomedSinkTime - timer;
        float depth = (timeUsed / doomedSinkTime) * doomedDepth;
        transform.position = startPosition + Vector3.down * depth;

        if (timer <= 0f)
            Die(doomedDepth);
    }

    private bool PressedThisFrame()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            return true;

        // Mobile: a tap anywhere on the screen counts too (Section 22)
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            return true;

        return false;
    }

    // ---------------------------------------------------------------- ESCAPE (YEET)

    private void Escape()
    {
        isStuck = false;
        isYeeting = true;
        ClearPrompt();

        Vector3 from = transform.position;       // we may still be a bit sunk: the arc starts from here
        Vector3 to = FindLandingPoint();

        Vector3 flat = to - from;
        flat.y = 0f;
        float duration = Mathf.Max(flat.magnitude / yeetSpeed, 0.5f);

        onYeet?.Invoke();
        Debug.Log("You tore free and were flung out of the sand!");
        StartCoroutine(YeetRoutine(from, to, duration));
    }

    // A spot on solid ground behind us: where we came from, plus a margin so we land clear of the sand
    private Vector3 FindLandingPoint()
    {
        for (float extra = landingMargin; extra >= 0f; extra -= 0.5f)
        {
            Vector3 spot = lastSafePosition + yeetDirection * extra;

            RaycastHit hit;
            if (RayDown(spot + Vector3.up * 2f, 6f, out hit)
                && !hit.collider.CompareTag("Quicksand")
                && Mathf.Abs(hit.point.y - lastSafeGroundY) < 0.6f)    // same level, not a wall or a drop
            {
                return new Vector3(spot.x, hit.point.y + pivotHeight, spot.z);
            }
        }

        return lastSafePosition;   // worst case: exactly where we last stood
    }

    // Moves the player along a low arc from 'from' to 'to'. He has no control until it ends.
    private IEnumerator YeetRoutine(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Min(elapsed / duration, 1f);          // 0 = start, 1 = landed

            Vector3 pos = Vector3.Lerp(from, to, u);
            pos.y += Mathf.Sin(u * Mathf.PI) * arcHeight;         // little hop in the middle
            transform.position = pos;

            yield return null;
        }

        transform.position = to;
        Land();
    }

    private void Land()
    {
        isYeeting = false;
        cooldownTimer = escapeCooldown;
        lastSafePosition = transform.position;

        if (characterController != null)
            characterController.enabled = true;

        if (rb != null)
            rb.constraints = originalConstraints;

        SetScriptsEnabled(true);   // control comes back only now
        onEscaped?.Invoke();
        Debug.Log("You landed on solid ground.");
    }

    // ---------------------------------------------------------------- DEATH

    private void Die(float finalDepth)
    {
        isStuck = false;
        isDead = true;
        transform.position = startPosition + Vector3.down * finalDepth;

        // The scripts stay disabled and the body stays frozen, so the player stays under the sand
        ClearPrompt();
        onDeath?.Invoke();
        Debug.Log("YOU DIED: The sands have swallowed you whole... the dead do not return.");
    }

    // ---------------------------------------------------------------- HELPERS

    private void SetScriptsEnabled(bool value)
    {
        for (int i = 0; i < scriptsToDisable.Length; i++)
        {
            if (scriptsToDisable[i] != null)
                scriptsToDisable[i].enabled = value;
        }
    }

    private void ClearPrompt()
    {
        if (promptText != null)
            promptText.text = "";
    }
}