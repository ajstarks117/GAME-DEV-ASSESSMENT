using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mouse Trace Attack — hold Middle Mouse to draw a trace path.
/// On release, the cat follows the exact path at high speed.
/// Enemies along the path are attacked each time the cat passes them.
/// Tracing back and forth over the same enemy = multiple hits.
/// </summary>
public class MouseTraceAttack : MonoBehaviour
{
    [Header("Trace Detection")]
    public float traceDetectRadius = 2.0f;
    public LayerMask enemyLayer;

    [Header("Damage")]
    public int traceDamage = 15;

    [Header("Trace Duration")]
    public float maxTraceDuration = 3f;
    public float traceAbilityCooldown = 2f;

    [Header("Path Follow Speed")]
    [Tooltip("How fast the cat follows the trace path (units/sec)")]
    public float pathFollowSpeed = 40f;
    [Tooltip("Brief pause when hitting an enemy")]
    public float hitPauseDuration = 0.05f;

    [Header("Trail Visuals")]
    public Color traceColorStart = new Color(0f, 1f, 1f, 0.9f);
    public Color traceColorEnd = new Color(0.6f, 0.2f, 1f, 0.4f);
    public float traceLineWidth = 0.12f;
    public float tracePointMinDistance = 0.25f;
    public int maxTracePoints = 300;
    public float trailFadeSpeed = 3f;

    [Header("Hit VFX")]
    [Tooltip("Very subtle shake — 0 to disable")]
    public float cameraShakeIntensity = 0.05f;
    public float cameraShakeDuration = 0.04f;
    [Tooltip("Brief time-slow on each hit (1 = no slow)")]
    [Range(0.05f, 1f)]
    public float hitTimeScale = 0.3f;
    public float hitSlowDuration = 0.04f;

    [Header("Afterimage")]
    public Color afterimageColor = new Color(0.3f, 0.8f, 1f, 0.5f);
    public Color strikeAfterimageColor = new Color(1f, 0.3f, 0.3f, 0.6f);
    public float afterimageInterval = 0.02f;

    [Header("Audio")]
    public AudioClip traceStartClip;
    public AudioClip strikeHitClip;
    public AudioClip traceEndClip;

    // State
    enum TraceState { Idle, Tracing, FollowingPath }
    TraceState state = TraceState.Idle;
    bool weLockedInput = false;

    // References
    PlayerController playerCtrl;
    Rigidbody2D rb;
    Camera mainCam;
    AudioSource audioSource;

    // Trace state
    float traceDurationTimer;
    float cooldownTimer;
    bool wasAttackModeBefore;
    Vector3 returnPosition;
    LineRenderer traceLine;
    List<Vector3> tracePoints = new List<Vector3>();

    // Coroutine tracking
    Coroutine activeCoroutine;

    // Cached references
    GameObject movementCat;
    GameObject attackCat;

    // Saved state for recovery
    RigidbodyType2D savedBodyType;
    float afterimageTimer;

    // Per-segment hit tracking (reset between path segments, not globally)
    // This allows re-hitting the same enemy on a new pass
    HashSet<int> currentSegmentHits = new HashSet<int>();
    float lastHitDistance = -1f;
    float hitCooldownDistance = 1.5f; // Must travel this far before re-hitting same enemy

    void Start()
    {
        playerCtrl = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        mainCam = Camera.main;
        audioSource = GetComponent<AudioSource>();

        if (playerCtrl != null)
        {
            movementCat = playerCtrl.movementCatPrefab;
            attackCat = playerCtrl.attackCatPrefab;
            playerCtrl.inputLocked = false;
        }

        if (rb != null)
            savedBodyType = rb.bodyType;

        CreateLineRenderer();
    }

    void CreateLineRenderer()
    {
        GameObject lineObj = new GameObject("TraceLineRenderer");
        lineObj.transform.SetParent(null);
        traceLine = lineObj.AddComponent<LineRenderer>();

        traceLine.material = new Material(Shader.Find("Sprites/Default"));
        traceLine.startColor = traceColorStart;
        traceLine.endColor = traceColorEnd;
        traceLine.startWidth = traceLineWidth;
        traceLine.endWidth = traceLineWidth * 0.3f;
        traceLine.positionCount = 0;
        traceLine.useWorldSpace = true;
        traceLine.sortingOrder = 100;
        traceLine.numCornerVertices = 5;
        traceLine.numCapVertices = 5;
        traceLine.enabled = false;
    }

