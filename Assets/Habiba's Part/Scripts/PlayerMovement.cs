
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float crouchSpeed = 2.5f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;

    [Header("Camera")]
    public Transform playerCamera;
    public float mouseSensitivity = 150f;

    [Header("Crouch")]
    public float standingHeight = 2f;
    public float crouchingHeight = 1f;
    public float standingCameraHeight = 1.7f;
    public float crouchingCameraHeight = 0.8f;
    public float crouchSmoothness = 10f;
    public LayerMask ceilingMask;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;
    private bool isCrouching = false;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        controller.height = standingHeight;
        controller.center = Vector3.up * standingHeight / 2f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        MouseLook();
        Crouch();
        Move();
        JumpAndGravity();
    }

    void Move()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        Vector3 movement =
            transform.right * x + transform.forward * z;

        movement = Vector3.ClampMagnitude(movement, 1f);

        float currentSpeed = isCrouching
            ? crouchSpeed
            : moveSpeed;

        controller.Move(
            movement * currentSpeed * Time.deltaTime
        );
    }

    void MouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X")
            * mouseSensitivity * Time.deltaTime;

        float mouseY = Input.GetAxis("Mouse Y")
            * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        playerCamera.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }

    void JumpAndGravity()
    {
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        if (Input.GetKeyDown(KeyCode.Space)
            && controller.isGrounded
            && !isCrouching)
        {
            velocity.y = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );
        }

        velocity.y += gravity * Time.deltaTime;

        controller.Move(velocity * Time.deltaTime);
    }

    void Crouch()
    {
        if (Input.GetKeyDown(KeyCode.C))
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

        float targetHeight = isCrouching
            ? crouchingHeight
            : standingHeight;

        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            Time.deltaTime * crouchSmoothness
        );

        controller.center =
            Vector3.up * controller.height / 2f;

        float targetCameraHeight = isCrouching
            ? crouchingCameraHeight
            : standingCameraHeight;

        Vector3 cameraPosition = playerCamera.localPosition;

        cameraPosition.y = Mathf.Lerp(
            cameraPosition.y,
            targetCameraHeight,
            Time.deltaTime * crouchSmoothness
        );

        playerCamera.localPosition = cameraPosition;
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
            ceilingMask,
            QueryTriggerInteraction.Ignore
        );
    }
}
