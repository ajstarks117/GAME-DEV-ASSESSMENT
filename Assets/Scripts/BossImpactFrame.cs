using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nine Sols-style impact frame for boss deaths: hitstop, then a fullscreen
/// white flash with a black boss silhouette punched on top of it, followed by
/// a slow-mo hold and ramp back to normal speed.
/// Call BossImpactFrame.Play(bossSprite) from the boss's Die() method.
/// </summary>
public class BossImpactFrame : MonoBehaviour
{
    // ── Tunables ─────────────────────────────────────────────
    const float HitstopDuration      = 0.45f;  // Hard freeze on killing blow
    const float SlowMoTimeScale      = 0.05f;  // How slow during the dramatic hold
    const float SlowMoHoldDuration   = 1.60f;  // Unscaled seconds to sit in slow-mo
    const float SlowMoRampDuration   = 0.90f;  // Unscaled seconds to ease back to 1.0
    const float FlashFadeInDuration  = 0.10f;  // Flash punch-in
    const float FlashFadeOutDuration = 1.20f;  // Flash fade-out
    const float SilhouetteHoldExtra  = 0.60f;  // Extra time to hold silhouette after flash fades
    const float ShakeMagnitude       = 0.45f;
    const float ShakeDuration        = 0.35f;

    static bool running = false;

    // Runtime tracking state for the silhouette
    SpriteRenderer trackedBoss;
    RectTransform silhouetteRT;
    Image silhouetteImg;
    Camera trackingCam;

    // Boss freeze state — restored when the impact frame ends
    Animator frozenAnimator;
    float frozenAnimSpeed;
    Rigidbody2D frozenRb;
    bool frozenRbWasSimulated;
    Vector2 frozenRbVelocity;
    Collider2D[] frozenColliders;

    public static void Play(SpriteRenderer bossSprite)
    {
        if (running) return;
        running = true;

        GameObject host = new GameObject("BossImpactFrame");
        DontDestroyOnLoad(host);
        BossImpactFrame impact = host.AddComponent<BossImpactFrame>();
        impact.StartCoroutine(impact.Run(bossSprite));
    }

    void LateUpdate()
    {
        // Lock the silhouette to the boss's on-screen position every frame so
        // it stays glued to the boss if the camera shakes or the boss moves.
        if (trackedBoss == null || silhouetteRT == null || trackingCam == null) return;

        // Live-sync sprite + flip from the tracked renderer so the silhouette
        // can never desync from the real boss pose.
        if (silhouetteImg != null && trackedBoss.sprite != null && silhouetteImg.sprite != trackedBoss.sprite)
            silhouetteImg.sprite = trackedBoss.sprite;
        silhouetteRT.localScale = new Vector3(trackedBoss.flipX ? -1f : 1f, 1f, 1f);

        Vector3 screenPos = trackingCam.WorldToScreenPoint(trackedBoss.bounds.center);
        silhouetteRT.position = new Vector3(screenPos.x, screenPos.y, 0f);

        // Re-compute size from current bounds in case the sprite has been
        // flipped or the camera has moved closer/farther.
        Vector3 minWS = trackedBoss.bounds.min;
        Vector3 maxWS = trackedBoss.bounds.max;
        Vector3 minSS = trackingCam.WorldToScreenPoint(minWS);
        Vector3 maxSS = trackingCam.WorldToScreenPoint(maxWS);
        float w = Mathf.Abs(maxSS.x - minSS.x);
        float h = Mathf.Abs(maxSS.y - minSS.y);
        silhouetteRT.sizeDelta = new Vector2(w, h);
    }