    void Update()
    {
        if (PauseManager.IsPaused) return;
        if (playerCtrl == null) return;

        // Safety: if Idle but we still have input locked, force-unlock
        if (state == TraceState.Idle && weLockedInput)
            ForceCleanup();

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        switch (state)
        {
            case TraceState.Idle:
                if (Input.GetMouseButtonDown(2) && cooldownTimer <= 0f && !RadialMenuController.IsOpen)
                    StartTracing();
                break;

            case TraceState.Tracing:
                HandleTracingState();
                break;

            case TraceState.FollowingPath:
                // Handled by coroutine
                break;
        }

        // Fade trail after done
        if (state == TraceState.Idle && traceLine != null && traceLine.enabled)
            FadeTrail();
    }

    // ============================================
    // TRACING — draw path, DON'T attack
    // ============================================
    void HandleTracingState()
    {
        traceDurationTimer -= Time.deltaTime;

        if (Input.GetMouseButtonUp(2) || traceDurationTimer <= 0f)
        {
            LaunchPathFollow();
            return;
        }

        Vector3 mouseWorld = GetMouseWorldPosition();
        AddTracePoint(mouseWorld);
        UpdateLineRenderer();
    }

    void StartTracing()
    {
        state = TraceState.Tracing;
        traceDurationTimer = maxTraceDuration;

        wasAttackModeBefore = playerCtrl.isAttackMode;
        returnPosition = transform.position;

        playerCtrl.inputLocked = true;
        weLockedInput = true;

        rb.linearVelocity = Vector2.zero;

        tracePoints.Clear();

        if (traceLine != null)
        {
            traceLine.enabled = true;
            traceLine.positionCount = 0;
            traceLine.startColor = traceColorStart;
            traceLine.endColor = traceColorEnd;
        }

        PlaySound(traceStartClip);
    }

    // ============================================
    // LAUNCH PATH FOLLOW on release
    // ============================================
    void LaunchPathFollow()
    {
        if (tracePoints.Count < 2)
        {
            EndAbility();
            return;
        }

        state = TraceState.FollowingPath;
        activeCoroutine = StartCoroutine(FollowPathCoroutine());
    }

    // ============================================
    // CORE: Cat follows the exact trace path at high speed
    // ============================================
    IEnumerator FollowPathCoroutine()
    {
        Vector3 startPos = transform.position;

        // Switch to Attack Cat
        ForceAttackCat(true);

        // Go kinematic for smooth transform control
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;

        // Track distance traveled (for re-hit cooldowns)
        float totalDistTraveled = 0f;
        // Map enemy instance ID -> last-hit distance
        Dictionary<int, float> enemyHitDistances = new Dictionary<int, float>();

        // Follow each point in the trace path
        for (int i = 0; i < tracePoints.Count; i++)
        {
            Vector3 target = tracePoints[i];
            Vector3 origin = transform.position;
            float segmentDist = Vector3.Distance(origin, target);

            if (segmentDist < 0.01f) continue;

            // Face movement direction
            bool faceLeft = target.x < origin.x;
            SetSpriteFlip(faceLeft);

            // Move smoothly toward this trace point
            float segmentTraveled = 0f;

            while (segmentTraveled < segmentDist)
            {
                float step = pathFollowSpeed * Time.deltaTime;
                segmentTraveled += step;
                totalDistTraveled += step;

                float t = Mathf.Clamp01(segmentTraveled / segmentDist);
                transform.position = Vector3.Lerp(origin, target, t);

                // Spawn afterimage
                SpawnAfterimage(afterimageColor);

                // Check for enemies near current position
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, traceDetectRadius, enemyLayer);
                foreach (var hit in hits)
                {
                    EnemyController ec = hit.GetComponent<EnemyController>();
                    if (ec == null || ec.IsDefeated) continue;

                    int id = hit.gameObject.GetInstanceID();

                    // Check if we've traveled far enough to re-hit this enemy
                    if (enemyHitDistances.ContainsKey(id))
                    {
                        float lastHitDist = enemyHitDistances[id];
                        if (totalDistTraveled - lastHitDist < hitCooldownDistance)
                            continue; // Too close to last hit — skip
                    }

                    // HIT!
                    enemyHitDistances[id] = totalDistTraveled;

                    ec.TakeDamage(traceDamage);
                    TriggerAttackAnim();
                    PlaySound(strikeHitClip);
                    SpawnAfterimage(strikeAfterimageColor);

                    Debug.Log($"[TraceAttack] HIT {ec.name} for {traceDamage} (dist: {totalDistTraveled:F1})");

                    // Subtle camera shake
                    if (cameraShakeIntensity > 0f && CameraShake.Instance != null)
                        CameraShake.Instance.Shake(cameraShakeDuration, cameraShakeIntensity);

                    // Brief time-slow for impact
                    if (hitTimeScale < 1f)
                    {
                        Time.timeScale = hitTimeScale;
                        yield return new WaitForSecondsRealtime(hitSlowDuration);
                        Time.timeScale = 1f;
                    }

                    // Tiny pause at hit
                    yield return new WaitForSeconds(hitPauseDuration);

                    // Re-face direction after pause
                    if (i < tracePoints.Count - 1)
                    {
                        bool newFace = tracePoints[i].x < transform.position.x;
                        SetSpriteFlip(newFace);
                    }
                }

                yield return null;
            }

            transform.position = target;

            // Trim the line renderer as cat progresses (visual feedback)
            UpdateLineRendererProgress(i);
        }

