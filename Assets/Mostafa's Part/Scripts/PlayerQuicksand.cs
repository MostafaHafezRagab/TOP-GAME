using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

// PUT THIS SCRIPT ON THE PLAYER (the same object that has PlayerMovement and the CharacterController).
//
// TAGS (create both in Tag > Add Tag, BEFORE pressing Play):
//   "Quicksand"  = every sand mesh that should swallow the player (needs its normal Mesh Collider)
//   "SafeGround" = the normal earth ground the player may be thrown back onto
//   anything else (pyramid base, walls, fences...) has NO tag and is never an escape spot.
//
// HOW IT WORKS
// 1. CATCH:  rays shoot down from the player's center and from a ring of "feet" points (Raycast).
//            The player is caught when the surface under his CENTER is Quicksand and no foot is over SafeGround.
// 2. LOOK:   at that moment we search around him (16 directions) for the NEAREST SafeGround.
//            Nothing within "Max Escape Distance"  ->  no QTE, he sinks slowly to his death.
// 3. QTE:    otherwise he must press SPACE (or tap) "Presses Needed" times within "Time Limit".
// 4. YEET:   success = he is flung to that nearest SafeGround in a low arc, with no control until he lands.
// 5. FAIL:   time runs out = he dies.
//
// WORKS WITH: the first-person PlayerMovement (CharacterController). It switches PlayerMovement's
// "canMove" / "canLook" flags, so you do NOT need to drag it into "Scripts To Disable".
public class PlayerQuicksand : MonoBehaviour
{
    // ===================================================== DEBUG
    [Header("Debug")]
    [Tooltip("Draws the detection rays in the Scene view (turn Gizmos on) and prints the distance to SafeGround. GREEN = Quicksand, RED = SafeGround, YELLOW = a surface with NO tag, GREY = nothing there. Turn it off when everything works.")]
    [SerializeField] private bool showDebugRays = true;

    // ===================================================== PLAYER CONTROLLER LINK
    [Header("Player controller link")]
    [Tooltip("The first-person controller (PlayerMovement). Leave EMPTY and it is found automatically on this same object.")]
    [SerializeField] private PlayerMovement playerMovement;

    [Tooltip("OFF = you can still turn the camera with the mouse while stuck (recommended, feels better). ON = the camera is frozen while stuck or flying.")]
    [SerializeField] private bool freezeLookWhileStuck = false;

    [Tooltip("ON = the camera freezes when the player dies, so you cannot look around under the sand.")]
    [SerializeField] private bool freezeLookOnDeath = true;

    // ===================================================== DETECTION
    [Header("Detection: when does the sand catch me?")]
    [Tooltip("How far ABOVE the sand surface the player's feet can be and still get caught. Too small: the sand misses you while you run over bumps. Too big: you get caught in the middle of a jump.")]
    [SerializeField] private float catchHeight = 0.3f;

    [Range(0.1f, 0.95f)]
    [Tooltip("How wide the 'feet' ring is, as a fraction of the player's width. 0.9 = almost the full width. The player is NOT caught while any part of this ring is over SafeGround, so a bigger value means he must be deeper in the sand.")]
    [SerializeField] private float footSize = 0.9f;

    [Tooltip("Extra length for the foot rays so sloped sand still works. Raise it if the sand is steep.")]
    [SerializeField] private float slopeAllowance = 0.5f;

    // ===================================================== QTE
    [Header("QTE")]
    [Tooltip("Seconds the player has to finish the button mashing.")]
    [SerializeField] private float timeLimit = 3f;

    [Tooltip("How many SPACE presses (or screen taps) are needed to escape.")]
    [SerializeField] private int pressesNeeded = 10;

    // ===================================================== SINKING
    [Header("Sinking")]
    [Tooltip("How deep the player is when the time runs out (units). The camera sits about 1.7 above the feet, so 1.5 leaves the eyes just above the sand.")]
    [SerializeField] private float sinkDepth = 1.5f;

