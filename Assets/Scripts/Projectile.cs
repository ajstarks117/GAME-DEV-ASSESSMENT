using System.Collections;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public enum ProjectileType { Ice, Lightning, Wind, Fire }

    [Header("Stats")]
    public int damage = 12;
    public float maxRange = 8f;

    [Header("Type")]
    public ProjectileType projectileType = ProjectileType.Ice;

    [Header("Spawn")]
    [Tooltip("Local offset from firePoint. X flips automatically with player direction.")]
    public Vector2 spawnOffset = Vector2.zero;

    [Header("Wind (stationary)")]
    [Tooltip("How many times the idle animation plays before expiring")]
    public int windLoopCount = 1;

    [Header("Hit")]
    public float hitAnimDuration = 0.3f;

    private Vector3 startPosition;
    private bool hasHit = false;
    private Rigidbody2D rb;
    private Animator anim;

    // Lightning: track already-hit enemies so pierce doesn't multi-hit same enemy
    private System.Collections.Generic.HashSet<EnemyController> lightningHit
        = new System.Collections.Generic.HashSet<EnemyController>();
    private bool lightningFirstHit = true;
    [HideInInspector] public Vector2 spawnDirection; // set by spawner, used for wind knockback

    void Start()
    {
        startPosition = transform.position;
        rb   = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        if (anim != null && projectileType == ProjectileType.Ice)
            anim.SetTrigger("Fire");

        if (projectileType == ProjectileType.Wind)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Static;
            }
            float clipLength = GetCurrentClipLength();
            StartCoroutine(WindLifetimeRoutine(clipLength > 0f ? clipLength * windLoopCount : 1f));
        }
        else
        {
            Destroy(gameObject, 5f);
        }
    }

    void Update()
    {
        if (hasHit) return;

        if (projectileType != ProjectileType.Wind
            && Vector3.Distance(startPosition, transform.position) >= maxRange)
            PlayHitAndDestroy();
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (col.CompareTag("Player")) return;

        if (col.CompareTag("Enemy"))
        {
            EnemyController enemy = col.GetComponentInParent<EnemyController>();
            if (enemy == null || enemy.IsDefeated) return;

            if (projectileType == ProjectileType.Lightning)
            {
                HandleLightningHit(enemy);
                return; // lightning pierces — don't destroy
            }

            if (hasHit) return;

            ApplyEffect(enemy);
            enemy.TakeDamage(damage);
            CombatMetrics.RecordPlayerDamageDealt(damage);

            if (projectileType == ProjectileType.Wind)
                return; // wind is stationary, stays alive

            StartCoroutine(HitStop());
        }
        else if (!col.isTrigger && projectileType != ProjectileType.Wind
                 && projectileType != ProjectileType.Lightning)
        {
            PlayHitAndDestroy();
        }
    }

    void HandleLightningHit(EnemyController enemy)
    {
        if (lightningHit.Contains(enemy)) return;
        lightningHit.Add(enemy);

        if (lightningFirstHit)
        {
            // First enemy: full damage + stun
            lightningFirstHit = false;
            enemy.TakeDamage(damage);
            CombatMetrics.RecordPlayerDamageDealt(damage);
            ApplyEffect(enemy);
        }
        else
        {
            // Subsequent pierced enemies: 50% damage, no stun
            int pierceDamage = Mathf.RoundToInt(damage * 0.5f);
            enemy.TakeDamage(pierceDamage);
            CombatMetrics.RecordPlayerDamageDealt(pierceDamage);
        }
    }

    void ApplyEffect(EnemyController enemy)
    {
        // Add status component if not present
        EnemyStatusEffects fx = enemy.GetComponent<EnemyStatusEffects>();
        if (fx == null) fx = enemy.gameObject.AddComponent<EnemyStatusEffects>();

        Vector2 travelDir = (projectileType == ProjectileType.Wind)
            ? spawnDirection
            : (rb != null ? rb.linearVelocity.normalized : Vector2.right);

        switch (projectileType)
        {
            case ProjectileType.Ice:       fx.ApplyIce();               break;
            case ProjectileType.Fire:      fx.ApplyFire();              break;
            case ProjectileType.Lightning: fx.ApplyLightning();         break;
            case ProjectileType.Wind:      fx.ApplyWind(travelDir);     break;
        }
    }

    void PlayHitAndDestroy()
    {
        if (hasHit) return;
        hasHit = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        DetachParticles();

        if (anim != null)
            anim.SetTrigger("Hit");

        Destroy(gameObject, hitAnimDuration);
    }

    float GetCurrentClipLength()
    {
        if (anim == null) return 0f;
        AnimatorClipInfo[] clips = anim.GetCurrentAnimatorClipInfo(0);
        return clips.Length > 0 ? clips[0].clip.length : 0f;
    }

    IEnumerator WindLifetimeRoutine(float lifetime)
    {
        yield return new WaitForSeconds(lifetime);
        WindExpire();
    }

    void WindExpire()
    {
        if (hasHit) return;
        hasHit = true;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        DetachParticles();
        Destroy(gameObject);
    }

    void DetachParticles()
    {
        foreach (var ps in GetComponentsInChildren<ParticleSystem>())
        {
            ps.transform.SetParent(null);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(ps.gameObject, ps.main.duration + ps.main.startLifetime.constantMax);
        }
    }

    IEnumerator HitStop()
    {
        PlayHitAndDestroy();
        CombatHitstop.Request(0.06f);
        yield break;
    }
}
