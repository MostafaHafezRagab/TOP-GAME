using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("walking speed")]
    public float moveSpeed = 5f;

    [Tooltip("running speed, only while the sprint key is held")]
    public float sprintSpeed = 8f;

    [Tooltip("walking speed while crouching")]
    public float crouchSpeed = 2.5f;

    [Tooltip("how high the jump goes")]
    public float jumpHeight = 1.2f;

    [Tooltip("gravity strength. bigger = heavier jump, smaller = floaty (the sign doesn't matter)")]
    public float gravity = -25f;

    [Tooltip("turn this off if the player should never run")]
    public bool canSprint = true;

    [Header("Jump extras")]
    [Tooltip("seconds after walking off an edge where the player can still jump")]
    public float coyoteTime = 0.12f;

    [Tooltip("seconds before landing where a jump press is remembered")]
    public float jumpBufferTime = 0.12f;

    [Tooltip("gravity is multiplied by this while falling, so the way down is faster than the way up. 1 = same as going up")]
    public float fallMultiplier = 1.5f;

    [Tooltip("the fastest the player can fall")]
    public float maxFallSpeed = 50f;

    [Tooltip("off = the player has to stand up before jumping")]
    public bool canJumpWhileCrouching = false;

    [Tooltip("small push down while standing so the player sticks to slopes")]
    public float groundStickForce = 2f;

    [Tooltip("how far under the feet the ground check looks, helps on bumpy floors")]
    public float groundProbeDistance = 0.15f;

    [Header("Camera")]
    [Tooltip("the camera (the eyes). if it is empty it is found by itself")]
    public Transform playerCamera;

    [Tooltip("how fast the mouse turns the camera")]
    public float lookSensitivity = 2f;

    [Tooltip("on = moving the mouse up looks down")]
    public bool invertLookY = false;

    [Tooltip("how far the player can look up and down, in degrees")]
    public float maxLookAngle = 85f;

    [Tooltip("hide and lock the mouse at the start. Esc frees it, a click on the game locks it again")]
    public bool lockCursorOnStart = true;

    [Header("Crouch")]
    [Tooltip("height of the player when standing")]
    public float standingHeight = 2f;

    [Tooltip("height of the player when crouching (cant be lower than 2 x the controller radius)")]
    public float crouchingHeight = 1f;

    [Tooltip("height of the eyes when standing")]
    public float standingCameraHeight = 1.7f;

    [Tooltip("height of the eyes when crouching")]
    public float crouchingCameraHeight = 0.8f;

    [Tooltip("how fast the player goes down and up when crouching")]
    public float crouchSmoothness = 10f;

    [Tooltip("on = press once to crouch and again to stand up. off = crouch only while the key is held")]
    public bool toggleCrouch = true;

    [Tooltip("what counts as a ceiling when standing up. leave it on Everything")]
    public LayerMask ceilingLayers = ~0;

    [Header("Keys")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode crouchKey = KeyCode.C;
    public KeyCode sprintKey = KeyCode.LeftShift;

    [Tooltip("interacts with whatever is in the middle of the screen (set to None to turn it off)")]
    public KeyCode interactKey = KeyCode.E;

    [Header("Body")]
    [Tooltip("child object with the body mesh and collider. it follows the crouch. if it is empty a child called Body is used")]
    public Transform bodyModel;

    [Tooltip("on = you cant see your own body, only its shadow")]
    public bool hideBodyFromOwnCamera = true;

    [Header("Interact (click / tap / key)")]
    [Tooltip("off = the player cant interact with anything")]
    public bool canInteract = true;

    [Tooltip("mouse click. with a locked mouse it uses the middle of the screen")]
    public bool useMouseClick = true;

    [Tooltip("tap on the screen (phones)")]
    public bool useTouch = true;

    [Tooltip("how far away an object can be and still be interacted with")]
    public float interactRange = 3f;

    [Tooltip("which layers can be interacted with")]
    public LayerMask interactMask = ~0;

    [Tooltip("a touch that moves more than this many pixels is a drag, not a tap")]
    public float tapMaxMove = 50f;

    [Tooltip("a touch that is held longer than this many seconds is not a tap")]
    public float tapMaxTime = 0.4f;

    [Tooltip("draws the interact ray and prints what was clicked, turn it off when everything works")]
    public bool showInteractDebug = true;

    [Header("UI panels")]
    [Tooltip("panels that stop the player while they are open. panels opened by the statues and Interactable objects are added by themselves, so this can stay empty")]
    public GameObject[] uiPanels;

    [Header("Switches (quicksand uses these)")]
    [Tooltip("off = no walking, jumping, crouching or interacting")]
    public bool canMove = true;

    [Tooltip("off = the mouse cant turn the camera")]
    public bool canLook = true;

    private CharacterController controller;
    private Camera cam;
    private Vector3 velocity;
    private Vector3 horizontalMove;
    private float xRotation = 0f;
    private bool isCrouching = false;
    private bool isGrounded = false;
    private bool isSprinting = false;
    private bool uiOpen = false;
    private bool controllerWasOff = false;
    private float lastGroundedTime = -100f;
    private float lastJumpPressTime = -100f;

    private List<GameObject> watchedPanels = new List<GameObject>();

    private Dictionary<int, Vector2> touchStartPositions = new Dictionary<int, Vector2>();
    private Dictionary<int, float> touchStartTimes = new Dictionary<int, float>();

    public bool IsGrounded { get { return isGrounded; } }
    public bool IsCrouching { get { return isCrouching; } }
    public bool IsSprinting { get { return isSprinting; } }

    public ActTouch Pad { get; private set; }
    public bool PanelOpen => uiOpen;
    public bool UsedInput { get; private set; }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Pad = gameObject.AddComponent<ActTouch>();

        controller.height = standingHeight;
        controller.center = Vector3.up * standingHeight / 2f;

        if (playerCamera == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();

            if (childCamera != null)
            {
                playerCamera = childCamera.transform;
            }
        }

        if (playerCamera == null)
        {
            Debug.LogError("PlayerMovement: no camera found, add a Camera as a child of the Player", this);
            enabled = false;
            return;
        }

        cam = playerCamera.GetComponentInChildren<Camera>();

        Vector3 cameraPosition = playerCamera.localPosition;
        cameraPosition.y = standingCameraHeight;
        playerCamera.localPosition = cameraPosition;

        if (bodyModel == null)
        {
            bodyModel = transform.Find("Body");
        }

        // the body collider must never block the controller
        Collider[] ownColliders = GetComponentsInChildren<Collider>();

        for (int i = 0; i < ownColliders.Length; i++)
        {
            if (ownColliders[i] != controller)
            {
                Physics.IgnoreCollision(controller, ownColliders[i], true);
            }
        }

        // first person, only the shadow of the body is needed
        if (bodyModel != null && hideBodyFromOwnCamera)
        {
            Renderer[] bodyRenderers = bodyModel.GetComponentsInChildren<Renderer>();

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                bodyRenderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        if (lockCursorOnStart)
        {
            LockMouse();
        }
    }

    void Update()
    {
        UsedInput = true;
        if (Time.timeScale <= 0) return;
        bool wasOpen = uiOpen;
        CheckPanels();
        if (wasOpen && !uiOpen) return;

        // a panel is open, nothing moves
        if (uiOpen)
        {
            return;
        }

        bool mouseFree = Input.touchCount == 0 && MouseIsFree();
        UsedInput = mouseFree;

        // the mouse was freed with Esc, the next click only locks it again
        if (mouseFree)
        {
            if (Input.GetMouseButtonDown(0))
            {
                LockMouse();
            }
        }
        else if (canLook)
        {
            MouseLook();
        }

        // the controller is switched off while the player is stuck in quicksand
        if (!controller.enabled)
        {
            controllerWasOff = true;
            return;
        }

        // it just came back on, forget the old speed
        if (controllerWasOff)
        {
            ResetVelocity();
            controllerWasOff = false;
        }

        if (canMove)
        {
            Crouch();
            Move();
            JumpAndGravity();

            // that click was only for locking the mouse, so no interact this frame
            if (!mouseFree)
            {
                Interact();
            }
        }
    }

    // called by PlayerQuicksand after the escape flight so the old fall speed is forgotten
    public void ResetVelocity()
    {
        velocity = Vector3.zero;
        horizontalMove = Vector3.zero;
    }

    void Move()
    {
        float x = (Input.GetAxisRaw("Horizontal") + Pad.Move.x);
        float z = (Input.GetAxisRaw("Vertical") + Pad.Move.y);

        Vector3 movement =
            transform.right * x + transform.forward * z;

        movement = Vector3.ClampMagnitude(movement, 1f);

        isSprinting = canSprint
            && !isCrouching
            && z > 0
            && (Input.GetKey(sprintKey) || Pad.Run);

        float currentSpeed = moveSpeed;

        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else if (isSprinting)
        {
            currentSpeed = sprintSpeed;
        }

        // the real controller.Move is in JumpAndGravity, so it only runs once per frame
        horizontalMove = movement * currentSpeed;
    }

    void MouseLook()
    {
        // no Time.deltaTime here, the mouse already gives the movement of this frame
        float mouseX = (Input.touchCount > 0 ? Pad.Look.x : Input.GetAxis("Mouse X"))
            * lookSensitivity;

        float mouseY = (Input.touchCount > 0 ? Pad.Look.y : Input.GetAxis("Mouse Y"))
            * lookSensitivity;

        if (invertLookY)
        {
            mouseY = -mouseY;
        }

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);

        playerCamera.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }

    void JumpAndGravity()
    {
        // controller.isGrounded is only right after a Move with gravity in it,
        // the ground probe helps when it flickers
        isGrounded = controller.isGrounded
            || (velocity.y <= 0.01f && ProbeGround());

        if (isGrounded)
        {
            lastGroundedTime = Time.time;
        }

        if (Input.GetKeyDown(jumpKey) || Pad.Jump)
        {
            lastJumpPressTime = Time.time;
        }

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -groundStickForce;
        }

        bool jumpPressed = Time.time - lastJumpPressTime <= jumpBufferTime;
        bool canJumpNow = Time.time - lastGroundedTime <= coyoteTime;

        if (jumpPressed
            && canJumpNow
            && (!isCrouching || canJumpWhileCrouching))
        {
            velocity.y = Mathf.Sqrt(
                jumpHeight * 2f * Mathf.Abs(gravity)
            );

            lastJumpPressTime = -100f;
            lastGroundedTime = -100f;
        }

        float currentGravity = Mathf.Abs(gravity);

        if (velocity.y < 0)
        {
            currentGravity = currentGravity * fallMultiplier;
        }

        velocity.y -= currentGravity * Time.deltaTime;
        velocity.y = Mathf.Max(velocity.y, -maxFallSpeed);

        Vector3 finalMove = horizontalMove;
        finalMove.y = velocity.y;

        CollisionFlags flags = controller.Move(finalMove * Time.deltaTime);

        // hit the ceiling while going up
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0)
        {
            velocity.y = 0f;
        }
    }

    void Crouch()
    {
        if (toggleCrouch)
        {
            if (Input.GetKeyDown(crouchKey) || Pad.Crouch)
            {
                if (!isCrouching)
                {
                    isCrouching = true;
                }
                else if (CanStand())
                {
                    isCrouching = false;
                }
            }
        }
        else
        {
            if (Input.GetKey(crouchKey))
            {
                isCrouching = true;
            }
            else if (isCrouching && CanStand())
            {
                isCrouching = false;
            }
        }

        float targetHeight = isCrouching
            ? crouchingHeight
            : standingHeight;

        float blend = Mathf.Min(Time.deltaTime * crouchSmoothness, 1f);

        float newHeight = Mathf.Lerp(
            controller.height,
            targetHeight,
            blend
        );

        if (Mathf.Abs(newHeight - targetHeight) < 0.001f)
        {
            newHeight = targetHeight;
        }

        controller.height = newHeight;

        controller.center =
            Vector3.up * controller.height / 2f;

        float targetCameraHeight = isCrouching
            ? crouchingCameraHeight
            : standingCameraHeight;

        Vector3 cameraPosition = playerCamera.localPosition;

        cameraPosition.y = Mathf.Lerp(
            cameraPosition.y,
            targetCameraHeight,
            blend
        );

        playerCamera.localPosition = cameraPosition;

        // the body follows the controller
        if (bodyModel != null)
        {
            bodyModel.localPosition = controller.center;

            bodyModel.localScale = new Vector3(
                1f,
                controller.height / standingHeight,
                1f
            );
        }
    }

    bool CanStand()
    {
        Vector3 start = transform.position
            + Vector3.up * (controller.height - controller.radius);

        float distance = standingHeight - controller.height;

        return !Physics.SphereCast(
            start,
            controller.radius * 0.95f,
            Vector3.up,
            out RaycastHit hit,
            distance,
            ceilingLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    bool ProbeGround()
    {
        float radius = controller.radius * 0.9f;
        Vector3 origin = transform.position + controller.center;
        float distance = controller.height / 2f - radius + groundProbeDistance;

        return Physics.SphereCast(
            origin,
            radius,
            Vector3.down,
            out RaycastHit hit,
            distance,
            ~0,
            QueryTriggerInteraction.Ignore
        );
    }

    // interact stuff

    void Interact()
    {
        if (!canInteract || uiOpen)
        {
            return;
        }

        // key, uses the middle of the screen
        if (Input.GetKeyDown(interactKey) || Pad.Use)
        {
            TryInteract(new Vector2(Screen.width / 2f, Screen.height / 2f));
        }

        // touch. when a finger is down the mouse part is skipped,
        // because Unity also fakes a mouse click from every touch
        if (Input.touchCount > 0)
        {
            if (useTouch)
            {
                CheckTaps();
            }

            return;
        }

        if (useMouseClick && Input.GetMouseButtonDown(0))
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                TryInteract(new Vector2(Screen.width / 2f, Screen.height / 2f));
            }
            else if (!OverUI(-1))
            {
                TryInteract(Input.mousePosition);
            }
        }
    }

    // a tap is a short touch that doesn't move much (so dragging to look around is not a tap)
    void CheckTaps()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.phase == TouchPhase.Began)
            {
                // a finger that starts on a button is not a tap on the world
                if (!Pad.Reserved(touch.position) && !OverUI(touch.fingerId))
                {
                    touchStartPositions[touch.fingerId] = touch.position;
                    touchStartTimes[touch.fingerId] = Time.time;
                }
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                if (touchStartPositions.ContainsKey(touch.fingerId))
                {
                    float moved = Vector2.Distance(
                        touch.position,
                        touchStartPositions[touch.fingerId]
                    );

                    float held = Time.time - touchStartTimes[touch.fingerId];

                    if (moved <= tapMaxMove && held <= tapMaxTime)
                    {
                        TryInteract(touch.position);
                    }

                    touchStartPositions.Remove(touch.fingerId);
                    touchStartTimes.Remove(touch.fingerId);
                }
            }
            else if (touch.phase == TouchPhase.Canceled)
            {
                touchStartPositions.Remove(touch.fingerId);
                touchStartTimes.Remove(touch.fingerId);
            }
        }
    }

    // shoots a ray from the eyes through the clicked / tapped point,
    // anything with an IInteractable script on it (or on its parent) gets Interact()
    void TryInteract(Vector2 screenPoint)
    {
        if (uiOpen || UsedInput) return;
        Ray ray = cam.ScreenPointToRay(screenPoint);
        ray.origin = cam.transform.position;

        RaycastHit hit;

        if (showInteractDebug)
        {
            Debug.DrawRay(ray.origin, ray.direction * interactRange, Color.cyan, 1f);
        }

        if (Physics.Raycast(ray, out hit, interactRange, interactMask, QueryTriggerInteraction.Ignore))
        {
            IInteractable target = hit.collider.GetComponentInParent<IInteractable>();

            if (target != null)
            {
                if (showInteractDebug)
                {
                    Debug.Log("Interact: " + hit.collider.name);
                }

                UsedInput = true;
                target.Interact(this);
            }
            else if (showInteractDebug)
            {
                Debug.Log("Hit " + hit.collider.name + " but it has nothing to interact with");
            }
        }
        else if (showInteractDebug)
        {
            Debug.Log("Interact: nothing in range (" + interactRange + ")");
        }
    }

    bool OverUI(int pointerId)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        return EventSystem.current.IsPointerOverGameObject(pointerId);
    }

    // mouse and panels

    void CheckPanels()
    {
        bool anyOpen = false;

        if (uiPanels != null)
        {
            for (int i = 0; i < uiPanels.Length; i++)
            {
                if (uiPanels[i] != null && uiPanels[i].activeInHierarchy)
                {
                    anyOpen = true;
                }
            }
        }

        for (int i = 0; i < watchedPanels.Count; i++)
        {
            if (watchedPanels[i] != null && watchedPanels[i].activeInHierarchy)
            {
                anyOpen = true;
            }
        }

        if (anyOpen == uiOpen)
        {
            return;
        }

        uiOpen = anyOpen;
        touchStartPositions.Clear();
        touchStartTimes.Clear();

        if (uiOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (lockCursorOnStart)
        {
            LockMouse();
        }
    }

    // statues, tablets... call this when they open a panel, so the list in the Inspector can stay empty
    public void WatchPanel(GameObject panel)
    {
        if (panel != null && !watchedPanels.Contains(panel))
        {
            watchedPanels.Add(panel);
        }
        CheckPanels();
    }

    void LockMouse()
    {
        if (Application.isMobilePlatform) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // true when the mouse was freed by Esc (or the game window lost focus)
    bool MouseIsFree()
    {
        if (!lockCursorOnStart || Application.isMobilePlatform)
        {
            return false;
        }

        return Cursor.lockState != CursorLockMode.Locked;
    }

    void OnValidate()
    {
        standingHeight = Mathf.Max(standingHeight, 0.5f);
        maxLookAngle = Mathf.Clamp(maxLookAngle, 1f, 90f);
        fallMultiplier = Mathf.Max(fallMultiplier, 1f);

        CharacterController cc = GetComponent<CharacterController>();

        if (cc != null)
        {
            crouchingHeight = Mathf.Clamp(crouchingHeight, cc.radius * 2f, standingHeight);
        }
    }
}
