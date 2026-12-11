using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    // [Header("Ghost Replay")]
    // public GameObject ghostPrefab;
    // PlayerRecorder recorder;


    [Header("Form Stats")]
    public float moveSpeed_Movement = 8f;
    public float jumpForce_Movement = 16f;

    public float moveSpeed_Attack = 4f;
    public float jumpForce_Attack = 10f;

    [System.NonSerialized] public bool inputLocked = false;

    // Tutorial input restriction
    [HideInInspector] public bool tutorialMode = false;
    [HideInInspector] public HashSet<string> allowedTutorialActions = new HashSet<string>();




    [Header("Player Health")]
    public int maxHP = 100;
    public int currentHP;
    bool isDead = false;

    // Event for death (subscribed by PlayerOverpowerAbility etc.)
    public event System.Action OnPlayerDeath;

    [Header("Skill Unlocks")]
    public bool dashUnlocked = false;
    public bool powerShotUnlocked = true;
    public bool wallSlideUnlocked = false;  // Wall slide skill for Movement Cat only
    public bool doubleJumpUnlocked = false;  // Double jump for Movement Cat only
    public bool meleeAttackUnlocked = true;   // Melee attack for Attack Cat
    public bool meleeComboUnlocked = true;    // Melee combo (Melee_Attack2) for Attack Cat
    public bool parryUnlocked = true;



    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0f, 2f)] public float sfxVolume = 1.0f;

    public AudioClip jumpClip;
    public AudioClip doubleJumpClip;
    public AudioClip dashClip;
    public AudioClip attackClip;
    public AudioClip comboAttackClip;
    public AudioClip rangeAttackClip;  // fallback / blank shot
    [Header("Projectile Element SFX")]
    public AudioClip iceAttackClip;
    public AudioClip lightningAttackClip;
    public AudioClip windAttackClip;
    public AudioClip fireAttackClip;
    public AudioClip hurtClip;
    public AudioClip dieClip;
    public AudioClip reviveClip;
    public AudioClip switchFormClip;

    [Header("Movement")]
    public float moveSpeed;
    public float jumpForce;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Wall Check")]
    public Transform wallCheckLeft;
    public Transform wallCheckRight;
    public float wallCheckDistance = 0.1f;  // Kept for legacy or reference
    public Vector2 wallCheckBoxSize = new Vector2(0.2f, 0.8f); // Width, Height

    bool isTouchingWall;
    bool isTouchingLeftWall;
    bool isTouchingRightWall;
    float wallJumpCooldown = 0f;  // Cooldown to prevent re-grabbing wall immediately after wall jump



    [Header("Combat")]
    public Transform firePoint;
    public float attackCooldown = 0.4f;
    private float attackTimer = 0f;
    private bool comboWindowActive = false;
    [Header("Parry")]
    public float parryCooldown = 0.7f;
    public float parryStartup = 0.03f;
    public float parryActiveWindow = 0.12f;
    public float parryFailRecovery = 0.24f;
    public float parrySuccessRecovery = 0.08f;
    public float parrySuccessHitstop = 0.11f;
    public float parryShakeDuration = 0.05f;
    public float parryShakeMagnitude = 0.06f;
    private float nextParryTime = 0f;
    private bool isParryStartup = false;
    private bool isParryActive = false;
    private bool parryResolved = false;
    private float parryRecoverUntil = 0f;

    // Combo system
    // Commit point: how far through attack1 animation before combo input is accepted (0-1)
    [Header("Combo System")]
    public float comboCommitPoint = 0.30f;   // combo input accepted after this % of attack1
    public float comboExpirePoint = 0.92f;   // combo window closes after this % of attack1
    public float comboBufferTime  = 0.28f;   // seconds to remember a buffered combo press
    private bool  inMeleeAttack1  = false;   // are we currently playing attack1 anim
    private bool  comboBuffered   = false;   // player pressed during attack1, fire when ready
    private float comboBufferTimer = 0f;     // countdown before buffered input expires

    // Ranged
    public GameObject projectilePrefab;
    public float projectileSpeed = 10f;
    public float fireRate = 1f;
    public int rangedDamage = 12; // Scalable ranged damage

    [Header("Rock Platform")]
    public GameObject rockPlatformPrefab;
    [Tooltip("Spawn offset relative to player position")]
    public Vector2 rockSpawnOffset = new Vector2(0f, -1f);
    private bool rockOnCooldown = false;

    [Header("Melee Attack")]
    public Transform meleeAttackPoint;
    public float meleeAttackRange = 1.2f;
    public int meleeDamage = 25;
    public int meleeComboDamage = 45;
    public GameObject hitVFX;
    public Vector2 hitVFXOffset = new Vector2(0f, -1f);
    [Range(0.5f, 5f)] public float hitVFXSpeed = 2.0f;
    public LayerMask enemyLayer;

    [Header("Combat Feel")]
    public float hitstopDuration      = 0.11f;  // brief freeze on melee hit
    public float airAttackMultiplier  = 1.4f;   // bonus damage for air attacks
    public float comboKnockbackMult   = 1.8f;   // extra knockback on combo finisher
    public float spamPenaltyWindow    = 0.15f;   // if click faster than this, damage reduced
    public float meleeImpactShakeDuration = 0.05f;
    public float meleeImpactShakeMagnitude = 0.03f;
    public float comboImpactShakeDuration = 0.08f;
    public float comboImpactShakeMagnitude = 0.17f;
    private float lastAttackInputTime;
    private GameObject activeWindInstance = null;
    [Header("Character Switching")]
    public GameObject movementCatPrefab;
    public GameObject attackCatPrefab;

    [Header("Dash (Movement Form Only)")]
    public float dashSpeed = 20f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 1f;

    [Header("Wall Slide")]
    public bool wallSlideEnabled = true;
    public float wallSlideSpeed = 2f;
    public float wallJumpForceX = 12f;
    public float wallJumpForceY = 16f;
    [Tooltip("Shrink collider width by this amount each side to close wall gap (tweak until flush).")]
    public float colliderWidthTrim = 0f;
    [Tooltip("Shift collider toward the wall during wall slide to match the leaning sprite pose.")]
    public float wallSlideColliderOffsetX = 0.1f;
    [Header("Hit Feedback")]
    public float invincibleTime = 0.6f;
    public float flashSpeed = 0.08f;
    public float damageKnockbackX = 3.2f;
    public float damageKnockbackY = 2.4f;
    [Tooltip("Short lock so knockback is felt before movement input resumes")]
    public float postHitMovementLock = 0.13f;
    bool isInvincible = false;
    private Coroutine flashCoroutine;
    public PlayerFormUI formUI;
    bool isDashing = false;
    float dashTimer;
    float nextDashTime;

    // Squash & Stretch
    private Coroutine squashStretchCoroutine;

    // Dash Ghost Trail
    private GhostTrail dashGhostTrail;

    [Header("Double Jump VFX")]
    public GameObject doubleJumpVFX;  // Smoke/dust sprite animation prefab
    [Header("Jump VFX")]
    public GameObject jumpVFX;
    public Vector2 jumpVFXOffset = Vector2.zero;
    [Range(0.1f, 3f)] public float jumpVFXSpeed = 1.3f;
    [Header("Run VFX (Movement Form)")]
    public GameObject runVFX;
    public float runVFXInterval = 0.18f;
    public Vector2 runVFXOffset = Vector2.zero;
    private float nextRunVFXTime = 0f;
    private GameObject activeRunVFX;
    private int jumpCount = 0;  // Track number of jumps used
    private bool isWallJumping = false; // prevents input from overriding wall jump velocity
    private GameObject currentCat;
    public bool isAttackMode = false;
    private bool isSwitching = false;
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private BoxCollider2D col;
    private Vector2 originalColliderSize;
    private Vector2 originalColliderOffset;
    [Header("Revive System")]
    public int maxRevives = 3;
    public float reviveInvincibleDuration = 2f;
    public float flickerSpeed = 0.15f;
    private Vector3 deathPosition;
    private int remainingRevives;
    private bool isReviving = false;
    private Coroutine reviveInvincibleCoroutine;
    [Header("Revive Settings")]
    public float reviveRewindTime = 1.5f;
    [Header("Checkpoint")]
    public Transform respawnPoint;
    private Vector3 startPosition; // captured once at Start()
    [HideInInspector] public bool isGrounded;
    private float movementLockUntil = 0f;
    [Header("Ground Revive System")]
    private Vector3 lastGroundedPosition;
    void Start()
    {
        startPosition = transform.position; // always capture where the player actually starts
        inputLocked = false; // Always start unlocked
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        // if (recorder == null) recorder = GetComponent<PlayerRecorder>();
        
        // Auto-add Shield Visuals
        if (GetComponent<ShieldVisuals>() == null)
        {
            gameObject.AddComponent<ShieldVisuals>();
        }

        // Start in Movement form
        moveSpeed = moveSpeed_Movement;
        jumpForce = jumpForce_Movement;
        remainingRevives = maxRevives;

        // Initialize HP from PlayerProgress if available
        if (PlayerProgress.currentHP > 0)
        {
            maxHP = PlayerProgress.maxHP;
            currentHP = PlayerProgress.currentHP;
            Debug.Log($"[Player] Loaded Persisted Data | HP: {currentHP}/{maxHP}");
        }
        else
        {
            // If currentHP is 0 (death) or uninitialized, reset to Max
            maxHP = PlayerProgress.maxHP > 0 ? PlayerProgress.maxHP : 100; // Keep MaxHP upgrade if exists
            currentHP = maxHP;

            PlayerProgress.maxHP = maxHP;
            PlayerProgress.currentHP = currentHP;
            Debug.Log("[Player] Respawned/New Game | HP Reset to Max");
        }

        col = GetComponent<BoxCollider2D>();
        // Apply width trim to close the wall gap from sprite transparent padding
        col.size = new Vector2(col.size.x - colliderWidthTrim * 2f, col.size.y);
        originalColliderSize = col.size;
        originalColliderOffset = col.offset;

        rb = GetComponent<Rigidbody2D>();

        // Create Zero Friction Material to prevent wall sticking physics
        PhysicsMaterial2D noFriction = new PhysicsMaterial2D("NoFriction");
        noFriction.friction = 0f;
        col.sharedMaterial = noFriction;
        rb.sharedMaterial = noFriction; // Apply to RB as well for safety

        // Start in Movement Mode
        movementCatPrefab.SetActive(true);
        attackCatPrefab.SetActive(false);

        anim = movementCatPrefab.GetComponent<Animator>();
        sr = movementCatPrefab.GetComponent<SpriteRenderer>();

        // ✅ APPLY PERSISTED SKILLS
        dashUnlocked = PlayerProgress.dashUnlocked;
        powerShotUnlocked = PlayerProgress.powerShotUnlocked;
        wallSlideUnlocked = PlayerProgress.wallSlideUnlocked;
        doubleJumpUnlocked = PlayerProgress.doubleJumpUnlocked;
        meleeAttackUnlocked = PlayerProgress.meleeAttackUnlocked;
        meleeComboUnlocked = PlayerProgress.meleeComboUnlocked;
        parryUnlocked = PlayerProgress.parryUnlocked;

        Debug.Log($"[Player] Skills Loaded | Dash: {dashUnlocked}, PowerShot: {powerShotUnlocked}, WallSlide: {wallSlideUnlocked}, DoubleJump: {doubleJumpUnlocked}, Melee: {meleeAttackUnlocked}, Combo: {meleeComboUnlocked}, Parry: {parryUnlocked}");

        // Ghost trail for dash — lives on movementCatPrefab so it copies the right sprite
        dashGhostTrail = movementCatPrefab.GetComponent<GhostTrail>();
        if (dashGhostTrail == null)
            dashGhostTrail = movementCatPrefab.AddComponent<GhostTrail>();
        dashGhostTrail.spawnInterval = 0.04f;
        dashGhostTrail.fadeDuration  = 0.2f;
        dashGhostTrail.ghostColor    = new Color(0.5f, 0.85f, 1f, 0.45f);
        dashGhostTrail.enabled       = false;
    }
    public void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            // PlayOneShot allows overlapping sounds and volume scaling
            audioSource.PlayOneShot(clip, sfxVolume);
        }
    }
    void Update()
    {
        if (PauseManager.IsPaused)
        {
            
            return;
        }

        // if (Input.GetKeyDown(KeyCode.R))
        // {
        //     Debug.Log("R pressed");
        //     // SpawnReplay();
        // }
        // Check surrounding continuously for responsive input/movement
        // Note: Physics properties (velocity etc.) are handled in loop, 
        // but state checks here ensure frame-perfect transitions.
        CheckGrounded();
        CheckWall();

        if (inputLocked)
        {
            // Stop horizontal movement cleanly
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            UpdateAnimations();
            return;
        }

        // Tutorial mode: only run allowed actions
        if (tutorialMode)
        {
            // Move is implicitly allowed when Jump/Dash/WallSlide are allowed
            bool moveAllowed = CanDoAction("Move") || CanDoAction("Jump") || CanDoAction("Dash") || CanDoAction("WallSlide");
            if (moveAllowed)
                Move();
            else
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); // Stop sliding
            if (CanDoAction("Jump")) Jump();
            if (CanDoAction("WallSlide")) WallSlideAndJump();
            if (CanDoAction("Attack") || CanDoAction("Melee")) Attack();
            if (CanDoAction("SwitchForm")) Spin();
            Duck(); // Always allowed (not a tutorial step)
            if (CanDoAction("Dash")) Dash();
        }
        else
        {
            Move();
            Jump();
            WallSlideAndJump();
            Attack();
            Spin();
            Scythe();
            Duck();
            Dash();
        }
        UpdateAnimations();


    }
    // Returns true if the player can perform this action (always true outside tutorial)
    public bool CanDoAction(string actionName)
    {
        if (!tutorialMode) return true;
        return allowedTutorialActions.Contains(actionName);
    }
    // void SpawnReplay() // Ghost replay disabled
    // {
    //     if (recorder == null || recorder.history.Count == 0)
    //         return;
    //     GameObject ghost = Instantiate(ghostPrefab, transform.position, Quaternion.identity);
    //     PlayerReplayGhost replay = ghost.GetComponent<PlayerReplayGhost>();
    //     var historyCopy = new System.Collections.Generic.List<PlayerRecorder.Snapshot>(recorder.history);
    //     replay.StartReplay(historyCopy);
    // }
    void FixedUpdate()
    {
        // Legacy physics movement often runs here, but 
        // we handle velocity directly in Update/Methods for platformer feel.
        // Keeping empty or moving velocity application here is valid,
        // but inconsistent with current Update-based loop.
    }
    void CheckWall()
    {
        // Dynamic check
        if (col == null) return;

        Bounds bounds = col.bounds;
        float probeWidth = 0.05f; // Thin probe — keeps player flush against the wall

        Vector2 boxSize = new Vector2(probeWidth, bounds.size.y * 0.7f);

        // Center the probe ON the player's edge (half inside, half outside) so detection
        // triggers exactly when the collider is touching the wall — no visible gap.
        Vector2 leftCenter = new Vector2(bounds.min.x, bounds.center.y);
        Vector2 rightCenter = new Vector2(bounds.max.x, bounds.center.y);

        Collider2D hitLeft = Physics2D.OverlapBox(leftCenter, boxSize, 0f, groundLayer);
        Collider2D hitRight = Physics2D.OverlapBox(rightCenter, boxSize, 0f, groundLayer);

        isTouchingLeftWall = hitLeft != null;
        isTouchingRightWall = hitRight != null;
        isTouchingWall = isTouchingLeftWall || isTouchingRightWall;

        // Visual Debug
        Color colorL = isTouchingLeftWall ? Color.green : Color.red;
        Color colorR = isTouchingRightWall ? Color.green : Color.red;

        // Draw Left Box
        DebugExtensions.DrawBox(leftCenter, boxSize, colorL);
        // Draw Right Box
        DebugExtensions.DrawBox(rightCenter, boxSize, colorR);
    }
    // Helper for drawing debug boxes in Scene/Game view
    public static class DebugExtensions
    {
        public static void DrawBox(Vector2 center, Vector2 size, Color color)
        {
            Vector2 half = size / 2f;
            Vector2 p1 = center + new Vector2(-half.x, -half.y);
            Vector2 p2 = center + new Vector2(half.x, -half.y);
            Vector2 p3 = center + new Vector2(half.x, half.y);
            Vector2 p4 = center + new Vector2(-half.x, half.y);

            Debug.DrawLine(p1, p2, color);
            Debug.DrawLine(p2, p3, color);
            Debug.DrawLine(p3, p4, color);
            Debug.DrawLine(p4, p1, color);
        }
    }
    void Move()
    {
        if (isDashing) return;
        if (isWallJumping) return; // Don't process movement input during wall jump lock (preserves momentum)
        if (IsParryBusy()) return;
        if (Time.time < movementLockUntil) return;

        float move = Input.GetAxisRaw("Horizontal");

        // Prevent sticking to wall (due to physics friction) when pushing INTO it while airborne
        if (!isGrounded && isTouchingWall)
        {
            // Check if player is trying to move INTO the wall
            bool pushingIntoWall = (isTouchingLeftWall && move < 0) || (isTouchingRightWall && move > 0);

            if (pushingIntoWall)
            {
                Debug.Log($"Anti-Stick Triggered! Left: {isTouchingLeftWall}, Right: {isTouchingRightWall}, Input: {move}");
                // Stop horizontal movement so we don't stick to the wall's friction
                // We still let vertical velocity happen (regulated by WallSlide or Gravity)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }
        }

        if (!anim.GetBool("isDucking"))
            rb.linearVelocity = new Vector2(move * moveSpeed, rb.linearVelocity.y);
        else
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

        bool shouldRunVFX = !isAttackMode && isGrounded && Mathf.Abs(move) > 0.01f && runVFX != null;
        if (shouldRunVFX)
        {
            if (activeRunVFX == null && Time.time >= nextRunVFXTime)
            {
                float dir = sr.flipX ? -1f : 1f;
                Vector3 spawnPos = movementCatPrefab.transform.position + new Vector3(runVFXOffset.x * dir, runVFXOffset.y, 0f);
                Quaternion vfxRotation = sr.flipX ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
                activeRunVFX = Instantiate(runVFX, spawnPos, vfxRotation);
                activeRunVFX.transform.SetParent(movementCatPrefab.transform, true);
                nextRunVFXTime = Time.time + runVFXInterval;
            }
            else if (activeRunVFX != null)
            {
                float dir = sr.flipX ? -1f : 1f;
                Vector3 followPos = movementCatPrefab.transform.position + new Vector3(runVFXOffset.x * dir, runVFXOffset.y, 0f);
                activeRunVFX.transform.position = followPos;
                activeRunVFX.transform.rotation = sr.flipX ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            }
        }
        else if (activeRunVFX != null)
        {
            Destroy(activeRunVFX);
            activeRunVFX = null;
        }

        if (move != 0)
        {
            sr.flipX = move < 0;
            UpdateFirePoint();
            UpdateMeleeAttackPoint();
        }
    }
    public int GetHP()
    {
        return currentHP;
    }
    public void TakeDamage(int dmg, Vector2? attackerWorldPos = null, EnemyController attackerEnemy = null)
    {
        if (isDead || isInvincible) return;

        if (isParryActive && attackerEnemy != null && !attackerEnemy.IsDefeated)
        {
            parryResolved = true;
            isParryActive = false;
            parryRecoverUntil = Time.time + parrySuccessRecovery;
            CombatHitstop.Request(parrySuccessHitstop);
            if (CameraShake.Instance != null)
                CameraShake.Instance.Shake(parryShakeDuration, parryShakeMagnitude);
            Debug.Log("Parried sucessfully");
            attackerEnemy.OnParried(transform);
            return;
        }

        // Shield check: if a shield is active, it absorbs this hit and breaks.
        PlayerPowerupBuffer buffer = GetComponent<PlayerPowerupBuffer>();
        if (buffer != null && buffer.shieldActive)
        {
            // Consume shield without reducing HP
            buffer.shieldActive = false;
            
            // SHIELD BREAK FEEDBACK
            Debug.Log("[Player] Shield BROKEN! Invincible for 1s");
            if (CameraShake.Instance != null)
                CameraShake.Instance.Shake(0.2f, 0.2f); // Shorter shake (0.2s duration)

            // Trigger temporary invincibility to prevent immediate follow-up hits
            StartCoroutine(ShieldBreakInvincibility());

            // Optional: Spawn particles here via helper script or prefab if needed
            return;
        }

        // Enable invincibility immediately so duplicate hit events in the same moment
        // do not apply a second damage + knockback stack.
        isInvincible = true;

        // Story Mode softens every incoming hit by half (floor 1 so no-op hits
        // don't silently heal). Applied after parry/shield so those systems
        // still resolve against the full-power attack.
        if (PlayerProgress.storyMode)
            dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.5f));

        int hpBefore = currentHP;


        currentHP -= dmg;
        currentHP = Mathf.Max(currentHP, 0);  // Clamp to 0
        PlayerProgress.currentHP = currentHP; // Save state

        float hpPercent = (float)currentHP / maxHP * 100f;
        Debug.Log($"[Player] DAMAGE TAKEN: {dmg} | HP: {hpBefore} -> {currentHP}/{maxHP} ({hpPercent:F0}%)");
        CombatMetrics.RecordPlayerDamageTaken(dmg);

        FindAnyObjectByType<PlayerHealthUI>()?.PlayDamageEffect();

        // Camera shake on damage
        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(0.15f, 0.3f);

        anim.SetTrigger("Hit");
        PlaySound(hurtClip); // 🔊 SOUND

        float dir;
        if (attackerWorldPos.HasValue)
        {
            float delta = transform.position.x - attackerWorldPos.Value.x;
            if (Mathf.Abs(delta) < 0.01f)
                delta = sr.flipX ? 1f : -1f;
            dir = Mathf.Sign(delta);
        }
        else
        {
            dir = sr.flipX ? -1f : 1f;
        }
        rb.linearVelocity = new Vector2(dir * damageKnockbackX, damageKnockbackY);
        movementLockUntil = Time.time + postHitMovementLock;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            sr.color = Color.white; // Reset immediately
        }
        flashCoroutine = StartCoroutine(HitFlash());

        if (currentHP <= 0)
        {
            Debug.Log("[Player] HP DEPLETED - DYING!");
            Die();
        }
    }
    // Poison applied by FrogBoss spit — green tint on both cats, -dps HP/sec for duration
    Coroutine poisonCoroutine;
    static readonly Color PoisonColor = new Color(0x4E / 255f, 0xE2 / 255f, 0x2A / 255f); // #4EE22A
    const float PoisonTintDuration = 3.5f; // tint shows for 3-4s regardless of damage duration

    public void ApplyPoison(int dps, float duration)
    {
        if (isDead) return;
        if (poisonCoroutine != null) StopCoroutine(poisonCoroutine);
        poisonCoroutine = StartCoroutine(PoisonRoutine(dps, duration));
    }

    void SetAllCatColors(Color c)
    {
        SpriteRenderer msr = movementCatPrefab != null ? movementCatPrefab.GetComponent<SpriteRenderer>() : null;
        SpriteRenderer asr = attackCatPrefab   != null ? attackCatPrefab.GetComponent<SpriteRenderer>()   : null;
        if (msr != null) msr.color = c;
        if (asr != null) asr.color = c;
    }

    IEnumerator PoisonRoutine(int dps, float duration)
    {
        float tintEnd   = Time.time + PoisonTintDuration;
        float elapsed   = 0f;

        while (elapsed < duration && !isDead)
        {
            // Apply tint to both cats so switching doesn't remove it
            if (Time.time < tintEnd)
                SetAllCatColors(PoisonColor);

            yield return new WaitForSeconds(1f);
            elapsed += 1f;

            if (isDead) break;
            currentHP = Mathf.Max(currentHP - dps, 0);
            PlayerProgress.currentHP = currentHP;
            FindAnyObjectByType<PlayerHealthUI>()?.PlayDamageEffect();
            DamagePopup.Create(transform.position + Vector3.up, dps.ToString(), PoisonColor);
            if (currentHP <= 0) { Die(); yield break; }
        }

        // Clear tint on both cats
        if (flashCoroutine == null)
            SetAllCatColors(Color.white);
        poisonCoroutine = null;
    }

    public void IncreaseMaxHP(int amount)
    {
        int oldMaxHP = maxHP;
        int oldCurrentHP = currentHP;

        maxHP += amount;          // Increase max HP
        currentHP += amount;       // Heal player by the same amount
        currentHP = Mathf.Min(currentHP, maxHP);  // Cap at new max (safety)

        // Save state
        PlayerProgress.maxHP = maxHP;
        PlayerProgress.currentHP = currentHP;

        Debug.Log($"[Player] Max HP increased! {oldMaxHP} → {maxHP} | HP: {oldCurrentHP} → {currentHP} (+{amount} HP healed)");
    }
    public void ForceDie()
    {
        Debug.Log("[Player] FORCE DIE called (bypassing invincibility)");
        Die();
    }
    IEnumerator ReviveRoutine()
    {
        isReviving = true;
        inputLocked = true;

        // SpawnReplay(); // Ghost replay disabled
        PlaySound(reviveClip); // 🔊 SOUND - Ghost revive death

        SetPlayerVisible(false);

        yield return new WaitForSeconds(0.5f);

        // Revive at last grounded position
        transform.position = lastGroundedPosition;

        rb.linearVelocity = Vector2.zero;

        currentHP = maxHP;
        PlayerProgress.currentHP = currentHP;

        SetPlayerVisible(true);

        inputLocked = false;

        if (reviveInvincibleCoroutine != null)
            StopCoroutine(reviveInvincibleCoroutine);

        reviveInvincibleCoroutine = StartCoroutine(ReviveInvincibility());

        isReviving = false;
    }
    void SetPlayerVisible(bool visible)
    {
        if (movementCatPrefab != null)
        {
            var sr1 = movementCatPrefab.GetComponent<SpriteRenderer>();
            if (sr1 != null)
                sr1.enabled = visible;
        }

        if (attackCatPrefab != null)
        {
            var sr2 = attackCatPrefab.GetComponent<SpriteRenderer>();
            if (sr2 != null)
                sr2.enabled = visible;
        }
    }
    IEnumerator ReviveInvincibility()
    {
        isInvincible = true;

        float timer = 0f;

        while (timer < reviveInvincibleDuration)
        {
            if (sr != null)
                sr.enabled = false;

            yield return new WaitForSeconds(flickerSpeed);

            if (sr != null)
                sr.enabled = true;

            yield return new WaitForSeconds(flickerSpeed);

            timer += flickerSpeed * 2;
        }

        // CRITICAL: force reset state
        isInvincible = false;

        if (sr != null)
            sr.enabled = true;

        reviveInvincibleCoroutine = null;
    }
    IEnumerator ShieldBreakInvincibility()
    {
        isInvincible = true;
        // Briefly flash sprite to indicate invincibility (optional, but good feedback)
        float duration = 1.0f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            if (sr != null) sr.enabled = !sr.enabled; // Flicker
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }

        if (sr != null) sr.enabled = true;
        isInvincible = false;
    }
    void Die()
    {
        if (isDead || isReviving) return;

        CombatMetrics.RecordPlayerDeath();

        Checkpoint nearestCheckpoint = Checkpoint.GetNearestUnlocked(transform.position);

        if (nearestCheckpoint != null)
        {
            // Respawn at nearest unlocked checkpoint (keep progress)
            StartCoroutine(CheckpointRespawnRoutine(nearestCheckpoint));
        }
        else
        {
            // No checkpoint unlocked — respawn at starting position (keep progress)
            StartCoroutine(StartPositionRespawnRoutine());
        }
    }
    // Vector3 GetRewindPosition(float rewindTime) // Ghost replay disabled
    // {
    //     if (recorder == null || recorder.history.Count == 0)
    //         return transform.position;
    //     float targetTime = Time.time - rewindTime;
    //     PlayerRecorder.Snapshot closest = recorder.history[0];
    //     for (int i = recorder.history.Count - 1; i >= 0; i--)
    //     {
    //         if (recorder.history[i].time <= targetTime) { closest = recorder.history[i]; break; }
    //     }
    //     return closest.position;
    // }
    IEnumerator DelayedGameOver()
    {
        // Wait for UI to animate to 0 (unscaled so it works even if time is paused)
        yield return new WaitForSecondsRealtime(0.8f);
        GameOverManager.Instance.ShowGameOver();
    }

    IEnumerator CheckpointRespawnRoutine(Checkpoint checkpoint)
    {
        isReviving = true;   // blocks Die() from re-entering during the wait
        inputLocked = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        anim.SetTrigger("Death");
        PlaySound(dieClip);
        OnPlayerDeath?.Invoke();

        SetPlayerVisible(false);
        yield return new WaitForSecondsRealtime(0.8f);

        PlayerProgress.totalDeathCount++;
        Debug.Log($"[Checkpoint] Death #{PlayerProgress.totalDeathCount}");

        bool hardReset = PlayerProgress.totalDeathCount >= PlayerProgress.deathsUntilFullReset;

        if (hardReset)
        {
            // 9 deaths — wipe all progress, lock all checkpoints, reload scene from scratch
            Debug.Log("[Checkpoint] 9 deaths reached — full reset, reloading scene.");
            isReviving = false;
            PlayerProgress.ResetProgress();
            Checkpoint.LockAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }

        // Regular checkpoint respawn — keep all progress, restore HP to full
        maxHP     = PlayerProgress.maxHP;
        currentHP = maxHP;
        PlayerProgress.currentHP = currentHP;

        transform.position = checkpoint.SpawnPosition;

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        remainingRevives = maxRevives;
        isDead = false;

        // Clear poison on respawn
        if (poisonCoroutine != null) { StopCoroutine(poisonCoroutine); poisonCoroutine = null; }
        SetAllCatColors(Color.white);

        SetPlayerVisible(true);
        PlaySound(reviveClip);
        checkpoint.PlayRevivalAnimation();

        if (reviveInvincibleCoroutine != null)
            StopCoroutine(reviveInvincibleCoroutine);
        reviveInvincibleCoroutine = StartCoroutine(ReviveInvincibility());

        ResetCameraAfterRespawn();

        isReviving = false;
        inputLocked = false;
    }

    IEnumerator StartPositionRespawnRoutine()
    {
        isReviving  = true;
        inputLocked = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        anim.SetTrigger("Death");
        PlaySound(dieClip);
        OnPlayerDeath?.Invoke();

        SetPlayerVisible(false);
        yield return new WaitForSecondsRealtime(0.8f);

        PlayerProgress.totalDeathCount++;
        Debug.Log($"[Death] #{PlayerProgress.totalDeathCount} — no checkpoint, respawning at start.");

        bool hardReset = PlayerProgress.totalDeathCount >= PlayerProgress.deathsUntilFullReset;
        if (hardReset)
        {
            isReviving = false;
            PlayerProgress.ResetProgress();
            Checkpoint.LockAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }

        // Teleport to start position, keep progress
        transform.position = startPosition;

        maxHP     = PlayerProgress.maxHP;
        currentHP = maxHP;
        PlayerProgress.currentHP = currentHP;

        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        remainingRevives = maxRevives;
        isDead = false;

        // Clear poison on respawn
        if (poisonCoroutine != null) { StopCoroutine(poisonCoroutine); poisonCoroutine = null; }
        SetAllCatColors(Color.white);

        SetPlayerVisible(true);
        PlaySound(reviveClip);

        if (reviveInvincibleCoroutine != null)
            StopCoroutine(reviveInvincibleCoroutine);
        reviveInvincibleCoroutine = StartCoroutine(ReviveInvincibility());

        ResetCameraAfterRespawn();

        isReviving = false;
        inputLocked = false;
    }

    void ResetCameraAfterRespawn()
    {
        CameraFollow cf = FindFirstObjectByType<CameraFollow>();
        if (cf == null) return;

        cf.EndDialogueCinematic();
        cf.cameraLeftLock = null;
        cf.cameraRightLock = null;
        cf.SetTarget(transform);
        cf.SnapToTarget();
    }

    void Jump()
    {
        if (IsParryBusy()) return;
        // Ground jump
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            anim.SetTrigger("Jump");
            PlaySound(jumpClip); // 🔊 SOUND
            jumpCount = 1;  // First jump used
            TriggerSquashStretch(0.85f, 1.15f);

            if (jumpVFX != null)
            {
                GameObject cat = isAttackMode ? attackCatPrefab : movementCatPrefab;
                Vector3 spawnPos = (cat != null ? cat.transform.position : transform.position) + (Vector3)jumpVFXOffset;
                GameObject vfx = Instantiate(jumpVFX, spawnPos, Quaternion.identity);
                Animator vfxAnim = vfx.GetComponent<Animator>();
                if (vfxAnim != null)
                    vfxAnim.speed = jumpVFXSpeed;
            }
        }
        // Double jump (air jump) — weaker second jump
        else if (Input.GetButtonDown("Jump") && !isGrounded && doubleJumpUnlocked
                 && !isAttackMode && jumpCount < 2 && !isTouchingWall)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.55f);
            anim.SetTrigger("Jump");
            PlaySound(doubleJumpClip); // 🔊 SOUND
            jumpCount = 2;  // Second jump used
            TriggerSquashStretch(0.85f, 1.15f);

            // Spawn smoke/dust VFX
            if (doubleJumpVFX != null)
            {
                Instantiate(doubleJumpVFX, transform.position, Quaternion.identity);
            }

            Debug.Log("🚀 DOUBLE JUMP!");
        }

    }
    void WallSlideAndJump()
    {
        // Wall slide disabled for Attack Cat (black cat)
        if (isAttackMode) return;

        // Wall slide requires unlock for Movement Cat (white cat)
        if (!wallSlideUnlocked) return;

        if (!wallSlideEnabled) return;

        // Decrease wall jump cooldown
        if (wallJumpCooldown > 0)
        {
            wallJumpCooldown -= Time.deltaTime;
        }

        // Get horizontal input
        float horizontalInput = Input.GetAxis("Horizontal");

        // Check if player is pressing toward the wall
        bool pressingTowardWall = false;
        if (isTouchingLeftWall && horizontalInput < -0.1f) // Pressing left into left wall
        {
            pressingTowardWall = true;
        }
        else if (isTouchingRightWall && horizontalInput > 0.1f) // Pressing right into right wall
        {
            pressingTowardWall = true;
        }

        // Wall slide: only when actively pressing toward the wall
        // Don't wall slide if we just wall jumped (cooldown active)
        if (isTouchingWall && !isGrounded && rb.linearVelocity.y < 0 && wallJumpCooldown <= 0 && pressingTowardWall)
        {
            // Shift the SPRITE (not collider) toward the wall to close the visual gap
            // caused by transparent pixels around the cat art.
            Vector3 localPos = sr.transform.localPosition;
            if (isTouchingLeftWall)
            {
                sr.flipX = false; // Face right when on left wall
                sr.transform.localPosition = new Vector3(-wallSlideColliderOffsetX, localPos.y, localPos.z);
            }
            else if (isTouchingRightWall)
            {
                sr.flipX = true; // Face left when on right wall
                sr.transform.localPosition = new Vector3(wallSlideColliderOffsetX, localPos.y, localPos.z);
            }

            // Directly set velocity for instant response (not just clamping)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -wallSlideSpeed);
        }
        else
        {
            // Not wall sliding — reset sprite position
            Vector3 localPos = sr.transform.localPosition;
            if (Mathf.Abs(localPos.x) > 0.001f)
                sr.transform.localPosition = new Vector3(0f, localPos.y, localPos.z);
        }
        // If touching wall but NOT pressing toward it, allow normal fall (no wall slide)
        // This ensures instant release when player lets go of the key

        // Wall jump: jump away from wall with diagonal trajectory
        // Only allow if not in cooldown
        if (isTouchingWall && !isGrounded && Input.GetButtonDown("Jump") && wallJumpCooldown <= 0)
        {
            // Determine which direction to jump based on which wall we're touching
            float jumpDirX;
            if (isTouchingLeftWall)
            {
                jumpDirX = 1f;  // Jump right from left wall
            }
            else // isTouchingRightWall
            {
                jumpDirX = -1f; // Jump left from right wall
            }

            // Apply diagonal jump force (horizontal + vertical for platformer feel)
            rb.linearVelocity = new Vector2(jumpDirX * wallJumpForceX, wallJumpForceY);
            anim.SetTrigger("Jump");
            PlaySound(jumpClip); // 🔊 SOUND (Reusable Jump Clip)

            // Set cooldown to prevent immediately re-grabbing the wall
            wallJumpCooldown = 0.3f;

            // Lock input briefly to prevent player from fighting against wall jump
            StartCoroutine(WallJumpInputLock(0.2f));

            Debug.Log($"Wall Jump! Direction: X={jumpDirX * wallJumpForceX}, Y={wallJumpForceY}");
        }
    }
    IEnumerator WallJumpInputLock(float duration)
    {
        isWallJumping = true; // Disable horizontal input
        yield return new WaitForSeconds(duration);
        isWallJumping = false; // Re-enable input
    }
    void Attack()
    {
        if (!isAttackMode) return;

        if (IsParryBusy()) return;

        attackTimer -= Time.deltaTime;
        if (comboBufferTimer > 0f) comboBufferTimer -= Time.unscaledDeltaTime;

        UpdateComboWindow();

        if (TryParry())
            return;

        // ── Melee input ──
        if (meleeAttackUnlocked && Input.GetMouseButtonDown(0))
        {
            if (inMeleeAttack1)
            {
                // Buffer the press — fire it when commit point is reached
                if (meleeComboUnlocked)
                {
                    comboBuffered   = true;
                    comboBufferTimer = comboBufferTime;
                }
                // Ignore completely if combo not unlocked (no interrupt)
            }
            else if (attackTimer <= 0 && !IsInMeleeChainState())
            {
                // Fresh attack1
                StartMeleeAttack1();
            }
        }

        // ── Fire buffered combo as soon as commit point is reached ──
        if (comboBuffered && comboBufferTimer > 0f && comboWindowActive)
        {
            FireCombo();
        }

        // Buffer expired without a window — discard
        if (comboBufferTimer <= 0f && comboBuffered)
            comboBuffered = false;

        // ── Range Attack (Right Click) — always available, blank shot if no element equipped ──
        if (Input.GetMouseButtonDown(1) && !IsInMeleeChainState() && attackTimer <= 0)
        {
            attackTimer       = Mathf.Max(0.01f, fireRate);
            comboWindowActive = false;
            comboBuffered     = false;
            CombatMetrics.RecordRangedAttack();
            anim.SetTrigger("RangeAttack");
        }
    }

    void StartMeleeAttack1()
    {
        attackTimer          = attackCooldown;
        inMeleeAttack1       = true;
        comboWindowActive    = false;
        comboBuffered        = false;
        lastAttackInputTime  = Time.unscaledTime;
        CombatMetrics.RecordMeleeAttack();
        anim.SetTrigger("MeleeAttack");
    }

    void FireCombo()
    {
        comboBuffered        = false;
        comboBufferTimer     = 0f;
        comboWindowActive    = false;
        inMeleeAttack1       = false;
        attackTimer          = attackCooldown;
        lastAttackInputTime  = Time.unscaledTime;
        CombatMetrics.RecordComboAttack();
        anim.SetTrigger("MeleeAttack2");
    }

    void UpdateComboWindow()
    {
        AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);

        if (state.IsName("Melee_Attack"))
        {
            float t = state.normalizedTime;

            // Commit point reached — open window (buffered input can now fire)
            if (t >= comboCommitPoint && t < comboExpirePoint)
            {
                if (!comboWindowActive)
                    comboWindowActive = true;
            }
            // Past expire point — close window, reset
            else if (t >= comboExpirePoint)
            {
                comboWindowActive = false;
                comboBuffered     = false;
                inMeleeAttack1    = false;
            }
        }
        else
        {
            // Left attack1 state (combo2 fired or animation ended)
            if (inMeleeAttack1)
                inMeleeAttack1 = false;
            if (comboWindowActive)
                comboWindowActive = false;
        }
    }

    bool IsInMeleeChainState()
    {
        if (anim == null)
            return false;

        AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);
        if (currentState.IsName("Melee_Attack") || currentState.IsName("Melee_Attack2"))
            return true;

        if (anim.IsInTransition(0))
        {
            AnimatorStateInfo nextState = anim.GetNextAnimatorStateInfo(0);
            if (nextState.IsName("Melee_Attack") || nextState.IsName("Melee_Attack2"))
                return true;
        }

        return false;
    }

    bool TryParry()
    {
        if (tutorialMode && !CanDoAction("Parry"))
            return false;

        if (!parryUnlocked)
            return false;

        if (!isAttackMode || isSwitching)
            return false;

        if (Time.time < nextParryTime)
            return false;

        if (IsParryBusy())
            return false;

        if (!Input.GetKeyDown(KeyCode.F))
            return false;

        nextParryTime = Time.time + parryCooldown;

        comboBuffered = false;
        comboBufferTimer = 0f;
        comboWindowActive = false;
        inMeleeAttack1 = false;
        parryResolved = false;
        StartCoroutine(ParryWindowRoutine());
        anim.SetTrigger("Parry");
        return true;
    }

    IEnumerator ParryWindowRoutine()
    {
        isParryStartup = true;
        isParryActive = false;

        yield return new WaitForSeconds(parryStartup);

        isParryStartup = false;
        isParryActive = true;

        float activeUntil = Time.time + parryActiveWindow;
        while (Time.time < activeUntil)
        {
            if (parryResolved)
                break;
            yield return null;
        }

        isParryActive = false;

        if (!parryResolved)
            parryRecoverUntil = Time.time + parryFailRecovery;
    }

    bool IsParryBusy()
    {
        return isParryStartup || isParryActive || Time.time < parryRecoverUntil;
    }

    AudioClip GetElementSFX(Projectile.ProjectileType type)
    {
        switch (type)
        {
            case Projectile.ProjectileType.Ice:       return iceAttackClip;
            case Projectile.ProjectileType.Lightning:  return lightningAttackClip;
            case Projectile.ProjectileType.Wind:       return windAttackClip;
            case Projectile.ProjectileType.Fire:       return fireAttackClip;
            default:                                   return rangeAttackClip;
        }
    }

    public void ShootProjectile()
    {
        if (!isAttackMode) return;

        // Blank shot — no element unlocked, just play animation + sound, don't spawn anything
        if (SkillTreeManager.Instance != null && !SkillTreeManager.Instance.HasElement())
        {
            PlaySound(rangeAttackClip);
            return;
        }

        if (projectilePrefab == null) return;

        Projectile prefabScript = projectilePrefab.GetComponent<Projectile>();

        // Play element-specific SFX (falls back to rangeAttackClip if slot is empty)
        AudioClip elementClip = prefabScript != null ? GetElementSFX(prefabScript.projectileType) : null;
        PlaySound(elementClip != null ? elementClip : rangeAttackClip);

        // Wind is one-at-a-time — block duplicate calls from looping animation events
        if (prefabScript != null && prefabScript.projectileType == Projectile.ProjectileType.Wind
            && activeWindInstance != null) return;

        float dir = sr.flipX ? -1f : 1f;

        Vector2 offset = prefabScript != null
            ? new Vector2(prefabScript.spawnOffset.x * dir, prefabScript.spawnOffset.y)
            : Vector2.zero;

        GameObject p = Instantiate(projectilePrefab, firePoint.position + (Vector3)offset, Quaternion.identity);

        SpriteRenderer projSr = p.GetComponent<SpriteRenderer>();
        if (projSr != null) projSr.flipX = dir < 0f;

        Projectile projScript = p.GetComponent<Projectile>();
        if (projScript != null)
        {
            projScript.damage = rangedDamage;
            projScript.spawnDirection = new Vector2(dir, 0f);
        }

        Rigidbody2D prb = p.GetComponent<Rigidbody2D>();
        if (prb != null && projScript != null && projScript.projectileType != Projectile.ProjectileType.Wind)
            prb.linearVelocity = new Vector2(dir * projectileSpeed, 0);

        if (projScript != null && projScript.projectileType == Projectile.ProjectileType.Wind)
        {
            activeWindInstance = p;
            StartCoroutine(ClearWindRef(p));
        }
    }

    IEnumerator ClearWindRef(GameObject wind)
    {
        yield return new WaitUntil(() => wind == null);
        activeWindInstance = null;
    }
    // Called by animation event at hit frame
    public void DealMeleeDamage()
    {
        if (!isAttackMode || meleeAttackPoint == null) return;

        PlaySound(attackClip);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            meleeAttackPoint.position,
            meleeAttackRange,
            enemyLayer
        );

        if (hits.Length == 0) return;

        // Air attack bonus
        int dmg = meleeDamage;
        bool airborne = !isGrounded;
        if (airborne) dmg = Mathf.RoundToInt(dmg * airAttackMultiplier);

        foreach (Collider2D hit in hits)
        {
            EnemyController enemy = hit.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(dmg);
                CombatMetrics.RecordPlayerDamageDealt(dmg);
                
                // Spawn hit visual effect
                if (hitVFX != null)
                {
                    // Optionally rotate to face the enemy or face away based on hit relative direction
                    Quaternion vfxRotation = sr.flipX ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
                    float dir = sr.flipX ? -1f : 1f;
                    Vector2 offset = new Vector2(hitVFXOffset.x * dir, hitVFXOffset.y);
                    Vector3 spawnPos = hit.ClosestPoint(meleeAttackPoint.position) + (Vector2)offset;
                    GameObject vfxObj = Instantiate(hitVFX, spawnPos, vfxRotation);
                    Animator vfxAnim = vfxObj.GetComponent<Animator>();
                    if (vfxAnim != null)
                    {
                        vfxAnim.speed = hitVFXSpeed;
                        // Destroy after one animation cycle
                        float clipLen = vfxAnim.GetCurrentAnimatorClipInfo(0).Length > 0
                            ? vfxAnim.GetCurrentAnimatorClipInfo(0)[0].clip.length
                            : 0.5f;
                        Destroy(vfxObj, clipLen / hitVFXSpeed);
                    }
                    else
                    {
                        Destroy(vfxObj, 0.5f);
                    }
                }
            }
        }

        // Hitstop + camera shake for melee impact
        StartCoroutine(HitStop(hitstopDuration));
        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(meleeImpactShakeDuration, meleeImpactShakeMagnitude);
    }

    // Called by animation event at hit frame for COMBO attack
    public void DealMeleeComboDamage()
    {
        if (!isAttackMode || meleeAttackPoint == null) return;

        PlaySound(comboAttackClip);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            meleeAttackPoint.position,
            meleeAttackRange,
            enemyLayer
        );

        if (hits.Length == 0) return;

        int dmg = meleeComboDamage;
        bool airborne = !isGrounded;
        if (airborne) dmg = Mathf.RoundToInt(dmg * airAttackMultiplier);

        foreach (Collider2D hit in hits)
        {
            EnemyController enemy = hit.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(dmg);
                CombatMetrics.RecordPlayerDamageDealt(dmg);
                
                // Spawn hit visual effect
                if (hitVFX != null)
                {
                    Quaternion vfxRotation = sr.flipX ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
                    float dir = sr.flipX ? -1f : 1f;
                    Vector2 offset = new Vector2(hitVFXOffset.x * dir, hitVFXOffset.y);
                    Vector3 spawnPos = hit.ClosestPoint(meleeAttackPoint.position) + (Vector2)offset;
                    GameObject vfxObj = Instantiate(hitVFX, spawnPos, vfxRotation);
                    Animator vfxAnim = vfxObj.GetComponent<Animator>();
                    if (vfxAnim != null)
                    {
                        vfxAnim.speed = hitVFXSpeed;
                        float clipLen = vfxAnim.GetCurrentAnimatorClipInfo(0).Length > 0
                            ? vfxAnim.GetCurrentAnimatorClipInfo(0)[0].clip.length
                            : 0.5f;
                        Destroy(vfxObj, clipLen / hitVFXSpeed);
                    }
                    else
                    {
                        Destroy(vfxObj, 0.5f);
                    }
                }

                // Extra knockback on combo finisher
                Rigidbody2D enemyRb = enemy.GetComponent<Rigidbody2D>();
                if (enemyRb != null)
                {
                    float dir = enemy.transform.position.x > transform.position.x ? 1f : -1f;
                    enemyRb.linearVelocity = new Vector2(dir * enemy.knockbackForce * comboKnockbackMult, 1f);
                }
            }
        }

        // Bigger hitstop + shake for combo finisher
        StartCoroutine(HitStop(hitstopDuration * 1.5f));
        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(comboImpactShakeDuration, comboImpactShakeMagnitude);
    }

    IEnumerator HitStop(float duration)
    {
        CombatHitstop.Request(duration);
        yield break;
    }
    void Dash()
    {
        if (!dashUnlocked) return;   // 🔒 LOCKED UNTIL UNLOCKED
        if (isAttackMode) return;
        if (IsParryBusy()) return;
        if (Time.time < nextDashTime) return;

        if (!isDashing && Input.GetKeyDown(KeyCode.LeftShift))
        {
            StartCoroutine(DoDash());
        }
    }
    void Duck()
    {
        bool ducking = Input.GetKey(KeyCode.S);

        anim.SetBool("isDucking", ducking);

        if (ducking)
        {
            col.size = new Vector2(originalColliderSize.x, originalColliderSize.y * 0.6f);
            col.offset = new Vector2(originalColliderOffset.x, originalColliderOffset.y - originalColliderSize.y * 0.2f);
        }
        else
        {
            col.size = originalColliderSize;
            col.offset = originalColliderOffset;
        }
    }
    void UpdateAnimations()
    {
        anim.SetBool("isRunning", Mathf.Abs(rb.linearVelocity.x) > 0.1f);
        anim.SetBool("isGrounded", isGrounded);
        anim.SetBool("isTouchingWall", isTouchingWall);
        anim.SetBool("isDead", isDead);
        anim.SetBool("isDashing", isDashing);

        float yVel = rb.linearVelocity.y;

        // Prevent tiny negative gravity values from triggering fall animation while grounded
        if (isGrounded && yVel < 0.5f)
            yVel = 0f;

        anim.SetFloat("yVelocity", yVel);
    }
    void Spin()
    {
        // Can switch forms in mid-air or on ground
        if (IsParryBusy()) return;
        if (Input.GetKeyDown(KeyCode.E) && !isSwitching)
        {
            StartCoroutine(SwitchCharacter());
        }
    }
    void Scythe()
    {
        if (!Input.GetKeyDown(KeyCode.C)) return;
        if (!PlayerProgress.stonePillarUnlocked) return;
        if (!isAttackMode) return;
        if (IsParryBusy()) return;
        if (rockOnCooldown) return;
        if (rockPlatformPrefab == null) return;

        rockOnCooldown = true;
        anim.SetTrigger("Scythe");
        StartCoroutine(SpawnRockDelayed());
    }

    IEnumerator SpawnRockDelayed()
    {
        yield return new WaitForSeconds(0.5f);

        Vector3 spawnPos = transform.position + (Vector3)rockSpawnOffset;

        // Don't spawn in air
        if (!isGrounded)
        {
            rockOnCooldown = false;
            yield break;
        }

        // Don't spawn inside a wall — check a small circle at spawn position
        if (Physics2D.OverlapCircle(spawnPos, 0.3f, groundLayer))
        {
            rockOnCooldown = false;
            yield break;
        }

        GameObject rock = Instantiate(rockPlatformPrefab, spawnPos, Quaternion.identity);

        RockPlatform rp = rock.GetComponent<RockPlatform>();
        float totalDuration = rp != null ? rp.lifetime + 2f : 6f;
        StartCoroutine(RockCooldown(totalDuration));
    }

    IEnumerator RockCooldown(float duration)
    {
        yield return new WaitForSeconds(duration);
        rockOnCooldown = false;
    }

    void UpdateFirePoint()
    {
        if (firePoint == null) return;

        Vector3 local = firePoint.localPosition;
        local.x = Mathf.Abs(local.x) * (sr.flipX ? -1 : 1);
        firePoint.localPosition = local;
    }
    void UpdateMeleeAttackPoint()
    {
        if (meleeAttackPoint == null) return;

        Vector3 local = meleeAttackPoint.localPosition;
        local.x = Mathf.Abs(local.x) * (sr.flipX ? -1 : 1);
        meleeAttackPoint.localPosition = local;
    }
    IEnumerator SwitchCharacter()
    {
        isSwitching = true;
        PlaySound(switchFormClip);

        isAttackMode = !isAttackMode;

        movementCatPrefab.SetActive(!isAttackMode);
        attackCatPrefab.SetActive(isAttackMode);

        // Reset SpriteRenderer colors — keep poison tint if still poisoned
        Color resetColor = poisonCoroutine != null ? PoisonColor : Color.white;
        if (movementCatPrefab != null)
        {
            SpriteRenderer msr = movementCatPrefab.GetComponent<SpriteRenderer>();
            if (msr != null) msr.color = resetColor;
        }
        if (attackCatPrefab != null)
        {
            SpriteRenderer asr = attackCatPrefab.GetComponent<SpriteRenderer>();
            if (asr != null) asr.color = resetColor;
        }

        if (isAttackMode)
        {
            anim = attackCatPrefab.GetComponent<Animator>();
            moveSpeed = moveSpeed_Attack;
            jumpForce = jumpForce_Attack;
        }
        else
        {
            anim = movementCatPrefab.GetComponent<Animator>();
            moveSpeed = moveSpeed_Movement;
            jumpForce = jumpForce_Movement;
        }

        sr = anim.GetComponent<SpriteRenderer>();

        // Spin animation — but DON'T block attacks. The spin plays visually
        // but the player can attack over it immediately.
        anim.SetTrigger("Spin");

        // Reset attack timer so the player can attack instantly after switching
        attackTimer = 0f;

        yield return new WaitForSeconds(0.1f);
        isSwitching = false;
    }
    IEnumerator DoDash()
    {
        isDashing = true;
        nextDashTime = Time.time + dashCooldown;

        if (dashGhostTrail != null) dashGhostTrail.enabled = true;

        // play animation first
        anim.SetTrigger("Dash");
        PlaySound(dashClip); // 🔊 SOUND

        // Invincibility for the dash duration. Remember prior state so we don't
        // cut short an in-progress hit-flash iframe window.
        bool wasInvincible = isInvincible;
        isInvincible = true;

        yield return null; // wait 1 frame so animation starts

        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0;

        float dir = sr.flipX ? -1f : 1f;
        rb.linearVelocity = new Vector2(dir * dashSpeed, 0);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = originalGravity;
        isDashing = false;

        // Only drop invincibility if HitFlash isn't currently holding it.
        if (!wasInvincible && flashCoroutine == null)
            isInvincible = false;

        if (dashGhostTrail != null) dashGhostTrail.enabled = false;
    }
    IEnumerator HitFlash()
    {
        for (int i = 0; i < 6; i++)
        {
            sr.color = new Color(1, 1, 1, 0.3f);
            yield return new WaitForSeconds(flashSpeed);
            sr.color = Color.white;
            yield return new WaitForSeconds(flashSpeed);
        }

        isInvincible = false;
        flashCoroutine = null;
        // Restore poison tint on both cats if still poisoned, otherwise white
        SetAllCatColors(poisonCoroutine != null ? PoisonColor : Color.white);
    }
    void CheckGrounded()
    {
        bool wasGrounded = isGrounded;

        // Use BoxCast independent of child transform for symmetry
        Bounds bounds = col.bounds;
        // Inset slightly to avoid catching walls on sides
        Vector2 checkSize = new Vector2(bounds.size.x * 0.9f, 0.1f);
        float checkDistance = 0.1f; // Check just below feet

        RaycastHit2D hit = Physics2D.BoxCast(
            bounds.center,
            checkSize,
            0f,
            Vector2.down,
            (bounds.size.y / 2) + checkDistance,
            groundLayer
        );

        isGrounded = hit.collider != null;

        if (!wasGrounded && isGrounded)
            TriggerSquashStretch(1.15f, 0.85f); // squash on landing

        if (isGrounded)
        {
            jumpCount = 0;

            // Save safe revive position
            lastGroundedPosition = transform.position;
        }


        // Debug Log if isGrounded state flips or is suspicious while wall touching
        if (isTouchingWall && isGrounded)
        {
            Debug.LogWarning("IsGrounded TRUE while touching wall! Are we standing on a lip?");
        }
    }
    // Add inside PlayerController class
    public void Heal(int amount)
    {
        if (isDead) return;

        currentHP = Mathf.Min(currentHP + amount, maxHP);
        PlayerProgress.currentHP = currentHP; // Save state

        // Update heart UI (your existing PlayerHealthUI polls GetHP in Update,
        // but call PlayDamageEffect or an update if you prefer immediate feedback)
        PlayerHealthUI ui = FindAnyObjectByType<PlayerHealthUI>();
        if (ui != null)
            ui.PlayDamageEffect(); // optional visual shake
    }
    /// <summary>
    /// Re-syncs internal anim/sr references to match the currently active cat prefab.
    /// Called by MouseTraceAttack after direct form toggling.
    /// </summary>
    public void SyncFormReferences()
    {
        if (isAttackMode)
        {
            anim = attackCatPrefab.GetComponent<Animator>();
            sr = attackCatPrefab.GetComponent<SpriteRenderer>();
            moveSpeed = moveSpeed_Attack;
            jumpForce = jumpForce_Attack;
        }
        else
        {
            anim = movementCatPrefab.GetComponent<Animator>();
            sr = movementCatPrefab.GetComponent<SpriteRenderer>();
            moveSpeed = moveSpeed_Movement;
            jumpForce = jumpForce_Movement;
        }
    }

    // CheckWall moved to Update logic area for clarity
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        if (meleeAttackPoint != null)
        {
            Gizmos.DrawWireSphere(meleeAttackPoint.position, meleeAttackRange);
        }

        if (col != null)
        {
            Gizmos.color = Color.blue;
            Bounds bounds = col.bounds;
            Vector2 checkSize = new Vector2(bounds.size.x * 0.9f, 0.1f);
            float checkDistance = 0.1f;
            Vector2 center = (Vector2)bounds.center + (Vector2.down * ((bounds.size.y / 2) + (checkDistance / 2)));

            Gizmos.DrawWireCube(center, new Vector2(checkSize.x, checkDistance)); // Visualize the cast volume roughly
        }

        if (col != null)
        {
            Gizmos.color = Color.yellow;
            Bounds bounds = col.bounds;
            float margin = 0.2f;
            Vector2 boxSize = new Vector2(margin, bounds.size.y * 0.7f);

            // Left
            Vector2 leftCenter = new Vector2(bounds.min.x - (boxSize.x / 2), bounds.center.y);
            Gizmos.DrawWireCube(leftCenter, boxSize);

            // Right
            Vector2 rightCenter = new Vector2(bounds.max.x + (boxSize.x / 2), bounds.center.y);
            Gizmos.DrawWireCube(rightCenter, boxSize);
        }
    }

    // -------------------------
    // SQUASH & STRETCH
    // -------------------------
    void TriggerSquashStretch(float targetX, float targetY)
    {
        if (squashStretchCoroutine != null) StopCoroutine(squashStretchCoroutine);
        squashStretchCoroutine = StartCoroutine(SquashStretchRoutine(targetX, targetY));
    }

    IEnumerator SquashStretchRoutine(float targetX, float targetY)
    {
        // Use whichever cat prefab is currently active — currentCat may be null before first switch
        GameObject cat = isAttackMode ? attackCatPrefab : movementCatPrefab;
        if (cat == null) yield break;

        // Snap to squash/stretch shape
        cat.transform.localScale = new Vector3(targetX, targetY, 1f);

        // Hold briefly
        yield return new WaitForSeconds(0.04f);

        // Spring back to normal
        float t = 0f;
        float returnTime = 0.14f;
        Vector3 from = cat.transform.localScale;
        while (t < returnTime)
        {
            t += Time.deltaTime;
            cat.transform.localScale = Vector3.Lerp(from, Vector3.one, t / returnTime);
            yield return null;
        }
        cat.transform.localScale = Vector3.one;
        squashStretchCoroutine = null;
    }
}