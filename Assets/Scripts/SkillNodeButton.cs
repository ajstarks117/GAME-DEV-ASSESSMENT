using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles skill node button clicks - connects to SkillTreeManager
/// Attach this to each diamond node (done automatically by builder)
/// </summary>
public class SkillNodeButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    public Skill skill;
    
    [Header("Visual References")]
    private Image nodeImage;
    private Outline nodeOutline;
    private TextMeshProUGUI iconText;
    private TextMeshProUGUI nameText;
    
    [Header("Hold to Unlock")]
    public Image radialIcon; // Drag the radial icon here!
    public GameObject unlockedGlowVFX; // Assign a Glow/Particle object here!
    private bool isHolding = false;
    private float holdTimer = 0f;
    private const float HOLD_DURATION = 1.0f;

    // Hover state
    private bool isHovered = false;

    // Internal images
    private Image bgImage;
    private Image mainIconImg;
    
    [Header("Scaling")]
    private Vector3 originalScale;
    public float scalePunchAmount = 1.15f; // 15% bigger
    public float scaleSpeed = 10f;

    [Header("Colors")]
    public Color unlockedColor = new Color(0f, 1f, 1f, 1f);  // Cyan glow
    public Color availableColor = new Color(0.5f, 0.5f, 0.5f, 1f); // Gray
    public Color lockedColor = new Color(0.2f, 0.2f, 0.2f, 1f);   // Dark gray
    public Color hoverColor = new Color(0.4f, 0.4f, 0.4f, 1f); // Slightly lighter gray

    void Start()
    {
        // Store original scale
        originalScale = transform.localScale;

        // Get visual components
        nodeImage = GetComponent<Image>();
        nodeOutline = GetComponent<Outline>();
        iconText = GetComponentInChildren<TextMeshProUGUI>();

        Transform bgTr = transform.Find("NodeBackground");
        if (bgTr) bgImage = bgTr.GetComponent<Image>();
        else bgImage = nodeImage;

        Transform mainIconTr = transform.Find("Icon");
        if (mainIconTr) mainIconImg = mainIconTr.GetComponent<Image>();
        
        Debug.Log($"[SkillNodeButton] Initializing {skill}...");

        // If NOT assigned in Inspector, try to find it automatically
        if (radialIcon == null)
        {
            // Find the radial icon (Hierarchy: Node_Dash -> IconContainer -> IconContainerIcon)
            Transform iconContainer = transform.Find("IconContainer");
            if (iconContainer != null)
            {
                // Disable Raycast on Container to prevent blocking inputs
                Image containerImg = iconContainer.GetComponent<Image>();
                if (containerImg != null) containerImg.raycastTarget = false;

                Transform iconTr = iconContainer.Find("IconContainerIcon");
                if (iconTr != null)
                {
                    radialIcon = iconTr.GetComponent<Image>();
                }
            }
            
            if (radialIcon == null)
            {
                 // Fallback search
                 Transform iconTr = transform.Find("IconContainerIcon");
                 if (iconTr != null) radialIcon = iconTr.GetComponent<Image>();
            }
        }
        
        // SETUP: Regardless of how we found it (Inspector or Auto), set it up correctly
        if (radialIcon != null)
        {
            radialIcon.type = Image.Type.Filled;
            radialIcon.fillMethod = Image.FillMethod.Radial360;
            radialIcon.fillOrigin = (int)Image.Origin360.Top;
            
            // CRITICAL: Disable raycast on the icon so the button parent gets the clicks
            radialIcon.raycastTarget = false; 
            Debug.Log($"[SkillNodeButton] Radial Icon setup complete for {skill}");
        }
        else
        {
             Debug.LogWarning($"[SkillNodeButton] No radial icon assigned for skill '{skill}' — assign it in Inspector.");
        }
        
        // Find the name text label for this node
        // Check child first (Name as child of node), then sibling (Name as sibling in parent)
        Transform nameTransform = transform.Find("Name");
        if (nameTransform == null)
        {
            Transform parent = transform.parent;
            if (parent != null)
            {
                // Search for a sibling named "Name" or "Name_<skillname>"
                nameTransform = parent.Find("Name");
                if (nameTransform == null)
                {
                    // Try finding a name label that matches this node's name pattern
                    string nodeName = gameObject.name.Replace("Node_", "");
                    nameTransform = parent.Find("Name_" + nodeName);
                }
            }
        }
        if (nameTransform != null)
        {
            nameText = nameTransform.GetComponent<TextMeshProUGUI>();
        }

        // Update the name text to show the skill's display name
        if (nameText != null)
        {
            nameText.text = GetSkillDisplayName(skill);
        }
        
        // Refresh visual state on start
        RefreshVisual();
    }

    void Update()
    {
        // Scale Animation (Pop Effect)
        // Lerp towards target scale based on holding state
        Vector3 targetScale = isHolding ? originalScale * scalePunchAmount : originalScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * scaleSpeed);

        if (SkillTreeManager.Instance == null) return;
        
        bool isUnlocked = SkillTreeManager.Instance.IsUnlocked(skill);

        if (isUnlocked)
        {
            // Already unlocked - ensure icon is fully visible
            if (radialIcon != null) radialIcon.fillAmount = 1f;
            return;
        }

        // HOLD LOGIC
        if (isHolding)
        {
            holdTimer += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(holdTimer / HOLD_DURATION);
            if (radialIcon != null) radialIcon.fillAmount = progress;

            // Drive star convergence
            if (SkillTreeStarfield.Instance != null)
                SkillTreeStarfield.Instance.SetConverge(GetComponent<RectTransform>(), progress);

            // Lerp colors from Locked/Hovering to Unlocked dynamically while holding
            if (bgImage != null)
                bgImage.color = Color.Lerp(hoverColor, unlockedColor, progress);

            if (nodeImage != null && nodeImage != bgImage)
                nodeImage.color = Color.Lerp(hoverColor, unlockedColor, progress);

            if (mainIconImg != null)
                mainIconImg.color = Color.Lerp(new Color(0.5f, 0.5f, 0.5f, 0.7f), Color.white, progress);

            // Check Completion
            if (holdTimer >= HOLD_DURATION)
            {
                Debug.Log($"[SkillNodeButton] Hold Complete! Unlocking {skill}");
                TryUnlock();

                TutorialManager tutMgr = FindObjectOfType<TutorialManager>();
                if (tutMgr != null) tutMgr.OnSkillHoldCompleted(skill);

                isHolding = false;
                holdTimer = 0;
            }
        }
        else
        {
            // Stop convergence when not holding
            if (SkillTreeStarfield.Instance != null)
                SkillTreeStarfield.Instance.StopConverge();

            holdTimer = 0;
            if (radialIcon != null) radialIcon.fillAmount = 1f;

            // Revert colors back to locked/hover states dynamically since hold was cancelled
            if (bgImage != null)
                bgImage.color = isHovered ? hoverColor : lockedColor;

            if (nodeImage != null && nodeImage != bgImage)
                nodeImage.color = isHovered ? hoverColor : lockedColor;

            if (mainIconImg != null)
                mainIconImg.color = new Color(0.5f, 0.5f, 0.5f, 0.7f);
        }
    }

    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
    {
        Debug.Log($"[SkillNodeButton] Pointer DOWN on {skill}");
        
        if (SkillTreeManager.Instance.IsUnlocked(skill))
        {
            SkillTreeManager.Instance.ShowMessage("Already Unlocked");
            return;
        }

        isHolding = true;
        holdTimer = 0f;
        if (radialIcon != null) radialIcon.fillAmount = 0f; 
    }

    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
    {
        Debug.Log($"[SkillNodeButton] Pointer UP on {skill} (Held: {holdTimer:F2}s)");
        
        // If released early (Tap), we can show why it's locked or status
        // Check hold time using UNSCALED time logic (consistent with Update)
        
        isHolding = false;
        holdTimer = 0;
        
        if (radialIcon != null && !SkillTreeManager.Instance.IsUnlocked(skill))
        {
            radialIcon.fillAmount = 1f; 
        }

        RefreshVisual();
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        isHovered = true;
        RefreshVisual();
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        isHovered = false;

        // Cancel hold if dragging off the button
        if (isHolding)
        {
            Debug.Log($"[SkillNodeButton] Pointer EXIT on {skill} - Cancelling Hold");
            isHolding = false;
            holdTimer = 0;

            if (radialIcon != null && !SkillTreeManager.Instance.IsUnlocked(skill))
            {
                radialIcon.fillAmount = 1f;
            }
        }
        
        RefreshVisual();
    }

    void TryUnlock()
    {
        if (SkillTreeManager.Instance != null)
        {
            SkillTreeManager.Instance.OnSkillClicked(skill);

            // Burst stars outward from this node on successful unlock
            if (SkillTreeStarfield.Instance != null)
                SkillTreeStarfield.Instance.BurstFrom(GetComponent<RectTransform>());

            RefreshVisual();
        }
    }

    string GetSkillDisplayName(Skill s)
    {
        switch (s)
        {
            case Skill.Dash:           return "Dash";
            case Skill.WallSlide:      return "Wall Slide";
            case Skill.MeleeI:         return "Melee I";
            case Skill.Parry:          return "Parry";
            case Skill.MeleeCombo:     return "Melee Combo";
            case Skill.Overpowered:    return "Overpowered";
            case Skill.ProjectileI:    return "Projectile I";
            case Skill.ProjectileII:   return "Projectile II";
            case Skill.ProjectileIII:  return "Projectile III";
            case Skill.ElementLight:   return "Light";
            case Skill.ElementFire:    return "Fire";
            case Skill.ElementIce:     return "Ice";
            case Skill.ElementWind:    return "Wind";
            case Skill.MeleeII:        return "Melee II";
            case Skill.StonePillar:    return "Stone Pillar";
            case Skill.DoubleJump:     return "Double Jump";
            case Skill.HPTier1:        return "HP I";
            case Skill.HPTier2:        return "HP II";
            // Legacy
            case Skill.PowerShot:      return "Power Shot";
            case Skill.MeleeAttack:    return "Melee Attack";
            case Skill.EnergyShield:   return "Energy Shield";
            case Skill.SwiftStrike:    return "Swift Strike";
            case Skill.CosmicBurst:    return "Cosmic Burst";
            case Skill.PhaseShift:     return "Phase Shift";
            case Skill.PrecisionAim:   return "Precision Aim";
            case Skill.TwinStrike:     return "Twin Strike";
            case Skill.IncreaseMaxHP:  return "Max HP +";
            case Skill.IncreaseHealSlot:  return "Heal Potion +";
            case Skill.IncreaseShieldSlot: return "Shield +";
            default: return s.ToString();
        }
    }

    public void RefreshVisual()
    {
        if (SkillTreeManager.Instance == null) return;
        
        bool isUnlocked = SkillTreeManager.Instance.IsUnlocked(skill);
        
        if (bgImage != null)
        {
            bgImage.color = isUnlocked ? unlockedColor : (isHovered ? hoverColor : lockedColor);
        }

        if (nodeImage != null && nodeImage != bgImage)
        {
            nodeImage.color = isUnlocked ? unlockedColor : (isHovered ? hoverColor : lockedColor);
        }

        if (mainIconImg != null)
        {
            mainIconImg.color = isUnlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.7f);
        }

        // Update name text color
        if (nameText != null)
        {
            nameText.color = isUnlocked ? unlockedColor : Color.white;
        }

        if (isUnlocked)
        {
            // UNLOCKED: Show Glow VFX if assigned
            if (unlockedGlowVFX != null)
            {
                unlockedGlowVFX.SetActive(true);
                
                // Disable outline if using custom glow to avoid clash (or keep as subtle border?)
                // Let's rely entirely on the custom glow object
                if (nodeOutline != null) nodeOutline.enabled = false;
            }
            else
            {
                // Fallback: Add bright cyan outline if NO custom glow assigned
                if (nodeOutline == null)
                {
                    nodeOutline = gameObject.AddComponent<Outline>();
                }
                
                nodeOutline.enabled = true;
                nodeOutline.effectColor = new Color(0f, 2f, 2f, 1f); // HDR color
                nodeOutline.effectDistance = new Vector2(4, 4);
            }
            
            if (radialIcon) radialIcon.fillAmount = 1f; 
        }
        else
        {
            // LOCKED: Hide Glow VFX
            if (unlockedGlowVFX != null)
            {
                unlockedGlowVFX.SetActive(false);
            }
            
            // Disable outline
            if (nodeOutline != null)
            {
                nodeOutline.enabled = false;
            }
            
            if (radialIcon) radialIcon.fillAmount = 1f; // User requested: Locked = 100% Visible
        }
    }
}
