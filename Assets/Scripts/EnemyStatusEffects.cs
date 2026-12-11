using System.Collections;
using UnityEngine;

/// <summary>
/// Attach at runtime to any enemy hit by a status-effect projectile.
/// One effect active at a time — second hit of same type refreshes, different type replaces.
/// </summary>
[RequireComponent(typeof(EnemyController))]
public class EnemyStatusEffects : MonoBehaviour
{
    public enum EffectType { None, Ice, Fire, Lightning, Wind }

    // ── tunables ──
    const float IceSlowPercent    = 0.45f;   // 45% speed reduction
    const float IceDuration       = 3f;
    const float FireTickInterval  = 1.5f;
    const float FireDuration      = 4f;
    const int   FireTickDamage    = 1;
    const float LightningStunDur  = 0.6f;
    const float WindKnockback     = 5f;
    const float WindLiftY         = 3f;
    const float WindTintDuration  = 0.5f;
    const float FlashDuration     = 0.08f;   // initial color flash on hit

    // tint colors
    static readonly Color IceTint       = new Color(0.75f, 0.88f, 1f);
    static readonly Color FireTint      = new Color(1f, 0.72f, 0.55f);
    static readonly Color LightningTint = new Color(1f, 0.97f, 0.65f);
    static readonly Color WindTint      = new Color(0.72f, 1f, 0.72f);

    EnemyController enemy;
    Rigidbody2D rb;
    SpriteRenderer sr;

    EffectType currentEffect = EffectType.None;
    Coroutine effectCoroutine;
    Color originalColor;

    void Awake()
    {
        enemy = GetComponent<EnemyController>();
        rb    = GetComponent<Rigidbody2D>();
        sr    = GetComponent<SpriteRenderer>();
        originalColor = sr != null ? sr.color : Color.white;
    }

    // ── Public entry points ──

    public void ApplyIce()       => StartEffect(EffectType.Ice,       IceTint,       IceRoutine());
    public void ApplyFire()      => StartEffect(EffectType.Fire,      FireTint,      FireRoutine());
    public void ApplyLightning() => StartEffect(EffectType.Lightning, LightningTint, LightningRoutine());
    public void ApplyWind(Vector2 hitDirection) => StartEffect(EffectType.Wind, WindTint, WindRoutine(hitDirection));

    void StartEffect(EffectType type, Color tint, IEnumerator routine)
    {
        // Cancel current effect cleanly
        if (effectCoroutine != null)
        {
            StopCoroutine(effectCoroutine);
            RevertSpeed();
            SetTint(originalColor);
        }

        currentEffect  = type;
        effectCoroutine = StartCoroutine(RunEffect(tint, routine));
    }

    IEnumerator RunEffect(Color tint, IEnumerator inner)
    {
        // Brief flash on hit
        yield return StartCoroutine(FlashColor(tint));

        // Sustain tint
        SetTint(tint);

        yield return StartCoroutine(inner);

        // Revert
        SetTint(originalColor);
        currentEffect = EffectType.None;
        effectCoroutine = null;
    }

    // ── Effect routines ──

    IEnumerator IceRoutine()
    {
        SetSpeed(1f - IceSlowPercent);
        yield return new WaitForSeconds(IceDuration);
        RevertSpeed();
    }

    IEnumerator FireRoutine()
    {
        float elapsed = 0f;
        while (elapsed < FireDuration)
        {
            yield return new WaitForSeconds(FireTickInterval);
            elapsed += FireTickInterval;
            if (enemy.IsDefeated) yield break;
            enemy.TakeDamage(FireTickDamage);
        }
    }

    IEnumerator LightningRoutine()
    {
        // Stun: freeze movement briefly
        SetSpeed(0f);
        if (rb != null) rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(LightningStunDur);
        RevertSpeed();
    }

    IEnumerator WindRoutine(Vector2 dir)
    {
        // Knockback burst — push in projectile direction with a lift
        if (rb != null)
            rb.linearVelocity = new Vector2(dir.x * WindKnockback, WindLiftY);

        yield return new WaitForSeconds(WindTintDuration);
    }

    // ── Helpers ──

    float originalSpeed = -1f;

    void SetSpeed(float multiplier)
    {
        if (originalSpeed < 0f) originalSpeed = enemy.moveSpeed;
        enemy.moveSpeed = originalSpeed * multiplier;
    }

    void RevertSpeed()
    {
        if (originalSpeed >= 0f)
        {
            enemy.moveSpeed = originalSpeed;
            originalSpeed = -1f;
        }
    }

    void SetTint(Color c)
    {
        if (sr != null) sr.color = c;
    }

    IEnumerator FlashColor(Color tint)
    {
        // Flash white → tint color quickly for instant feedback
        SetTint(Color.white);
        yield return new WaitForSeconds(FlashDuration * 0.5f);
        SetTint(tint);
        yield return new WaitForSeconds(FlashDuration * 0.5f);
    }
}
