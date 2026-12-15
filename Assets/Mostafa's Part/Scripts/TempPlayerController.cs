using UnityEngine;

// TEMPORARY test controller. Delete it when your teammate's controller arrives.
// A / D = turn left / right, W / S = move forward / back, SPACE = jump.
public class TempPlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float turnSpeed = 120f;
    [SerializeField] private float jumpForce = 6f;

    // The Quicksand script turns this off while the player is stuck or dead
    public bool canMove = true;

    private Rigidbody rb;
    private bool isGrounded = false;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (!canMove) return;

        float turn = Input.GetAxis("Horizontal");      // A / D
        float forward = Input.GetAxis("Vertical");     // W / S

        transform.Rotate(Vector3.up * turn * turnSpeed * Time.deltaTime);
        transform.Translate(Vector3.forward * forward * moveSpeed * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }
    }

    // Touching the ground (or anything solid) lets us jump again
    private void OnCollisionEnter(Collision collision)
    {
        isGrounded = true;
    }
}