    IEnumerator Run(SpriteRenderer bossSprite)
    {
        // Snapshot the fixed-dt so we can restore the physics step at the end.
        // We deliberately do NOT snapshot Time.timeScale here — if another
        // system (e.g. CombatHitstop) has already set it to 0 on this same
        // frame, snapshotting that 0 would mean we "restore" to frozen game.
        // Assume normal gameplay resumes at 1.0 unless the game is paused.
        float originalFixedDt = Time.fixedDeltaTime;
        if (originalFixedDt <= 0f) originalFixedDt = 0.02f;

        // Block CombatHitstop from touching Time.timeScale while we own it.
        CombatHitstop.Suppressed = true;

        // Freeze the boss in place (animator + rigidbody) so the pose and
        // position can't drift from under the silhouette during the effect.
        FreezeBoss(bossSprite);

        // Build the fullscreen flash canvas + the boss silhouette image inside it.
        Canvas flashCanvas = BuildFlashCanvas(bossSprite, out Image flashImage, out silhouetteImg, out silhouetteRT);
        trackedBoss = bossSprite;
        trackingCam = Camera.main;

        // Prime the silhouette position immediately so it's correct on the first frame.
        if (trackedBoss != null && trackingCam != null) LateUpdate();

        // Kick a camera shake for extra juice.
        if (CameraShake.Instance != null)
            CameraShake.Instance.Shake(ShakeDuration, ShakeMagnitude);

        // ── 1. Hitstop: hard freeze ──────────────────────────
        Time.timeScale = 0f;
        Time.fixedDeltaTime = originalFixedDt * 0f;

        // Flash punch-in while frozen (unscaled). Silhouette is already fully
        // opaque on top, so during the flash-in the boss reads as a growing
        // black shape against a whitening background.
        yield return FadeImage(flashImage, 0f, 1f, FlashFadeInDuration);

        // Sit on pure white (with silhouette) for the remainder of the hitstop.
        float hitstopRemaining = HitstopDuration - FlashFadeInDuration;
        if (hitstopRemaining > 0f) yield return new WaitForSecondsRealtime(hitstopRemaining);

        // ── 2. Slow-mo flash fade-out ────────────────────────
        Time.timeScale = SlowMoTimeScale;
        Time.fixedDeltaTime = originalFixedDt * SlowMoTimeScale;

        // Fade the flash out while the silhouette stays opaque — the scene
        // re-emerges behind the black boss shape.
        yield return FadeImage(flashImage, 1f, 0f, FlashFadeOutDuration);

        // Sit on the silhouette against the revealed scene for a beat.
        if (SilhouetteHoldExtra > 0f)
            yield return new WaitForSecondsRealtime(SilhouetteHoldExtra);

        // Any leftover slow-mo hold time.
        float holdRemaining = SlowMoHoldDuration - FlashFadeOutDuration - SilhouetteHoldExtra;
        if (holdRemaining > 0f) yield return new WaitForSecondsRealtime(holdRemaining);

        // ── 3. Ramp time back to normal, fading the silhouette out alongside ──
        const float TargetTimeScale = 1f;
        float t = 0f;
        while (t < SlowMoRampDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / SlowMoRampDuration);
            float ts = Mathf.Lerp(SlowMoTimeScale, TargetTimeScale, k);
            Time.timeScale = ts;
            Time.fixedDeltaTime = originalFixedDt * ts;

            if (silhouetteImg != null)
            {
                Color c = silhouetteImg.color;
                c.a = 1f - k;
                silhouetteImg.color = c;
            }
            yield return null;
        }

        // Only restore timescale to 1 if the game isn't legitimately paused.
        if (!PauseManager.IsPaused)
            Time.timeScale = TargetTimeScale;
        Time.fixedDeltaTime = originalFixedDt;

        // Unfreeze the boss so its death animation / fade / destroy can proceed
        // at normal speed now that the dramatic moment is over.
        UnfreezeBoss();

        CombatHitstop.Suppressed = false;

