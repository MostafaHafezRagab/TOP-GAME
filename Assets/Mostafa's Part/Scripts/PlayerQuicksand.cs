using UnityEngine;
using UnityEngine.Events;
using TMPro;

// PUT THIS SCRIPT ON THE PLAYER.
// Every quicksand mesh needs: its normal Mesh Collider (not a trigger) and the tag "Quicksand".
// Every frame the player looks straight down from its CENTER (a Raycast, like Section 23).
// If the surface right under the center is Quicksand, the player starts sinking and must
// press SPACE (or tap the screen) 'pressesNeeded' times within 'timeLimit' seconds, or die.
// Because only the center counts, standing next to the sand edge does nothing.
public class PlayerQuicksand : MonoBehaviour
{
    // ----- Detection -----
    // How far below the player's center we look for sand.
    // For a sphere use: radius + 0.3 (0.8 fits the normal Unity sphere).
    [SerializeField] private float checkDistance = 0.8f;

    // ----- QTE settings -----
    [SerializeField] private float timeLimit = 3f;
    [SerializeField] private int pressesNeeded = 10;

    // ----- Sinking settings -----
    [SerializeField] private float sinkDepth = 1.5f;       // how deep you are when time runs out
    [SerializeField] private float liftPerPress = 0.1f;    // each press pulls you up a little
    [SerializeField] private float popOutForce = 4f;       // small hop when you escape
    [SerializeField] private float escapeCooldown = 1f;    // seconds you can't be caught again

    // Drag here every script that must stop while you are stuck (movement, jump, shooting...)
    [SerializeField] private MonoBehaviour[] scriptsToDisable;

    // Optional on-screen text (TextMeshPro)
    [SerializeField] private TMP_Text promptText;

    // Hook sounds, effects or a Game Over panel here in the Inspector (Section 27)
    public UnityEvent onStuck;
    public UnityEvent onEscaped;
    public UnityEvent onDeath;

    private Rigidbody rb;
    private CharacterController characterController;
    private RigidbodyConstraints originalConstraints;
    private bool isStuck = false;
    private bool isDead = false;
    private float timer;
    private float cooldownTimer = 0f;
    private int pressCount;
    private Vector3 startPosition;       // where we were when the sand caught us
    private Vector3 lastSafePosition;    // last spot where we stood on solid ground

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        characterController = GetComponent<CharacterController>();
    }

    private void Start()
    {
        lastSafePosition = transform.position;
        ClearPrompt();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (!isStuck && !isDead && cooldownTimer <= 0f)
            CheckForQuicksand();

        if (!isStuck) return;

        // 1. Countdown
        timer -= Time.deltaTime;
        timer = Mathf.Max(timer, 0f);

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
            Die();
    }

    // Look straight down from the player's center and see what we would be standing on
    private void CheckForQuicksand()
    {
        RaycastHit hit;

        if (Physics.Raycast(transform.position, Vector3.down, out hit, checkDistance))
        {
            if (hit.collider.CompareTag("Quicksand"))
                StartQuicksand();
            else
                lastSafePosition = transform.position;   // standing on solid ground
        }
    }

    private void StartQuicksand()
    {
        isStuck = true;
        startPosition = transform.position;
        timer = timeLimit;
        pressCount = 0;

        SetScriptsEnabled(false);   // no walking or jumping while stuck

        if (characterController != null)
            characterController.enabled = false;   // lets us move the transform directly

        if (rb != null)
        {
            // Freeze the body so physics doesn't push it out of the ground while we sink it
            originalConstraints = rb.constraints;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }

        onStuck?.Invoke();
        Debug.Log("Quicksand! Press SPACE repeatedly to escape!");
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

    private void Escape()
    {
        isStuck = false;
        cooldownTimer = escapeCooldown;

        // Pull the player back out onto the last solid ground
        transform.position = lastSafePosition;

        if (characterController != null)
            characterController.enabled = true;

        if (rb != null)
        {
            rb.constraints = originalConstraints;
            rb.AddForce(Vector3.up * popOutForce, ForceMode.Impulse);
        }

        SetScriptsEnabled(true);
        ClearPrompt();
        onEscaped?.Invoke();
        Debug.Log("You tore yourself free from the hungry sands!");
    }

    private void Die()
    {
        isStuck = false;
        isDead = true;
        transform.position = startPosition + Vector3.down * sinkDepth;

        // The scripts stay disabled and the body stays frozen, so the player stays under the sand
        ClearPrompt();
        onDeath?.Invoke();
        Debug.Log("YOU DIED: The sands have swallowed you whole... the dead do not return.");
    }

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