        // --- SMOOTH RETURN TO START ---
        Vector3 returnOrigin = transform.position;
        float returnDist = Vector3.Distance(returnOrigin, startPos);

        if (returnDist > 0.1f)
        {
            bool faceReturn = startPos.x < returnOrigin.x;
            SetSpriteFlip(faceReturn);

            float returnTraveled = 0f;
            while (returnTraveled < returnDist)
            {
                float step = pathFollowSpeed * 1.2f * Time.deltaTime; // Slightly faster return
                returnTraveled += step;

                float t = Mathf.Clamp01(returnTraveled / returnDist);
                float smooth = t * t * (3f - 2f * t); // SmoothStep for nice decel
                transform.position = Vector3.Lerp(returnOrigin, startPos, smooth);

                SpawnAfterimage(afterimageColor);
                yield return null;
            }
        }

        transform.position = startPos;

        activeCoroutine = null;
        EndAbility();
    }

    // Trim the line renderer as cat progresses through path
    void UpdateLineRendererProgress(int currentIndex)
    {
        if (traceLine == null || tracePoints.Count == 0) return;

        // Show only the remaining portion of the path
        int remaining = tracePoints.Count - currentIndex - 1;
        if (remaining <= 0)
        {
            traceLine.positionCount = 0;
            return;
        }

        Vector3[] remainingPoints = new Vector3[remaining];
        for (int i = 0; i < remaining; i++)
            remainingPoints[i] = tracePoints[currentIndex + 1 + i];

        traceLine.positionCount = remaining;
        traceLine.SetPositions(remainingPoints);
    }

    // ============================================
    // END / CLEANUP
    // ============================================
    void EndAbility()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        state = TraceState.Idle;

        if (rb != null)
        {
            rb.bodyType = savedBodyType;
            rb.linearVelocity = Vector2.zero;
        }

        Time.timeScale = 1f;
        RestoreOriginalForm();

        if (weLockedInput && playerCtrl != null)
        {
            playerCtrl.inputLocked = false;
            weLockedInput = false;
        }

        cooldownTimer = traceAbilityCooldown;
        PlaySound(traceEndClip);
    }

    void ForceCleanup()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        state = TraceState.Idle;

        if (rb != null)
        {
            rb.bodyType = savedBodyType;
            rb.linearVelocity = Vector2.zero;
        }

        Time.timeScale = 1f;
        RestoreOriginalForm();

        if (weLockedInput && playerCtrl != null)
        {
            playerCtrl.inputLocked = false;
            weLockedInput = false;
        }
    }

    void OnDisable() { ForceCleanup(); }
    void OnDestroy()
    {
        ForceCleanup();
        if (traceLine != null)
            Destroy(traceLine.gameObject);
    }

    // ============================================
    // TRACE POINT RECORDING
    // ============================================
    void AddTracePoint(Vector3 worldPos)
    {
        if (tracePoints.Count == 0)
        {
            tracePoints.Add(worldPos);
            return;
        }

        Vector3 lastPoint = tracePoints[tracePoints.Count - 1];
        if (Vector3.Distance(worldPos, lastPoint) >= tracePointMinDistance)
        {
            tracePoints.Add(worldPos);
            if (tracePoints.Count > maxTracePoints)
                tracePoints.RemoveAt(0);
        }
    }

    void UpdateLineRenderer()
    {
        if (traceLine == null || tracePoints.Count == 0) return;
        traceLine.positionCount = tracePoints.Count;
        traceLine.SetPositions(tracePoints.ToArray());
    }

    void FadeTrail()
    {
        if (traceLine == null) return;

        Color startC = traceLine.startColor;
        startC.a -= trailFadeSpeed * Time.unscaledDeltaTime;

        if (startC.a <= 0f)
        {
            traceLine.enabled = false;
            traceLine.positionCount = 0;
            tracePoints.Clear();
            return;
        }

        Color endC = traceLine.endColor;
        endC.a = Mathf.Max(0f, endC.a - trailFadeSpeed * Time.unscaledDeltaTime);

        traceLine.startColor = startC;
        traceLine.endColor = endC;
    }

    // ============================================
    // FORM SWITCHING
    // ============================================
    void ForceAttackCat(bool showAttackCat)
    {
        if (movementCat == null || attackCat == null) return;

        if (showAttackCat)
        {
            movementCat.SetActive(false);
            attackCat.SetActive(true);
        }
        else
        {
            attackCat.SetActive(false);
            movementCat.SetActive(true);
        }
    }

    void RestoreOriginalForm()
    {
        if (movementCat == null || attackCat == null) return;

        if (wasAttackModeBefore)
        {
            movementCat.SetActive(false);
            attackCat.SetActive(true);
        }
        else
        {
            attackCat.SetActive(false);
            movementCat.SetActive(true);
        }

        if (playerCtrl != null)
        {
            playerCtrl.isAttackMode = wasAttackModeBefore;
            playerCtrl.SyncFormReferences();
        }
    }

    // ============================================
    // HELPERS
    // ============================================
    Vector3 GetMouseWorldPosition()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = -mainCam.transform.position.z;
        return mainCam.ScreenToWorldPoint(mousePos);
    }

    void SetSpriteFlip(bool faceLeft)
    {
        SpriteRenderer moveSR = movementCat != null ? movementCat.GetComponent<SpriteRenderer>() : null;
        SpriteRenderer atkSR = attackCat != null ? attackCat.GetComponent<SpriteRenderer>() : null;

        if (moveSR != null && movementCat.activeSelf) moveSR.flipX = faceLeft;
        if (atkSR != null && attackCat.activeSelf) atkSR.flipX = faceLeft;
    }

    void TriggerAttackAnim()
    {
        Animator atkAnim = attackCat != null ? attackCat.GetComponent<Animator>() : null;
        if (atkAnim != null)
            atkAnim.SetTrigger("MeleeAttack");
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }

    // ============================================
    // AFTERIMAGE
    // ============================================
    void SpawnAfterimage(Color tint)
    {
        afterimageTimer -= Time.deltaTime;
        if (afterimageTimer > 0f) return;
        afterimageTimer = afterimageInterval;

        SpriteRenderer currentSR = GetActiveSpriteRenderer();
        if (currentSR == null || currentSR.sprite == null) return;

        GameObject ghost = new GameObject("TraceAfterimage");
        ghost.transform.position = currentSR.transform.position;
        ghost.transform.rotation = currentSR.transform.rotation;
        ghost.transform.localScale = currentSR.transform.lossyScale;

        SpriteRenderer ghostSR = ghost.AddComponent<SpriteRenderer>();
        ghostSR.sprite = currentSR.sprite;
        ghostSR.flipX = currentSR.flipX;
        ghostSR.flipY = currentSR.flipY;
        ghostSR.sortingOrder = currentSR.sortingOrder - 1;
        ghostSR.color = tint;

        ghost.AddComponent<TraceAfterimage>();
        Destroy(ghost, 0.4f);
    }

    SpriteRenderer GetActiveSpriteRenderer()
    {
        if (attackCat != null && attackCat.activeSelf)
            return attackCat.GetComponent<SpriteRenderer>();
        if (movementCat != null && movementCat.activeSelf)
            return movementCat.GetComponent<SpriteRenderer>();
        return null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
        if (Application.isPlaying && mainCam != null)
            Gizmos.DrawWireSphere(GetMouseWorldPosition(), traceDetectRadius);
    }
}

/// <summary>
/// Fades a SpriteRenderer alpha to 0 then self-destructs.
/// </summary>
public class TraceAfterimage : MonoBehaviour
{
    SpriteRenderer sr;
    float fadeSpeed = 3f;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a -= fadeSpeed * Time.deltaTime;
        sr.color = c;
        if (c.a <= 0f) Destroy(gameObject);
    }
}
