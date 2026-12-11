using System.Collections;
using UnityEngine;

/// Mini-boss frog. Extends EnemyController.
/// Animation events: TongueGrab() and SpitHit() at hit frames.
public class FrogBoss : EnemyController
{
    [Header("Roam Bounds")]
    public float roamRadius = 11.5f;

    [Header("Detection")]
    public float detectionRadius = 6f;

    [Header("Tongue Attack")]
    public float tongueRange = 3.5f;
    public float tongueCooldown = 1.8f;
    public int   tongueDamage = 35;
    public float tonguePushForce = 14f;
    public float tongueAnimDuration = 0.8f;

    [Header("Spit Attack")]
    public float spitRange = 7f;
    public float spitCooldown = 2.5f;
    public float spitAnimDuration = 0.7f;
    [Tooltip("Poison damage per second")]
    public int   poisonDPS = 2;
    [Tooltip("How long poison deals damage in seconds")]
    public float poisonDuration = 6f;

    [Header("Hurt")]
    [Tooltip("How long the hurt animation plays (match clip length)")]
    public float hurtAnimDuration = 0.25f;

    [Header("Heal")]
    public float healThreshold = 0.4f;
    public int   healAmount = 20;
    public float healCooldown = 12f;
    public float healAnimDuration = 1f;

    [Header("Boss Defaults")]
    public int defaultMaxHP = 1000;

    [Header("Frog Audio")]
    public AudioClip tongueClip;      // wind-up / swing
    public AudioClip tongueHitClip;   // impact on player
    public AudioClip spitClip;        // wind-up / launch
    public AudioClip spitHitClip;     // poison lands on player
    public AudioClip healClip;

    // ── Internal ───────────────────────────────────────────
    Vector3 spawnPos;
    float   roamDir   = 1f;
    float   roamTimer = 0f;
    // Roam changes direction slowly — long interval
    const float roamChangeDirInterval = 4f;

    enum FrogState { Roam, Chase, StandAndFight, TongueAttack, SpitAttack, Hurt, Healing, Dead }
    FrogState state = FrogState.Roam;

    float tongueTimer = 0f;
    float spitTimer   = 0f;
    float healTimer   = 0f;
    bool  isActing    = false;

    // How close before frog stops chasing and starts attacking in place
    const float stopAndFightRange = 2.5f;

    protected override void Start()
    {
        maxHP = defaultMaxHP;
        base.Start();
        spawnPos = transform.position;
        roamDir  = Random.value > 0.5f ? 1f : -1f;
        roamTimer = roamChangeDirInterval;

        // Start all attack timers staggered so frog doesn't burst immediately
        tongueTimer = 0.5f;
        spitTimer   = 1.5f;
    }

    protected override void HandleAI()
    {
        if (isDead || isActing) return;

        tongueTimer -= Time.deltaTime;
        spitTimer   -= Time.deltaTime;
        healTimer   -= Time.deltaTime;

        float distToPlayer  = player != null
            ? Vector2.Distance(transform.position, player.position)
            : float.MaxValue;
        float distFromSpawn = Vector2.Distance(transform.position, spawnPos);

        switch (state)
        {
            case FrogState.Roam:
                if (player != null && distToPlayer <= detectionRadius)
                {
                    state = FrogState.Chase;
                    break;
                }
                DoRoam(distFromSpawn);
                break;

            case FrogState.Chase:
                // Leash — wander back if out of roam bounds
                if (distFromSpawn > roamRadius)
                {
                    state = FrogState.Roam;
                    rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                    break;
                }

                // Heal check — highest priority
                if (ShouldHeal())
                {
                    state = FrogState.Healing;
                    StartCoroutine(DoHeal());
                    break;
                }

                // Close enough — stop moving and fight
                if (distToPlayer <= stopAndFightRange)
                {
                    rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                    state = FrogState.StandAndFight;
                    break;
                }

                // Mid range — spit while closing in
                if (distToPlayer <= spitRange && spitTimer <= 0f)
                {
                    state = FrogState.SpitAttack;
                    StartCoroutine(DoSpit());
                    break;
                }

                DoChase();
                break;

            case FrogState.StandAndFight:
                FacePlayer();
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

                if (ShouldHeal())
                {
                    state = FrogState.Healing;
                    StartCoroutine(DoHeal());
                    break;
                }

                // Player moved away — chase again
                if (distToPlayer > tongueRange + 0.5f)
                {
                    state = FrogState.Chase;
                    break;
                }

                // Tongue — primary melee attack, spam it
                if (tongueTimer <= 0f)
                {
                    state = FrogState.TongueAttack;
                    StartCoroutine(DoTongue());
                    break;
                }

                // Spit while waiting for tongue cooldown (always valid in range)
                if (spitTimer <= 0f)
                {
                    state = FrogState.SpitAttack;
                    StartCoroutine(DoSpit());
                    break;
                }
                break;
        }
    }

    // ── Roam ───────────────────────────────────────────────
    void DoRoam(float distFromSpawn)
    {
        roamTimer -= Time.deltaTime;

        if (distFromSpawn >= roamRadius)
        {
            // Hit boundary — turn back toward spawn
            roamDir   = Mathf.Sign(spawnPos.x - transform.position.x);
            roamTimer = roamChangeDirInterval;
        }
        else if (roamTimer <= 0f)
        {
            // Slow random direction change
            roamDir   = Random.value > 0.5f ? 1f : -1f;
            roamTimer = roamChangeDirInterval;
        }

        sr.flipX = roamDir < 0;
        rb.linearVelocity = new Vector2(roamDir * moveSpeed * 0.4f, rb.linearVelocity.y);
    }

