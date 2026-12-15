using UnityEngine;

// One component per guard already placed in the level.
public sealed class PyramidGuards : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float detectionRange = 7f;
    [SerializeField] private float runSpeed = 3.4f;
    [SerializeField] private float attackRange = 1.65f;
    [SerializeField] private float attackDelay = .65f;
    [SerializeField] private Material baseMaterial;
    [SerializeField] private Texture boneTexture;

    [SerializeField] private bool mummy;
    private AnimationClip alternateAttack, activeAttack;
    private bool useAlternate;
    private AnimationClip idle, run, walk, attack, death, hitReaction, current;
    private float elapsed, attackTimer, cooldown, flash;
    private int health = 3;
    private Material skin;
    private QuicksandGameOver gameOver;
    private Behaviour movement;
    private CapsuleCollider contact;

    private void BindPlayer()
    {
        if (!player || !player.gameObject.activeInHierarchy)
        {
            var active = FindFirstObjectByType<PlayerMovement>();
            player = active ? active.transform : GameObject.FindWithTag("Player")?.transform;
        }
        if (!player) return;
        gameOver = player.GetComponent<QuicksandGameOver>();
        movement = player.GetComponent<PlayerMovement>();
        if (!movement) movement = player.GetComponent<TempPlayerController>();
    }

    private void Start()
    {
        BindPlayer();
        foreach (var clip in Resources.LoadAll<AnimationClip>(mummy ? "MummyGuard" : "PyramidGuard"))
        {
            string key = clip.name.ToLowerInvariant();
            if (key.StartsWith("__preview")) continue;
            if (mummy)
            {
                if (key.EndsWith("mummy_attack2")) { alternateAttack = clip; continue; }
                if (key.EndsWith("1")) key = key.Substring(0, key.Length - 1);
            }
            if (key.EndsWith("idle")) idle = clip;
            if (key.EndsWith("run")) run = clip;
            if (key.EndsWith("walk")) walk = clip;
            if (key.EndsWith("attack")) attack = clip;
            if (key.EndsWith("hit")) hitReaction = clip;
            if (key.EndsWith("death")) death = clip;
        }

        var animator = GetComponent<Animator>();
        if (animator) animator.enabled = false;
        if (baseMaterial && boneTexture)
        {
            skin = new Material(baseMaterial) { color = Color.white, mainTexture = boneTexture };
            foreach (var part in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var slots = part.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = skin;
                part.sharedMaterials = slots;
            }
        }

        contact = gameObject.AddComponent<CapsuleCollider>();
        contact.isTrigger = true;
        contact.radius = .4f / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x));
        contact.height = 1.8f / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y));
        contact.center = Vector3.up * (contact.height / 2);
        Pose(idle);
    }

    private void Pose(AnimationClip clip, bool loop = true)
    {
        if (!clip || clip.length <= 0) return;
        if (current != clip) { current = clip; elapsed = 0; }
        elapsed += Time.deltaTime;
        // Keep the placed object's world transform independent of the FBX root motion.
        var position = transform.position;
        var rotation = transform.rotation;
        var scale = transform.localScale;
        clip.SampleAnimation(gameObject, loop ? elapsed % clip.length : Mathf.Min(elapsed, clip.length));
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = scale;
    }

    public bool CanReach(Transform target)
    {
        if (health <= 0 || !isActiveAndEnabled || target != player) return false;
        var start = player.position + Vector3.up * (movement is PlayerMovement ? 1f : .25f);
        var end = transform.position + Vector3.up * .85f;
        if (Mathf.Abs(start.y - end.y) >= 1.5f) return false;
        // The player's own colliders must never block a hit or detection.
        return !Physics.Linecast(end, start, out var hit, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player);
    }

    public void TakeHit()
    {
        if (health <= 0) return;
        health--;
        attackTimer = 0;
        flash = .15f;
        cooldown = .6f;
        if (health > 0) { Pose(hitReaction ? hitReaction : idle, false); return; }
        contact.enabled = false;
        Pose(death, false);
        Destroy(gameObject, death ? death.length + .5f : .5f);
    }

    private void DefeatPlayer()
    {
        if (movement is PlayerMovement pm && pm.PanelOpen) return;
        if (health <= 0 || Time.timeScale == 0 || !gameOver) return;
        if (movement) movement.enabled = false;
        gameOver.DefeatedByGuard(mummy);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (player && other.transform.IsChildOf(player) && !other.isTrigger)
            DefeatPlayer();
    }

    private void Update()
    {
        if (Time.timeScale == 0) return;
        if (!player || !player.gameObject.activeInHierarchy) BindPlayer();
        if (!player || (movement is PlayerMovement pm && pm.PanelOpen)) { attackTimer = 0; Pose(idle); return; }
        flash -= Time.deltaTime;
        if (skin) skin.color = flash > 0 ? new Color(1,.15f,.1f) : Color.white;
        if (health <= 0) { Pose(death, false); return; }

        Vector3 delta = player.position - transform.position;
        delta.y = 0;
        float distance = delta.magnitude;
        cooldown -= Time.deltaTime;
        if (distance > detectionRange || !CanReach(player))
        {
            attackTimer = 0;
            Pose(idle);
            return;
        }

        // The mummy mesh faces local -Z. Keep pursuit along the player delta.
        if (distance > .001f) transform.rotation = Quaternion.LookRotation(mummy ? -delta : delta);
        if (distance <= .85f) { DefeatPlayer(); return; }
        if (flash > 0) { Pose(hitReaction ? hitReaction : idle, false); return; }
        if (attackTimer > 0)
        {
            Pose(activeAttack, false);
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0)
            {
                cooldown = .9f;
                if (distance <= attackRange) DefeatPlayer();
            }
            return;
        }
        if (distance <= attackRange)
        {
            if (cooldown <= 0)
            {
                activeAttack = useAlternate && alternateAttack ? alternateAttack : attack;
                useAlternate = !useAlternate;
                attackTimer = attackDelay;
                Pose(activeAttack, false);
            }
            else Pose(idle);
            return;
        }


        Vector3 next = transform.position + delta.normalized * Mathf.Min(runSpeed * Time.deltaTime, distance - attackRange + .03f);
        if (Physics.Raycast(next + Vector3.up, Vector3.down, out var hit, 1.6f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            hit.normal.y > .6f && !hit.collider.CompareTag("Quicksand") &&
            !hit.transform.IsChildOf(player) && Mathf.Abs(hit.point.y - transform.position.y) < .5f)
        {
            transform.position = hit.point;
            Pose(run ? run : walk);
        }
        else Pose(idle);
    }

    private void OnDestroy()
    {
        if (skin) Destroy(skin);
    }
}
