using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class PlayerOverpowerAbility : MonoBehaviour
{
    [Header("Dependencies")]
    public PlayerController player;
    public Volume globalVolume;
    public GameObject circleVisualPrefab; // Assign a simple white circle sprite prefab
    
    [Header("Audio")]
    [Header("Audio")]
    public AudioClip opMusicClip; // Assign your OP music file here
    
    [Header("Health Drain")]
    public float hpDrainRate = 10f; // HP lost per second
    public Color opHealthBarColor = new Color(0.6f, 0f, 1f); // Purple
    
    private float hpDrainTimer;

    [Header("Settings")]
    public float maxScale = 50f; // Scale of the circle to cover the screen
    public float transitionDuration = 1.0f;

    [Header("Render Isolation")]
    public bool forceUnlitCatMaterial = true;

    [Header("Overpower Stats")]
    public float moveSpeedMultiplier = 2.0f;
    public float jumpForceMultiplier = 1.3f;

    public int attackDamageMultiplier = 10;
    public int rangedDamageMultiplier = 5; // New multiplier for projectiles
    
    // Internal State
    private bool isOverpowered = false;
    private bool isTransitioning = false;
    private Coroutine transitionCoroutine;

    // Public read-only state so other systems (like tutorial) can validate OP-specific actions.
    public bool IsOverpoweredActive => isOverpowered && !isTransitioning;

    // Stored Original Values
    
    private float originalMoveSpeedMovement;
    private float originalJumpForceMovement;
    
    private int originalMeleeDamage;
    private int originalMeleeComboDamage;
    private int originalRangedDamage;
    
    // Stored Unlock States
    private bool storedDash;
    private bool storedPowerShot;
    private bool storedWallSlide;
    private bool storedDoubleJump;
    private bool storedMelee;
    private bool storedCombo;

    private GameObject currentCircle;
    private ColorAdjustments colorAdjustments;
    
    // Ghost Trails
    private GhostTrail ghostTrailMovement;
    private GhostTrail ghostTrailAttack;

    // Player color camera (keeps cat in colour while world is grey)
    private Camera playerColorCam;

    void Start()
    {
        if (player == null) player = GetComponent<PlayerController>();
        
        // Setup Ghost Trails on child objects
        if (player != null)
        {
            if (player.movementCatPrefab != null)
            {
                ghostTrailMovement = player.movementCatPrefab.AddComponent<GhostTrail>();
                ghostTrailMovement.enabled = false; 
            }
            
            if (player.attackCatPrefab != null)
            {
                ghostTrailAttack = player.attackCatPrefab.AddComponent<GhostTrail>();
                ghostTrailAttack.enabled = false;
            }
        }
        
        // Late hook because Start runs after OnEnable
        if (player != null)
        {
             player.OnPlayerDeath -= HandlePlayerDeath; // Prevent double sub
             player.OnPlayerDeath += HandlePlayerDeath;
        }

        if (globalVolume == null)
        {
            globalVolume = FindFirstObjectByType<Volume>();
            if (globalVolume == null)
            {
                Debug.LogError("[Overpower] No Global Volume found in scene! Black & White effect will NOT work.");
            }
        }

        // Try to FORCE ENABLE Post Processing on Main Camera
        if (Camera.main != null)
        {
            var camData = Camera.main.GetUniversalAdditionalCameraData();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                Debug.Log("[Overpower] Enforced Post Processing on Main Camera");
            }
        }

        // Try to get ColorAdjustments from volume
        if (globalVolume != null && globalVolume.profile != null)
        {
            if (!globalVolume.profile.TryGet(out colorAdjustments))
            {
                // Component doesn't exist?
                Debug.LogWarning("[Overpower] ColorAdjustments not found in Volume Profile. Grayscale effect may not work.");
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P) && !isTransitioning)
        {
            if (isOverpowered)
            {
                // Manual Deactivate
                ToggleOverpower();
            }
            else if (player.currentHP > 1) 
            {
                // Only activate if we have > 1 HP to spend
                ToggleOverpower();
            }
        }
        
        // Health Drain Logic
        if (isOverpowered && !isTransitioning)
        {
            if (PlayerProgress.storyMode)
            {
                // Story Mode: continuous drain that empties the bar over ~2 minutes.
                // Accumulate fractional HP in hpDrainTimer, subtract whole HP as it crosses 1.
                const float StoryModeDurationSeconds = 120f;
                float hpPerSecond = Mathf.Max(1, player.maxHP) / StoryModeDurationSeconds;
                hpDrainTimer += Time.deltaTime * hpPerSecond;

                if (hpDrainTimer >= 1f)
                {
                    int whole = Mathf.FloorToInt(hpDrainTimer);
                    hpDrainTimer -= whole;
                    player.currentHP -= whole;

                    if (player.currentHP <= 1)
                    {
                        player.currentHP = 1;
                        Deactivate();
                    }
                }
            }
            else
            {
                // Hard Mode: original tick behavior (1 HP every 1/hpDrainRate seconds).
                hpDrainTimer += Time.deltaTime;
                float tickInterval = 1f / hpDrainRate;

                if (hpDrainTimer >= tickInterval)
                {
                    hpDrainTimer = 0;
                    player.currentHP -= 1; // Direct modification to avoid "TakeDamage" shake/flash

                    if (player.currentHP <= 1)
                    {
                        player.currentHP = 1;
                        Deactivate();
                    }
                }
            }

            UpdateVignette();

            // Keep overlay camera in sync with main camera zoom
            if (playerColorCam != null && Camera.main != null)
                playerColorCam.orthographicSize = Camera.main.orthographicSize;
        }
    }

    void OnEnable()
    {
        // We need player ref. If it's assigned in inspector, this works.
        // If assigned in Start, we might need to hook there too.
        if (player != null) 
        {
            player.OnPlayerDeath += HandlePlayerDeath;
        }
    }

    void OnDisable()
    {
        if (player != null)
        {
            player.OnPlayerDeath -= HandlePlayerDeath;
        }

        if (isOverpowered)
        {
            RemovePlayerColorCamera();
            isOverpowered = false;
        }
    }

    void HandlePlayerDeath()
    {
        if (isOverpowered)
        {
            Deactivate();
        }
    }

    void OnDestroy()
    {
        // Ensure music stops if we change scenes while overpowered
        if (isOverpowered && MusicManager.instance != null)
        {
            MusicManager.instance.StopOverrideMusic();
        }
    }

    void ToggleOverpower()
    {
        if (isOverpowered)
            Deactivate();
        else
            Activate();
    }

    void Activate()
    {
        isOverpowered = true;

        // Force unlit override at runtime. Scene-serialized values can keep old false values
        // even after script defaults change, which causes black player rendering on OP layer.
        forceUnlitCatMaterial = true;
        
        // 1. Store Original Stats
        StoreOriginalStats();

        // 2. Apply Overpower Stats
        ApplyOverpowerStats();

        // 3. Unlock All Skills
        UnlockAllSkills(true);

        // 4. Trigger Visuals (Expand)
        StartCoroutine(AnimateTransition(true));

        // 5. Play Audio (via Music Manager)
        if (MusicManager.instance != null && opMusicClip != null)
        {
             MusicManager.instance.PlayOverrideMusic(opMusicClip);
        }
        
        // 6. Override Health Bar Color
        HealthBarUI healthUI = FindObjectOfType<HealthBarUI>();
        if (healthUI != null)
            healthUI.SetOverrideColor(opHealthBarColor);
            
        // 7. Enable Ghost Trails
        if (ghostTrailMovement != null) ghostTrailMovement.enabled = true;
        if (ghostTrailAttack != null) ghostTrailAttack.enabled = true;

        // 10. Overlay camera — renders the cat in full colour above the greyscale world
        CreatePlayerColorCamera();
        
        // 8. Spawn Status Text
        DamagePopup.Create(transform.position + Vector3.up, "Overpowered!", Color.yellow);
        
        // 9. Create Vignette
        CreateVignette();

        Debug.Log("⚡ OVERPOWER MODE ACTIVATED! (Health draining...)");
    }

    public void ForceDeactivate()
    {
        if (isOverpowered) Deactivate();
    }

    void Deactivate()
    {
        isOverpowered = false;

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
            isTransitioning = false;
        }

        // 1. Restore Stats
        RestoreStats();

        // 2. Restore Skill States
        RestoreSkillStates();

        // 3. Trigger Visuals (Shrink)
        transitionCoroutine = StartCoroutine(AnimateTransition(false));

        // 4. Stop Audio (Resume background)
        if (MusicManager.instance != null)
        {
             MusicManager.instance.StopOverrideMusic();
        }
        
        // 5. Clear Health Bar Color
        HealthBarUI healthUI = FindObjectOfType<HealthBarUI>();
        if (healthUI != null)
            healthUI.ClearOverrideColor();
            
        // 6. Disable Ghost Trails
        if (ghostTrailMovement != null) ghostTrailMovement.enabled = false;
        if (ghostTrailAttack != null) ghostTrailAttack.enabled = false;

        // Remove player colour camera
        RemovePlayerColorCamera();

        // Re-sync active form and animator references after OP teardown.
        // This prevents stale animator/sprite refs when exiting while switching/forms are mid-transition.
        RefreshPlayerAnimationState();
        
        // 7. Destroy Vignette
        if (vignetteObj != null) Destroy(vignetteObj);

        Debug.Log("💤 Overpower Mode Deactivated.");
    }

    void RefreshPlayerAnimationState()
    {
        if (player == null) return;

        if (player.movementCatPrefab != null)
            player.movementCatPrefab.SetActive(!player.isAttackMode);
        if (player.attackCatPrefab != null)
            player.attackCatPrefab.SetActive(player.isAttackMode);

        player.SyncFormReferences();

        Animator moveAnim = player.movementCatPrefab != null ? player.movementCatPrefab.GetComponent<Animator>() : null;
        Animator atkAnim = player.attackCatPrefab != null ? player.attackCatPrefab.GetComponent<Animator>() : null;

        if (moveAnim != null)
        {
            moveAnim.Rebind();
            moveAnim.Update(0f);
        }

        if (atkAnim != null)
        {
            atkAnim.Rebind();
            atkAnim.Update(0f);
        }
    }

    void StoreOriginalStats()
    {
        // HP is NOT stored because it drains and isn't restored
        
        originalMoveSpeedMovement = player.moveSpeed_Movement;
        originalJumpForceMovement = player.jumpForce_Movement;

        originalMeleeDamage = player.meleeDamage;
        originalMeleeComboDamage = player.meleeComboDamage;
        originalRangedDamage = player.rangedDamage;

        // Store Flags
        storedDash = player.dashUnlocked;
        storedPowerShot = player.powerShotUnlocked;
        storedWallSlide = player.wallSlideUnlocked;
        storedDoubleJump = player.doubleJumpUnlocked;
        storedMelee = player.meleeAttackUnlocked;
        storedCombo = player.meleeComboUnlocked;
    }

    void ApplyOverpowerStats()
    {
        // NO HP MODIFICATION - Health Drain handled in Update
        
        // Movement Speed Buff
        player.moveSpeed_Movement *= moveSpeedMultiplier;
        player.jumpForce_Movement *= jumpForceMultiplier;

        // Apply immediately if in movement form
        if (player.moveSpeed == originalMoveSpeedMovement) 
            player.moveSpeed = player.moveSpeed_Movement;
            
        // Damage Buff
        player.meleeDamage *= attackDamageMultiplier;
        player.meleeComboDamage *= attackDamageMultiplier;
        player.rangedDamage *= rangedDamageMultiplier;
    }

    void UnlockAllSkills(bool state)
    {
        player.dashUnlocked = state;
        player.powerShotUnlocked = state;
        player.wallSlideUnlocked = state;
        player.doubleJumpUnlocked = state;
        player.meleeAttackUnlocked = state;
        player.meleeComboUnlocked = state;
    }

    void RestoreStats()
    {
        // NO HP RESTORE - Health spent is gone
        
        player.moveSpeed_Movement = originalMoveSpeedMovement;
        player.jumpForce_Movement = originalJumpForceMovement;

        // Reset current active speed if needed
        if (player.moveSpeed > originalMoveSpeedMovement)
            player.moveSpeed = player.moveSpeed_Movement;

        player.meleeDamage = originalMeleeDamage;
        player.meleeComboDamage = originalMeleeComboDamage;
        player.rangedDamage = originalRangedDamage;
    }

    void RestoreSkillStates()
    {
        player.dashUnlocked = storedDash;
        player.powerShotUnlocked = storedPowerShot;
        player.wallSlideUnlocked = storedWallSlide;
        player.doubleJumpUnlocked = storedDoubleJump;
        player.meleeAttackUnlocked = storedMelee;
        player.meleeComboUnlocked = storedCombo;
    }

    IEnumerator AnimateTransition(bool activating)
    {
        isTransitioning = true;
        
        // Spawn Volume/Circle if needed
        if (currentCircle == null && circleVisualPrefab != null)
        {
            currentCircle = Instantiate(circleVisualPrefab, transform.position, Quaternion.identity, transform);
            currentCircle.transform.localScale = Vector3.zero;
        }

        if (currentCircle != null) currentCircle.SetActive(true);

        float t = 0f;
        float startSat = activating ? 0f : -100f;
        float endSat = activating ? -100f : 0f;
        
        Vector3 startScale = activating ? Vector3.zero : Vector3.one * maxScale;
        Vector3 endScale = activating ? Vector3.one * maxScale : Vector3.zero;

        while (t < transitionDuration)
        {
            t += Time.deltaTime;
            float p = t / transitionDuration;

            // 1. Animate Saturation
            if (colorAdjustments != null)
                colorAdjustments.saturation.value = Mathf.Lerp(startSat, endSat, p);

            // 2. Animate Circle Scale
            if (currentCircle != null)
                currentCircle.transform.localScale = Vector3.Lerp(startScale, endScale, p);

            yield return null;
        }

        // Finalize
        if (colorAdjustments != null)
            colorAdjustments.saturation.value = endSat;
        if (!activating && currentCircle != null)
            currentCircle.SetActive(false);

        isTransitioning = false;
        transitionCoroutine = null;
    }

    // ===================================
    // VIGNETTE UI (Red Gradient)
    // ===================================
    // ===================================
    // VIGNETTE UI (Red Gradient)
    // ===================================
    private GameObject vignetteObj;
    private RawImage vignetteImage;
    private Color vignetteColor; // Stores the #4A0808 color

    void CreateVignette()
    {
        if (vignetteObj != null) return;

        // Parse Color #4A0808
        ColorUtility.TryParseHtmlString("#4A0808", out vignetteColor);

        // 1. Create Canvas (Overlay to bypass Volume)
        vignetteObj = new GameObject("OverpowerVignetteCanvas");
        Canvas canvas = vignetteObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // On top of everything

        // 2. Create RawImage
        GameObject imageObj = new GameObject("RedVignette");
        imageObj.transform.SetParent(vignetteObj.transform);
        imageObj.AddComponent<CanvasRenderer>();
        
        vignetteImage = imageObj.AddComponent<RawImage>();
        vignetteImage.raycastTarget = false;
        
        // Stretch to fill screen
        RectTransform rt = vignetteImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector3.one;
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        // 3. Generate Pixelated Gradient Texture (64x64 for pixel look)
        vignetteImage.texture = CreateVignetteTexture(64); 
        vignetteImage.color = new Color(vignetteColor.r, vignetteColor.g, vignetteColor.b, 0f);
    }

    void UpdateVignette()
    {
        if (vignetteImage == null) return;

        float hpPercent = (float)player.currentHP / player.maxHP;
        
        // Lower HP = Higher Opacity
        float targetAlpha = (1f - hpPercent); 
        
        // Optional Pulse for low health
        if (hpPercent < 0.3f)
        {
            targetAlpha += Mathf.Sin(Time.time * 10f) * 0.1f;
        }

        Color c = vignetteColor;
        c.a = Mathf.Clamp01(targetAlpha);
        vignetteImage.color = c;
    }

    // ===================================
    // PLAYER COLOUR CAMERA
    // Moves the cat sprites to layer 29 at
    // runtime (no project setup needed) then
    // adds an overlay camera that renders only
    // layer 29 WITHOUT post-processing, so the
    // cat stays in full colour while the world
    // is desaturated grey.
    // ===================================
    const int OP_CAT_LAYER = 29; // high layer number, almost certainly unused
    private Material unlitMaterial;
    private Dictionary<SpriteRenderer, Material> originalMaterials = new Dictionary<SpriteRenderer, Material>();
    private Dictionary<Transform, int> originalLayers = new Dictionary<Transform, int>();

    void SetCatLayer(int layer)
    {
        if (unlitMaterial == null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlitShader == null)
                unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null)
                unlitMaterial = new Material(unlitShader);
        }

        bool movingToOpLayer = (layer == OP_CAT_LAYER);
        if (movingToOpLayer)
            originalLayers.Clear();

        SetLayerRecursive(player.movementCatPrefab, layer, movingToOpLayer);
        SetLayerRecursive(player.attackCatPrefab,   layer, movingToOpLayer);
    }

    void SetLayerRecursive(GameObject obj, int layer, bool movingToOpLayer)
    {
        if (obj == null) return;

        if (movingToOpLayer)
        {
            if (!originalLayers.ContainsKey(obj.transform))
                originalLayers[obj.transform] = obj.layer;
            obj.layer = layer;
        }
        else
        {
            if (originalLayers.TryGetValue(obj.transform, out int originalLayer))
                obj.layer = originalLayer;
        }
        
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        if (sr != null && forceUnlitCatMaterial)
        {
            if (layer == OP_CAT_LAYER)
            {
                if (!originalMaterials.ContainsKey(sr))
                    originalMaterials[sr] = sr.material;
                sr.material = unlitMaterial;
            }
            else
            {
                if (originalMaterials.ContainsKey(sr))
                    sr.material = originalMaterials[sr];
            }
        }

        foreach (Transform child in obj.transform)
            SetLayerRecursive(child.gameObject, layer, movingToOpLayer);
    }

    void CreatePlayerColorCamera()
    {
        if (Camera.main == null) return;

        if (playerColorCam != null)
            RemovePlayerColorCamera();

        // Move cat sprites to dedicated layer so the overlay camera can pick them up
        SetCatLayer(OP_CAT_LAYER);

        GameObject camObj = new GameObject("PlayerColorCamera");
        camObj.transform.SetParent(Camera.main.transform);
        camObj.transform.localPosition = Vector3.zero;
        camObj.transform.localRotation = Quaternion.identity;

        playerColorCam = camObj.AddComponent<Camera>();
        playerColorCam.clearFlags       = CameraClearFlags.Depth;
        playerColorCam.cullingMask      = 1 << OP_CAT_LAYER;
        playerColorCam.orthographic     = true;
        playerColorCam.orthographicSize = Camera.main.orthographicSize;
        playerColorCam.nearClipPlane    = Camera.main.nearClipPlane;
        playerColorCam.farClipPlane     = Camera.main.farClipPlane;
        playerColorCam.depth            = Camera.main.depth + 1;

        var camData = playerColorCam.GetUniversalAdditionalCameraData();
        camData.renderType           = CameraRenderType.Overlay;
        camData.renderPostProcessing = false;

        Camera.main.GetUniversalAdditionalCameraData().cameraStack.Add(playerColorCam);
    }

    void RemovePlayerColorCamera()
    {
        // Always restore cat sprites/materials/layers even if camera was already destroyed/null.
        SetCatLayer(0);

        if (playerColorCam == null) return;

        if (Camera.main != null)
            Camera.main.GetUniversalAdditionalCameraData().cameraStack.Remove(playerColorCam);
        Destroy(playerColorCam.gameObject);
        playerColorCam = null;
    }

    Texture2D CreateVignetteTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Point; // Pixelated Look
        
        Color[] colors = new Color[size * size];
        Vector2 center = new Vector2(size/2f, size/2f);
        float maxDist = size / 1.5f; // Adjust for corner coverage

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float t = Mathf.Clamp01(dist / maxDist);
                
                // Logic: Start red screen after 50%
                // Remap t from [0.5, 1.0] to [0, 1]
                // If t < 0.5, it remains 0 (transparent)
                
                float alpha = 0f;
                if (t > 0.5f)
                {
                    float remappedT = (t - 0.5f) * 2f; // 0.5->0, 1.0->1
                    alpha = remappedT; // Linear ramp or use Pow for curve
                }

                colors[y * size + x] = new Color(1f, 1f, 1f, alpha); // White texture, colored by RawImage
            }
        }
        
        tex.SetPixels(colors);
        tex.Apply();
        return tex;
    }
}