    // ── Chase ──────────────────────────────────────────────
    void DoChase()
    {
        if (player == null) return;
        float dir = player.position.x > transform.position.x ? 1f : -1f;
        sr.flipX = dir < 0;
        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
    }

    // ── Tongue ─────────────────────────────────────────────
    IEnumerator DoTongue()
    {
        isActing = true;
        rb.linearVelocity = Vector2.zero;
        FacePlayer();
        PlaySound(tongueClip);
        anim.SetTrigger("Tongue");
        yield return new WaitForSeconds(tongueAnimDuration);
        tongueTimer = tongueCooldown;
        isActing    = false;
        state       = FrogState.StandAndFight;
    }

    // Animation event — tongue hit frame
    public void TongueGrab()
    {
        if (isDead) return;
        if (player == null) return;
        if (Vector2.Distance(transform.position, player.position) > tongueRange + 1f) return;

        PlaySound(tongueHitClip);

        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null) pc.TakeDamage(tongueDamage, transform.position);

        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        if (playerRb != null)
        {
            // Push player away from frog
            Vector2 pushDir = ((Vector2)player.position - (Vector2)transform.position).normalized;
            playerRb.linearVelocity = pushDir * tonguePushForce;
        }
    }

    // ── Spit ───────────────────────────────────────────────
    IEnumerator DoSpit()
    {
        isActing = true;
        rb.linearVelocity = Vector2.zero;
        FacePlayer();
        PlaySound(spitClip);
        anim.SetTrigger("Spit");
        yield return new WaitForSeconds(spitAnimDuration);
        spitTimer = spitCooldown;
        isActing  = false;
        // Return to previous fight mode
        float distToPlayer = player != null
            ? Vector2.Distance(transform.position, player.position) : float.MaxValue;
        state = distToPlayer <= stopAndFightRange ? FrogState.StandAndFight : FrogState.Chase;
    }

    // Animation event — spit impact frame (applies poison, no direct damage)
    public void SpitHit()
    {
        if (isDead) return;
        if (player == null) return;
        if (Vector2.Distance(transform.position, player.position) > spitRange + 1f) return;
        PlaySound(spitHitClip);
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null) pc.ApplyPoison(poisonDPS, poisonDuration);
    }

    // ── Hurt ───────────────────────────────────────────────
    // No knockback, no hitstun — frog tanks hits and keeps attacking
    public override void TakeDamage(int dmg)
    {
        if (isDead) return;

        currentHP -= dmg;
        DamagePopup.Create(transform.position + Vector3.up, dmg);
        UpdateHealthBar();
        PlaySound(hurtClip);
        anim.SetTrigger("Hurt");

        if (currentHP <= 0) Die();
    }

    // ── Heal ───────────────────────────────────────────────
    bool ShouldHeal() => healTimer <= 0f && (float)currentHP / maxHP <= healThreshold;

    IEnumerator DoHeal()
    {
        isActing = true;
        rb.linearVelocity = Vector2.zero;
        PlaySound(healClip);
        anim.SetTrigger("Heal");
        yield return new WaitForSeconds(healAnimDuration);
        currentHP = Mathf.Min(currentHP + healAmount, maxHP);
        RefreshHealthBar();
        healTimer = healCooldown;
        isActing  = false;
        state     = FrogState.Chase;
    }

    // ── Helpers ────────────────────────────────────────────
    void FacePlayer()
    {
        if (player == null) return;
        sr.flipX = player.position.x < transform.position.x;
    }

    void RefreshHealthBar()
    {
        if (healthBarFill == null) return;
        float pct = Mathf.Clamp01((float)currentHP / maxHP);
        healthBarFill.rectTransform.localScale = new Vector3(pct, 1f, 1f);
    }

    // ── Die ────────────────────────────────────────────────
    protected override void Die()
    {
        state = FrogState.Dead;
        isDead = true;
        StopAllCoroutines();

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // Trigger the impact frame FIRST so it freezes the animator and
        // rigidbody before we kick off the death anim / sounds / destroy timer.
        // Otherwise those would start running in slow-mo and fall out of sync
        // with the silhouette hold.
        BossImpactFrame.Play(sr);

        anim.SetTrigger("Hurt");
        PlaySound(dieClip);
        SpawnXPParticlesPublic();
        UnlockAlmanacEntry();
        CombatMetrics.RecordEnemyKill();

        StartCoroutine(DeathFade());
    }

    IEnumerator DeathFade()
    {
        yield return new WaitForSeconds(0.3f);

        float duration  = 1.2f;
        float elapsed   = 0f;
        Color baseColor = sr.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            sr.color = new Color(1f,
                Mathf.Lerp(baseColor.g, 0f, t),
                Mathf.Lerp(baseColor.b, 0f, t),
                Mathf.Lerp(1f, 0f, t));
            yield return null;
        }

        Destroy(gameObject);
    }

    void SpawnXPParticlesPublic()
    {
        if (xpDropCount <= 0) return;
        XPParticle.SpawnParticles(transform.position + Vector3.up * 0.5f, xpDropCount, xpParticlePrefab);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? spawnPos : transform.position;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, roamRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, tongueRange);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, spitRange);
    }
}