    [Tooltip("How much each press pulls the player back up (units).")]
    [SerializeField] private float liftPerPress = 0.1f;

    // ===================================================== ESCAPE SEARCH
    [Header("Escape search: where is safe ground?")]
    [Tooltip("THE DOOM LIMIT. If the nearest SafeGround is farther than this (units, measured from the player's center), there is no QTE and he sinks to his death. Select the player in the Hierarchy to see this as a yellow circle in the Scene view.")]
    [SerializeField] private float maxEscapeDistance = 3f;

    [Tooltip("How far we look for SafeGround at all. Keep it BIGGER than Max Escape Distance. It only exists so the Console can print the real distance when the player is doomed.")]
    [SerializeField] private float searchRange = 12f;

    [Range(4, 64)]
    [Tooltip("How many directions we look in around the player. 16 is plenty.")]
    [SerializeField] private int escapeDirections = 16;

    [Tooltip("Distance between the spots we check along each direction (units). Smaller = more precise but more rays.")]
    [SerializeField] private float probeStep = 0.5f;

    [Tooltip("The search rays start this high ABOVE the sand surface. Raise it if the earth around the sand is higher than the sand.")]
    [SerializeField] private float probeHeight = 2f;

    [Tooltip("The search rays reach this far BELOW the sand surface. Raise it if the earth around the sand is lower than the sand.")]
    [SerializeField] private float probeDepth = 3f;

    [Tooltip("How far past the sand's edge the player lands (units), so he lands clear of the sand.")]
    [SerializeField] private float landingPastEdge = 1f;

    // ===================================================== YEET
    [Header("Yeet (the escape flight)")]
    [Tooltip("Flying speed in units per second. Higher = a faster, snappier throw.")]
    [SerializeField] private float yeetSpeed = 8f;

    [Tooltip("How high the little hop in the middle of the flight is. Small = a low, wide, flat arc.")]
    [SerializeField] private float arcHeight = 0.6f;

    [Tooltip("Seconds after landing during which the sand can't catch the player again.")]
    [SerializeField] private float safeTimeAfterLanding = 0.3f;

    // ===================================================== NO WAY OUT
    [Header("No way out (too far from SafeGround)")]
    [Tooltip("How many seconds the slow death takes.")]
    [SerializeField] private float doomedSinkTime = 5f;

    [Tooltip("How deep the player is when the slow death ends (units). More than Sink Depth puts the camera under the sand.")]
    [SerializeField] private float doomedDepth = 2f;

    // ===================================================== HOOKS
    [Header("Hooks")]
    [Tooltip("Extra scripts that must stop while the player is stuck or flying. PlayerMovement is handled automatically, so leave this EMPTY for the first-person controller. Do NOT put this script in the list.")]
    [SerializeField] private MonoBehaviour[] scriptsToDisable;

    [Tooltip("Optional on-screen text (TextMeshPro) for the QTE prompt.")]
    [SerializeField] private TMP_Text promptText;

    // Hook sounds, effects or a Game Over panel here in the Inspector
    public UnityEvent onStuck;
    public UnityEvent onDoomed;
    public UnityEvent onYeet;
    public UnityEvent onEscaped;
    public UnityEvent onDeath;

    // ===================================================== PRIVATE STATE
    private Rigidbody rb;                              // only used by the old sphere test, can be missing
    private CharacterController characterController;   // the first-person body
    private Collider playerCollider;                   // fallback body for objects without a CharacterController
    private RigidbodyConstraints originalConstraints;

    private bool isStuck = false;        // sinking (QTE or slow death)
    private bool isDoomed = false;       // too far from SafeGround: no QTE
    private bool isYeeting = false;      // flying out of the sand
    private bool isDead = false;

    private float timer;
    private float cooldownTimer = 0f;
    private int pressCount;

