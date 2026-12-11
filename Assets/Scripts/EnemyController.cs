using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    public float changeDirTime = 2f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Combat")]
    public int maxHP = 100;
    public bool isElite = false;

    public float knockbackForce = 6f;
    public float hitReactionCooldown = 0.4f; // Easier stun-lock for players
    private float lastHitTime = -10f;

    [Header("Melee Attack")]
    public float attackRange = 1.2f;
    public float preferredAttackDistance = 1.0f;  // Desired spacing while chasing (auto-clamped to valid hit distance)
    [Range(0.4f, 1f)] public float damageConfirmRangeMultiplier = 0.8f;
    public bool requireTargetInFront = true;
    public float attackCooldown = 1.8f;
    public Transform attackPoint;
    public int damage = 15;
    [Header("Target Layers (Priority order)")]
    public LayerMask ghostLayer;
    public LayerMask playerLayer;


    [Header("AI Behavior")]
    public bool startIdle = false;          // MimicChest = true, Golem = false
    public float wakeRange = 5f;            // Distance to notice player
    public float chaseRange = 10f;          // Stop chasing if too far

    [Header("Cadence Pacing")]
    public bool useCadencePacing = true;
    public float pressureWindow = 1.8f;
    public float recoveryWindow = 0.9f;
    public float postAttackRecoveryMin = 0.35f;
    public float postAttackRecoveryMax = 0.65f;

    [Header("Attack Pattern")]
    public bool useBurstPattern = true;
    public int attacksPerBurst = 2;
    public float burstResetDuration = 1.35f;

    [Header("Cliff Detection")]
    public Transform cliffCheck;
    public float cliffDistance = 0.4f;

    [Header("XP Drop")]
    public int xpDropCount = 3;               // Number of XP particles to spawn on death
    public GameObject xpParticlePrefab;       // Optional: assign prefab, or uses default

    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0f, 2f)] public float sfxVolume = 1.0f;
    public AudioClip attackClip;
    public AudioClip hurtClip;
    public AudioClip dieClip;

    [Header("Almanac Integration")]
    [Tooltip("Optional: Almanac entry ID to unlock when this enemy dies")]
    public string almanacID = "";

    bool isAwake = false;
    bool isChasing = false;


    float attackTimer;
    protected Transform player;

    float attackLockTimer;
    public float maxAttackLock = 1.2f;   // safety timeout


    protected int currentHP;
    protected bool isDead = false;
    protected bool isAttacking = false;

    public int CurrentHP => currentHP;

    public bool IsDefeated => isDead || currentHP <= 0;

    protected Rigidbody2D rb;
    protected Animator anim;
    protected SpriteRenderer sr;

    private bool isGrounded;
    private float moveDir = 1f;
    private float timer;
    private float cadenceTimer = 0f;
    private bool inRecoveryWindow = false;
    private float postAttackRecoveryUntil = 0f;
    private int attacksInCurrentBurst = 0;
    private float burstResetUntil = 0f;
    private float parryStaggerUntil = 0f;
    private float parryKnockbackUntil = 0f;
    public float parryKnockbackDuration = 0.16f;

    [Header("UI - Health Bar")]
    public bool showHealthBar = true;
    public float healthBarYOffset = 1.2f;
    public Vector2 healthBarSize = new Vector2(1.0f, 0.15f);
    
    protected Canvas healthBarCanvas;
    protected Image healthBarFill;
    public Image HealthBarFill => healthBarFill;

    // =============================
    // START
    // =============================
    protected virtual void Start()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        player = GameObject.FindWithTag("Player")?.transform;

        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        currentHP = maxHP;

        if (showHealthBar)
        {
            CreateHealthBar();
        }

        cadenceTimer = Mathf.Max(0.1f, pressureWindow);

        PickNewDirection();
    }

    protected void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, sfxVolume);
        }
    }


    // =============================
    // UPDATE LOOP
    // =============================
    protected virtual void Update()
    {
        if(PauseManager.IsPaused) return; // Skip AI processing when game is paused
        if (isDead) return;

        if (Time.time < parryStaggerUntil)
        {
            if (Time.time >= parryKnockbackUntil)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            UpdateAnimations();
            return;
        }

        attackTimer -= Time.deltaTime;

        if (isAttacking)
        {
            attackLockTimer -= Time.deltaTime;
            if (attackLockTimer <= 0)
                isAttacking = false;
        }

        if (useCadencePacing)
        {
            cadenceTimer -= Time.deltaTime;
            if (cadenceTimer <= 0f)
            {
                inRecoveryWindow = !inRecoveryWindow;
                cadenceTimer = inRecoveryWindow
                    ? Mathf.Max(0.1f, recoveryWindow)
                    : Mathf.Max(0.1f, pressureWindow);
            }
        }

        HandleAI();
        UpdateAnimations();
    }


    // =============================
    // MOVEMENT
    // =============================
    Transform GetPriorityTarget()
    {
        // Priority 1: Ghost
        Collider2D ghost = Physics2D.OverlapCircle(
            transform.position,
            chaseRange,
            ghostLayer
        );

        if (ghost != null)
            return ghost.transform;

        // Priority 2: Player
        Collider2D playerCol = Physics2D.OverlapCircle(
            transform.position,
            chaseRange,
            playerLayer
        );

        if (playerCol != null)
            return playerCol.transform;

        return null;
    }

    protected virtual void ChasePlayer()
    {
        if (player == null) return;

        float dir = player.position.x > transform.position.x ? 1 : -1;

        // Face player
        sr.flipX = dir < 0;
        UpdateAttackPoint();

        // Cliff check
        if (!IsGroundAhead(dir))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
    }

    bool IsGroundAhead(float dir)
    {
        if (cliffCheck == null) return true;

        Vector2 pos = cliffCheck.position;
        pos.x += dir * cliffDistance;

        RaycastHit2D hit = Physics2D.Raycast(pos, Vector2.down, 1f, groundLayer);

        return hit.collider != null;
    }


    protected virtual void HandleAI()
    {
        Transform target = GetPriorityTarget();

        if (target == null)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        float dist = Mathf.Abs(target.position.x - transform.position.x);

        // WAKE UP
        if (!isAwake && dist < wakeRange)
            isAwake = true;

        // GO BACK TO IDLE
        if (isAwake && dist > chaseRange)
            isAwake = false;

        if (!isAwake)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        if (useBurstPattern && Time.time < burstResetUntil)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        if (useCadencePacing && inRecoveryWindow)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        // Try attacking first
        if (Time.time >= postAttackRecoveryUntil)
            DetectAndAttack();

        // Chase target if not attacking
        if (!isAttacking)
            ChaseTarget(target);
    }

    protected virtual void ChaseTarget(Transform target)
    {
        if (target == null) return;

        float dir = target.position.x > transform.position.x ? 1 : -1;

        sr.flipX = dir < 0;
        UpdateAttackPoint();

        // Stop only when the target is within the tighter damage-confirm range from
        // attackPoint. Using the full attackRange here left the enemy parked just
        // outside the range that DealDamage actually checks, so the first swing of
        // every engagement landed in empty space behind the player.
        float startRange = Mathf.Max(0.1f, attackRange * damageConfirmRangeMultiplier);
        float distFromAttackPoint = Vector2.Distance(attackPoint.position, target.position);
        if (distFromAttackPoint <= startRange)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        if (!IsGroundAhead(dir))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
    }


    void PickNewDirection()
    {
        timer = Random.Range(1.5f, changeDirTime);

        int r = Random.Range(-1, 2);
        moveDir = r;

        if (moveDir == 0)
            moveDir = Random.value > 0.5f ? 1 : -1;
    }

    // =============================
    // ATTACK SYSTEM
    // =============================
    void DetectAndAttack()
    {
        if (isAttacking || attackTimer > 0 || attackPoint == null)
            return;

        // Trigger the attack at the same tightened range DealDamage will confirm
        // against, so the first swing of every engagement actually connects instead
        // of firing at the outer edge where the hit-frame check can never land.
        float triggerRange = attackRange * damageConfirmRangeMultiplier;

        Collider2D target = null;

        // FIRST PRIORITY: Ghost
        target = Physics2D.OverlapCircle(
            attackPoint.position,
            triggerRange,
            ghostLayer
        );

        // SECOND PRIORITY: Player
        if (target == null)
        {
            target = Physics2D.OverlapCircle(
                attackPoint.position,
                triggerRange,
                playerLayer
            );
        }

        if (target != null)
        {
            attackTimer = attackCooldown;
            isAttacking = true;
            attackLockTimer = maxAttackLock;

            rb.linearVelocity = Vector2.zero;

            sr.flipX = target.transform.position.x < transform.position.x;
            UpdateAttackPoint();

            // Now actually attack
            anim.ResetTrigger("Attack");
            anim.SetTrigger("Attack");

            // Play SFX when beginning the attack, instead of waiting for the Hit frame
            PlaySound(attackClip);

            if (useBurstPattern)
            {
                attacksInCurrentBurst++;
                if (attacksInCurrentBurst >= Mathf.Max(1, attacksPerBurst))
                {
                    attacksInCurrentBurst = 0;
                    burstResetUntil = Time.time + Mathf.Max(0.1f, burstResetDuration);
                }
            }
        }
    }

    // Called by animation event (LAST frame of attack)
    public void EndAttack()
    {
        isAttacking = false;
        if (useCadencePacing)
            postAttackRecoveryUntil = Time.time + Random.Range(postAttackRecoveryMin, postAttackRecoveryMax);
    }

    // Called by animation event at HIT frame
    public virtual void DealDamage()
    {
        // Dead enemies can't deal damage, even if a queued animation event
        // fires after Die() — this prevents "last hit" from landing during
        // the boss impact frame's freeze/unfreeze window.
        if (isDead) return;
        if (attackPoint == null) return;

        Collider2D target = null;
        float confirmRange = attackRange * damageConfirmRangeMultiplier;

        // PRIORITY 1: Ghost
        target = Physics2D.OverlapCircle(
            attackPoint.position,
            confirmRange,
            ghostLayer
        );

        // PRIORITY 2: Player
        if (target == null)
        {
            target = Physics2D.OverlapCircle(
                attackPoint.position,
                confirmRange,
                playerLayer
            );
        }

        if (target != null)
        {
            if (requireTargetInFront && !IsTargetInFront(target.transform))
                return;

            PlayerController playerCtrl = target.GetComponent<PlayerController>();
            if (playerCtrl != null)
                playerCtrl.TakeDamage(damage, transform.position, this);

            Debug.Log($"{name} HIT {target.name}");
        }
    }

    bool IsTargetInFront(Transform target)
    {
        if (target == null) return false;
        float facing = (sr != null && sr.flipX) ? -1f : 1f;
        float deltaX = target.position.x - transform.position.x;
        return deltaX * facing >= -0.05f;
    }


    protected virtual void UpdateAttackPoint()
    {
        if (attackPoint == null) return;

        Vector3 local = attackPoint.localPosition;
        local.x = Mathf.Abs(local.x) * (sr.flipX ? -1f : 1f);
        attackPoint.localPosition = local;
    }

    public virtual void OnParried(Transform parrySource)
    {
        if (isDead) return;

        isAttacking = false;
        attackLockTimer = 0f;
        postAttackRecoveryUntil = Time.time + (isElite ? 0.55f : 0.85f);
        parryStaggerUntil = postAttackRecoveryUntil;
        parryKnockbackUntil = Time.time + Mathf.Max(0.02f, parryKnockbackDuration);

        float pushDir = 1f;
        if (parrySource != null)
            pushDir = transform.position.x >= parrySource.position.x ? 1f : -1f;

        rb.linearVelocity = new Vector2(pushDir * (isElite ? 4.0f : 5.8f), 2.6f);
    }




    // =============================
    // DAMAGE & DEATH
    // =============================
    public virtual void TakeDamage(int dmg)
    {
        if (isDead) return;

        currentHP -= dmg;

        // Stun Lock Prevention
        if (Time.time >= lastHitTime + hitReactionCooldown)
        {
            lastHitTime = Time.time;
            
            // Removed Hit animation so enemies ignore hitstun completely
            PlaySound(hurtClip); // 🔊 SOUND

            // Halved knockback so it doesn't push them too far
            float dir = sr.flipX ? 1f : -1f;
            rb.linearVelocity = new Vector2(dir * (knockbackForce / 2f), 1.5f);
        }

        // Spawn damage popup
        Vector3 popupPos = transform.position + Vector3.up * 1f;
        DamagePopup.Create(popupPos, dmg);

        // Update Health Bar
        UpdateHealthBar();

        if (currentHP <= 0)
            Die();
    }

    protected virtual void Die()
    {
        isDead = true;
        CombatMetrics.RecordEnemyKill();
        anim.SetTrigger("Death");
        
        PlaySound(dieClip); // 🔊 SOUND

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        // Spawn XP particles
        SpawnXPParticles();

        // Unlock Almanac entry if configured
        UnlockAlmanacEntry();

        Destroy(gameObject, 1.5f);
    }

    protected void UnlockAlmanacEntry()
    {
        if (string.IsNullOrWhiteSpace(almanacID))
            return;

        if (CosmicMeows.Almanac.AlmanacManager.Instance != null)
        {
            CosmicMeows.Almanac.AlmanacManager.Instance.UnlockEntry(almanacID);
        }
    }

    void SpawnXPParticles()
    {
        if (xpDropCount <= 0) return;

        Vector3 spawnPos = transform.position + Vector3.up * 0.5f;
        XPParticle.SpawnParticles(spawnPos, xpDropCount, xpParticlePrefab);
    }

    // =============================
    // ANIMATIONS
    // =============================
    void UpdateAnimations()
    {
        anim.SetBool("isRunning", Mathf.Abs(rb.linearVelocity.x) > 0.1f);
        // Note: isGrounded and yVelocity parameters removed - enemies don't need them
    }

    // =============================
    // DEBUG
    // =============================
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }


        if (groundCheck != null)
            Gizmos.DrawWireSphere(groundCheck.position, groundRadius);

        // Cliff Check Visualization
        if (cliffCheck != null)
        {
            // Draw both left and right check positions so you can judge the radius in the editor
            Vector3 rightPos = cliffCheck.position + Vector3.right * cliffDistance;
            Vector3 leftPos  = cliffCheck.position + Vector3.left  * cliffDistance;
            float rayLength  = 1f;

            // Right-side check (orange)
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(rightPos, 0.05f);
            Gizmos.DrawLine(rightPos, rightPos + Vector3.down * rayLength);

            // Left-side check (yellow)
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(leftPos, 0.05f);
            Gizmos.DrawLine(leftPos, leftPos + Vector3.down * rayLength);

            // Center marker (white)
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(cliffCheck.position, 0.05f);
            Gizmos.DrawLine(cliffCheck.position + Vector3.left * cliffDistance,
                            cliffCheck.position + Vector3.right * cliffDistance);
        }

        // Health Bar Visualization
        if (showHealthBar)
        {
            Gizmos.color = Color.green;
            Vector3 hpPos = transform.position + Vector3.up * healthBarYOffset;
            Gizmos.DrawWireCube(hpPos, new Vector3(1f, 0.15f, 0.1f));
        }
    }

    // =============================
    // HEALTH BAR UI GENERATION
    // =============================
    void CreateHealthBar()
    {
        // 1. Create Canvas Child object
        GameObject canvasObj = new GameObject("HealthBarCanvas");
        canvasObj.transform.SetParent(transform);
        canvasObj.transform.localPosition = new Vector3(0, healthBarYOffset, 0);
        
        // CORRECTION: Counteract parent scaling so health bar is always the same size efficiently
        // We want global scale to be roughly (1, 1, 1) * 0.01f usually for World Space UI
        float parentScale = transform.localScale.x; 
        if (parentScale == 0) parentScale = 1;
        float parentScaleY = transform.localScale.y;
        if (parentScaleY == 0) parentScaleY = 1;

        // Apply scale-corrected offset
        canvasObj.transform.localPosition = new Vector3(0, healthBarYOffset / parentScaleY, 0);
        
        // We set local scale to ensure the final world size is consistent
        float targetWorldScale = 0.005f; // Small constant for world space canvas pixels
        canvasObj.transform.localScale = Vector3.one * (targetWorldScale / parentScale);

        // 2. Add Canvas Component
        healthBarCanvas = canvasObj.AddComponent<Canvas>();
        healthBarCanvas.renderMode = RenderMode.WorldSpace;
        healthBarCanvas.sortingOrder = 10; 

        // 3. Add Canvas Scaler
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10; 

        // 4. Set Base Size (Pixel dimensions)
        RectTransform rect = canvasObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(200, 30); // 200px wide, 30px tall (in canvas units)

        // 5. Create Border (White)
        GameObject borderObj = new GameObject("Border");
        borderObj.transform.SetParent(canvasObj.transform);
        borderObj.transform.localPosition = Vector3.zero;
        borderObj.transform.localScale = Vector3.one;
        
        Image borderImage = borderObj.AddComponent<Image>();
        borderImage.color = Color.white;

        RectTransform borderRect = borderObj.GetComponent<RectTransform>();
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = new Vector2(-2, -2); // 2px PADDING
        borderRect.offsetMax = new Vector2(2, 2);
        
        // 6. Create Background (Black)
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(borderObj.transform); // Child of border
        bgObj.transform.localPosition = Vector3.zero;
        bgObj.transform.localScale = Vector3.one;
        
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero; 

        // 7. Create Fill (Red)
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(bgObj.transform); // Child of BG
        fillObj.transform.localPosition = Vector3.zero;
        fillObj.transform.localScale = Vector3.one;

        healthBarFill = fillObj.AddComponent<Image>();
        healthBarFill.color = Color.red;
        // USE SIMPLE IMAGE + SCALE instead of Filled type (works better without sprite)
        healthBarFill.type = Image.Type.Simple; 

        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;
        
        // Pivot needs to be LEFT (0, 0.5) for default scaling
        fillRect.pivot = new Vector2(0f, 0.5f);
        
        // Initial Update
        UpdateHealthBar();
    }

    protected void UpdateHealthBar()
    {
        if (healthBarFill != null)
        {
            float pct = (float)currentHP / maxHP;
            if (pct < 0) pct = 0;
            if (pct > 1) pct = 1;
            
            // Scale X to represent fill
            healthBarFill.rectTransform.localScale = new Vector3(pct, 1, 1);
        }
    }
}