        if (flashCanvas != null) Destroy(flashCanvas.gameObject);
        running = false;
        Destroy(gameObject);
    }

    void FreezeBoss(SpriteRenderer bossSprite)
    {
        if (bossSprite == null) return;

        frozenAnimator = bossSprite.GetComponentInParent<Animator>();
        if (frozenAnimator != null)
        {
            frozenAnimSpeed = frozenAnimator.speed;
            frozenAnimator.speed = 0f;
        }

        frozenRb = bossSprite.GetComponentInParent<Rigidbody2D>();
        if (frozenRb != null)
        {
            frozenRbWasSimulated = frozenRb.simulated;
            frozenRbVelocity = frozenRb.linearVelocity;
            frozenRb.linearVelocity = Vector2.zero;
            frozenRb.simulated = false;
        }

        // Disable every 2D collider on the boss root so any queued attack
        // hitscan / physics query can't find the player during or after the
        // impact frame. The boss is dying — it should not be able to hit
        // back, ever, from the moment the killing blow lands.
        Transform root = frozenRb != null ? frozenRb.transform : bossSprite.transform;
        while (root.parent != null && root.parent.GetComponentInChildren<Animator>() == frozenAnimator && frozenAnimator != null)
            root = root.parent;
        frozenColliders = root.GetComponentsInChildren<Collider2D>(includeInactive: false);
        for (int i = 0; i < frozenColliders.Length; i++)
            if (frozenColliders[i] != null) frozenColliders[i].enabled = false;
    }

    void UnfreezeBoss()
    {
        if (frozenAnimator != null)
        {
            frozenAnimator.speed = frozenAnimSpeed > 0f ? frozenAnimSpeed : 1f;
            frozenAnimator = null;
        }

        if (frozenRb != null)
        {
            // Don't re-enable simulation on purpose: the boss is dying. The
            // boss's own Die() path already disables physics and kicks off
            // the death fade / destroy timer. Leaving simulated=false matches
            // that intent.
            frozenRb = null;
        }
    }

    IEnumerator FadeImage(Image img, float fromA, float toA, float duration)
    {
        if (img == null || duration <= 0f)
        {
            if (img != null)
            {
                Color c = img.color; c.a = toA; img.color = c;
            }
            yield break;
        }

        float t = 0f;
        Color col = img.color;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            col.a = Mathf.Lerp(fromA, toA, Mathf.Clamp01(t / duration));
            img.color = col;
            yield return null;
        }
        col.a = toA;
        img.color = col;
    }

    Canvas BuildFlashCanvas(SpriteRenderer bossSprite, out Image flashImage, out Image silhouette, out RectTransform silhouetteRect)
    {
        GameObject canvasObj = new GameObject("BossImpactFlashCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760; // Draw over everything else

        canvasObj.AddComponent<CanvasScaler>();

        // Fullscreen white flash (drawn first → behind silhouette).
        GameObject flashObj = new GameObject("Flash");
        flashObj.transform.SetParent(canvasObj.transform, false);
        flashImage = flashObj.AddComponent<Image>();
        flashImage.color = new Color(1f, 1f, 1f, 0f);
        flashImage.raycastTarget = false;

        RectTransform flashRT = flashImage.rectTransform;
        flashRT.anchorMin = Vector2.zero;
        flashRT.anchorMax = Vector2.one;
        flashRT.offsetMin = Vector2.zero;
        flashRT.offsetMax = Vector2.zero;

        // Boss silhouette (drawn second → on top of flash).
        GameObject silObj = new GameObject("BossSilhouette");
        silObj.transform.SetParent(canvasObj.transform, false);
        silhouette = silObj.AddComponent<Image>();
        silhouette.raycastTarget = false;
        silhouette.color = Color.black;
        silhouette.preserveAspect = true;

        // Build a UI sprite from the boss's current sprite. We can reuse the
        // same Sprite asset directly — Image accepts any Sprite, not just UI ones.
        if (bossSprite != null && bossSprite.sprite != null)
            silhouette.sprite = bossSprite.sprite;

        silhouetteRect = silhouette.rectTransform;
        silhouetteRect.anchorMin = new Vector2(0f, 0f);
        silhouetteRect.anchorMax = new Vector2(0f, 0f);
        silhouetteRect.pivot     = new Vector2(0.5f, 0.5f);

        // Mirror the silhouette to match the boss's flipX so it reads correctly.
        if (bossSprite != null && bossSprite.flipX)
            silhouetteRect.localScale = new Vector3(-1f, 1f, 1f);

        return canvas;
    }
}