    private Vector3 startPosition;       // where the sand caught us
    private Vector3 escapeLanding;       // where the yeet will put us
    private float groundY;               // height of the sand surface under us
    private float pivotHeight;           // how high the player's pivot sits above the ground

    // Body measurements. With a CharacterController they are re-read every frame (crouching changes them).
    private Vector3 centerOffset;
    private float halfHeight;
    private float bodyRadius;
    private float footRadius;
    private Vector3[] footDirections;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        characterController = GetComponent<CharacterController>();
        playerCollider = GetComponent<Collider>();

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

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
        if (characterController == null && playerCollider == null)
        {
            Debug.LogError("PlayerQuicksand needs a CharacterController (or a Collider) on the player.");
            enabled = false;
            return;
        }

        if (characterController == null)
        {
            // No CharacterController: measure the collider ONCE. (A collider's bounds can lag behind
            // Transform moves, so SyncTransforms makes sure they are up to date now.)
            Physics.SyncTransforms();
            Bounds b = playerCollider.bounds;
            centerOffset = b.center - transform.position;
            halfHeight = b.extents.y;
            bodyRadius = Mathf.Min(b.extents.x, b.extents.z);
        }

        RefreshBody();
        ClearPrompt();
    }

    // With a CharacterController we read its live size, because PlayerMovement changes it when crouching.
    private void RefreshBody()
    {
        if (characterController != null)
        {
            centerOffset = characterController.center;
            halfHeight = characterController.height * 0.5f;
            bodyRadius = characterController.radius;
        }

        footRadius = bodyRadius * footSize;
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

        // Too far from SafeGround: no QTE, just sink slowly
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

    // ===================================================== 1. CATCH

    private void CheckForQuicksand()
    {
        RefreshBody();
        Vector3 center = transform.position + centerOffset;

        // The surface under the player's CENTER must be Quicksand
        RaycastHit centerHit;
        string below = WhatIsBelow(center, halfHeight + catchHeight, out centerHit);
        if (below != "Quicksand")
            return;

        // ...and no part of his feet may still be over SafeGround
        if (AnyFootOnSafeGround(center))
            return;

        StartQuicksand(centerHit);
    }

    private bool AnyFootOnSafeGround(Vector3 center)
    {
        bool onSafeGround = false;

        for (int i = 0; i < footDirections.Length; i++)
        {
            Vector3 origin = center + footDirections[i] * footRadius;

            RaycastHit hit;
            if (WhatIsBelow(origin, halfHeight + slopeAllowance, out hit) == "SafeGround")
                onSafeGround = true;   // no early exit, so every debug ray gets drawn
        }

        return onSafeGround;
    }

    // What is under this point? Returns "Quicksand", "SafeGround", "Other" (a surface with no tag) or "Nothing"
    private string WhatIsBelow(Vector3 origin, float length, out RaycastHit hit)
    {
        string result = "Nothing";

        if (RayDown(origin, length, out hit))
        {
            if (hit.collider.CompareTag("Quicksand"))
                result = "Quicksand";
            else if (hit.collider.CompareTag("SafeGround"))
                result = "SafeGround";
            else
                result = "Other";
        }

        if (showDebugRays)
        {
            Color color = Color.grey;
            if (result == "Quicksand") color = Color.green;
            else if (result == "SafeGround") color = Color.red;
            else if (result == "Other") color = Color.yellow;
            Debug.DrawRay(origin, Vector3.down * length, color);
        }

        return result;
    }

    // A ray straight down that ignores trigger colliders
    private bool RayDown(Vector3 origin, float length, out RaycastHit hit)
    {
        return Physics.Raycast(origin, Vector3.down, out hit, length,
                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // ===================================================== 2. LOOK FOR SAFE GROUND

    private void StartQuicksand(RaycastHit centerHit)
    {
        isStuck = true;

        // FIRST switch the CharacterController off. A CharacterController ignores (and undoes)
        // transform.position changes while it is enabled.
        if (characterController != null)
            characterController.enabled = false;

        // Sit exactly on the sand surface (removes any small gap, so no floating)
        startPosition = transform.position;
        float gap = centerHit.distance - halfHeight;
        if (gap > 0f)
            startPosition += Vector3.down * gap;
        transform.position = startPosition;
        groundY = centerHit.point.y;
        pivotHeight = startPosition.y - groundY;

        // Where is the nearest SafeGround, and can we reach it?
        float distanceToSafeGround;
        bool found = FindNearestSafeGround(out escapeLanding, out distanceToSafeGround);
        isDoomed = !found || distanceToSafeGround > maxEscapeDistance;

        timer = isDoomed ? doomedSinkTime : timeLimit;
        pressCount = 0;

        SetPlayerControl(false);   // no walking or jumping while stuck

        if (rb != null)
        {
            originalConstraints = rb.constraints;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }

        onStuck?.Invoke();

        if (showDebugRays && found)
            Debug.DrawLine(startPosition, escapeLanding, Color.cyan, 5f);

        if (!found)
        {
            Debug.Log("Too deep in the quicksand: no SafeGround found within " + searchRange
                      + " units. (Are the earth meshes tagged SafeGround?) There is no way out.");
        }
        else if (isDoomed)
        {
            Debug.Log("Too deep in the quicksand: nearest SafeGround is " + distanceToSafeGround.ToString("0.0")
                      + " units away (Max Escape Distance is " + maxEscapeDistance + "). There is no way out.");
        }
        else
        {
            Debug.Log("Quicksand! Nearest SafeGround is " + distanceToSafeGround.ToString("0.0")
                      + " units away. Press SPACE repeatedly to escape!");
        }

        if (isDoomed)
        {
            if (promptText != null)
                promptText.text = "THE SANDS CLAIM YOU...";
            onDoomed?.Invoke();
        }
    }

    // Looks around the player in 'escapeDirections' directions. Walks outward step by step:
    //   Quicksand  -> keep going       SafeGround -> found it (if no wall is in the way)
    //   anything else (pyramid base, wall, hole...) -> this direction is blocked
    // Returns the nearest SafeGround, where to land, and how far away it is.
    private bool FindNearestSafeGround(out Vector3 landing, out float distance)
    {
        landing = startPosition;
        distance = searchRange;
        bool found = false;

        Vector3 center = startPosition + centerOffset;
        float firstSpot = bodyRadius + 0.1f;          // start just outside the player's own body
        float step = Mathf.Max(probeStep, 0.1f);      // never zero (that would loop forever)

        for (int i = 0; i < escapeDirections; i++)
        {
            float angle = i * 360f / escapeDirections * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));

            for (float s = firstSpot; s <= searchRange && s < distance; s += step)
            {
                RaycastHit hit;
                if (!GroundAt(dir, s, out hit))
                    break;                                          // a hole: blocked

                if (hit.collider.CompareTag("Quicksand"))
                    continue;                                       // still sand

                if (!hit.collider.CompareTag("SafeGround"))
                    break;                                          // no tag: blocked

                if (PathIsBlocked(center, dir, s))
                    break;                                          // a wall in the way

                // The nearest SafeGround so far
                found = true;
                distance = s;
                landing = LandingPoint(center, dir, s, hit.point);
                break;
            }
        }

        return found;
    }

    // The solid ground at distance 's' from the player in direction 'dir'
    private bool GroundAt(Vector3 dir, float s, out RaycastHit hit)
    {
        Vector3 spot = startPosition + dir * s;
        Vector3 origin = new Vector3(spot.x, groundY + probeHeight, spot.z);
        return RayDown(origin, probeHeight + probeDepth, out hit);
    }

    // Is there a wall, fence or the pyramid between the player and that spot?
    // (Sand and earth edges don't count, only things with NO tag.)
    private bool PathIsBlocked(Vector3 center, Vector3 dir, float distance)
    {
        RaycastHit hit;
        if (Physics.Raycast(center, dir, out hit, distance,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.CompareTag("Quicksand") && !hit.collider.CompareTag("SafeGround"))
                return true;
        }
        return false;
    }

    // Where the player lands: a little past the edge, if that spot is also SafeGround and the way is clear
    private Vector3 LandingPoint(Vector3 center, Vector3 dir, float s, Vector3 firstSafePoint)
    {
        Vector3 groundPoint = firstSafePoint;

        float farther = s + landingPastEdge;
        RaycastHit hit;
        if (GroundAt(dir, farther, out hit)
            && hit.collider.CompareTag("SafeGround")
            && !PathIsBlocked(center, dir, farther))
        {
            groundPoint = hit.point;
        }

        return groundPoint + Vector3.up * pivotHeight;
    }

    // ===================================================== 3. QTE

    public bool AwaitingEscape => isStuck && !isDoomed && !isDead;
    public string EscapeLabel => $"Tap to escape   {pressCount}/{pressesNeeded}";

    private bool PressedThisFrame()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            return true;

        // Mobile: a tap anywhere on the screen counts too
        if (playerMovement && playerMovement.Pad && playerMovement.Pad.Preview && Input.GetMouseButtonDown(0))
            return true;
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).phase == TouchPhase.Began) return true;

        return false;
    }

    private void DoomedSink()
    {
        float timeUsed = doomedSinkTime - timer;
        float depth = (timeUsed / doomedSinkTime) * doomedDepth;
        transform.position = startPosition + Vector3.down * depth;

        if (timer <= 0f)
            Die(doomedDepth);
    }

    // ===================================================== 4. YEET

    private void Escape()
    {
        isStuck = false;
        isYeeting = true;
        ClearPrompt();

        Vector3 from = transform.position;       // we may still be a bit sunk: the arc starts from here
        Vector3 to = escapeLanding;

        Vector3 flat = to - from;
        flat.y = 0f;
        float duration = Mathf.Max(flat.magnitude / yeetSpeed, 0.5f);

        onYeet?.Invoke();
        Debug.Log("You tore free and were flung onto solid ground!");
        StartCoroutine(YeetRoutine(from, to, duration));
    }

    // Moves the player along a low arc from 'from' to 'to'. He has no control until it ends (Coroutine).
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
        cooldownTimer = safeTimeAfterLanding;

        // The CharacterController comes back on AFTER the position is final
        if (characterController != null)
            characterController.enabled = true;

        if (rb != null)
            rb.constraints = originalConstraints;

        // Forget the old fall speed, otherwise a fall that started before the sand carries over
        if (playerMovement != null)
            playerMovement.ResetVelocity();

        SetPlayerControl(true);   // control comes back only now
        onEscaped?.Invoke();
        Debug.Log("You landed on solid ground.");
    }

    // ===================================================== 5. DEATH

    private void Die(float finalDepth)
    {
        isStuck = false;
        isDead = true;
        transform.position = startPosition + Vector3.down * finalDepth;

        // Movement stays blocked and the body stays frozen, so the player stays under the sand
        if (playerMovement != null && freezeLookOnDeath)
            playerMovement.canLook = false;

        ClearPrompt();
        onDeath?.Invoke();
        Debug.Log("YOU DIED: The sands have swallowed you whole... the dead do not return.");
    }

    // ===================================================== HELPERS

    // Turns player control on or off: PlayerMovement's switches plus any extra scripts in the list
    private void SetPlayerControl(bool allowed)
    {
        if (playerMovement != null)
        {
            playerMovement.canMove = allowed;
            playerMovement.canLook = allowed || !freezeLookWhileStuck;
        }

        SetScriptsEnabled(allowed);
    }

    private void SetScriptsEnabled(bool value)
    {
        if (scriptsToDisable == null) return;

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

    // Select the player in the Hierarchy to see the Max Escape Distance as a yellow circle in the Scene view
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, maxEscapeDistance);
    }
}
