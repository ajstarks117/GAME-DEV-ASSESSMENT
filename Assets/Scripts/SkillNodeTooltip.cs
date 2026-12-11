using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Handles tooltip display on hover
/// Attach this to each diamond node (done automatically by builder)
/// </summary>
public class SkillNodeTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string description;
    public int cost = 1; // Skill point cost
    
    private GameObject tooltipObj;
    private TextMeshProUGUI tooltipDescText;
    private TextMeshProUGUI tooltipNameText;
    private RectTransform tooltipRect;
    private CanvasGroup tooltipCanvasGroup;
    private Coroutine fadeCoroutine;
    private Image tooltipSkillIcon;

    void Start()
    {
        // AUTO-ASSIGN DESCRIPTION BASED ON BUTTON SKILL
        // This ensures descriptions are always correct and centralized here.
        SkillNodeButton button = GetComponent<SkillNodeButton>();
        if (button != null)
        {
            description = GetBetterDescription(button.skill);
        }

        // Find the tooltip in the canvas
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            Transform tooltipTransform = canvas.transform.Find("Tooltip");
            if (tooltipTransform != null)
            {
                tooltipObj = tooltipTransform.gameObject;
                tooltipRect = tooltipObj.GetComponent<RectTransform>();
                
                // Find specific text elements based on new hierarchy
                Transform descTransform = tooltipTransform.Find("SkillDescription/text") ?? tooltipTransform.Find("SkillDescription");
                if (descTransform != null) tooltipDescText = descTransform.GetComponent<TextMeshProUGUI>() ?? descTransform.GetComponentInChildren<TextMeshProUGUI>();

                Transform nameTransform = tooltipTransform.Find("SkillName/text") ?? tooltipTransform.Find("SkillName");
                if (nameTransform != null) tooltipNameText = nameTransform.GetComponent<TextMeshProUGUI>() ?? nameTransform.GetComponentInChildren<TextMeshProUGUI>();
                
                // Get or add CanvasGroup for fade animation
                tooltipCanvasGroup = tooltipObj.GetComponent<CanvasGroup>();
                if (tooltipCanvasGroup == null)
                {
                    tooltipCanvasGroup = tooltipObj.AddComponent<CanvasGroup>();
                }
                
                // Make sure CanvasGroup doesn't block raycasts
                tooltipCanvasGroup.interactable = false;
                tooltipCanvasGroup.blocksRaycasts = false;
                tooltipCanvasGroup.alpha = 0f; // Start invisible
                
                // Look for a specific image named "SkillIcon" to show the hovered icon
                Transform skillIconTransform = tooltipTransform.Find("SkillIcon/image") ?? tooltipTransform.Find("Skilllcon/image") ?? tooltipTransform.Find("SkillIcon") ?? tooltipTransform.Find("Skilllcon");
                if (skillIconTransform != null)
                {
                    tooltipSkillIcon = skillIconTransform.GetComponent<Image>() ?? skillIconTransform.GetComponentInChildren<Image>();
                }

                if (tooltipDescText != null)
                {
                    Debug.Log($"✅ Found tooltip elements for {gameObject.name}");
                }
                else
                {
                    Debug.LogError($"❌ Tooltip found but no text component on SkillDescription/text! Check Tooltip GameObject.");
                }
            }
            else
            {
                Debug.LogError("❌ Tooltip GameObject not found in canvas!");
            }
        }
    }

    string GetBetterDescription(Skill s)
    {
        switch (s)
        {
            case Skill.Dash:          return "Press Shift to dash forward, evading attacks and closing distance fast.";
            case Skill.WallSlide:     return "Cling to walls and slide down slowly. Jump off to reach new heights.";
            case Skill.MeleeI:        return "Close-range claw attack. Effective against all enemies at point-blank range.";
            case Skill.Parry:         return "Time your block perfectly to deflect an attack and stagger the enemy.";
            case Skill.MeleeCombo:    return "A follow-up strike chained from your first melee hit for extra damage.";
            case Skill.Overpowered:   return "Temporarily enter an empowered state — all attacks deal massive damage.";
            case Skill.ProjectileI:   return "Equips a slingshot for ranged attacks. Unlock an element to load it with elemental projectiles.";
            case Skill.ProjectileII:  return "Projectiles travel further and deal increased base damage.";
            case Skill.ProjectileIII: return "Fires an additional projectile and gains slight homing behaviour.";
            case Skill.ElementIce:    return "Projectiles slow and freeze enemies on hit.";
            case Skill.ElementFire:   return "Projectiles ignite enemies, dealing damage over time.";
            case Skill.ElementWind:   return "Projectiles knock enemies back with a gust of force.";
            case Skill.ElementLight:  return "Projectiles chain lightning between nearby enemies.";
            case Skill.MeleeII:       return "Adds a third strike to your melee chain. Each hit deals significantly more damage than the previous.";
            case Skill.StonePillar:   return "Summon a stone pillar that launches enemies into the air.";
            case Skill.DoubleJump:    return "Jump again in mid-air to reach higher platforms and escape danger.";
            case Skill.HPTier1:       return "Permanently gain +20 Max HP (one extra heart segment).";
            case Skill.HPTier2:       return "Permanently gain another +20 Max HP (one more heart segment).";
            // Legacy
            case Skill.PowerShot:        return "Hold Attack to charge a powerful energy blast that pierces enemies.";
            case Skill.MeleeAttack:      return "Close-range claw attack. Effective against shielded enemies.";
            case Skill.EnergyShield:     return "Creates a temporary shield that absorbs one hit.";
            case Skill.SwiftStrike:      return "Increases movement speed after landing a melee hit.";
            case Skill.CosmicBurst:      return "Release a shockwave when your shield breaks.";
            case Skill.PhaseShift:       return "Dash through enemies without taking collision damage.";
            case Skill.PrecisionAim:     return "Projectiles deal increased damage to weak points.";
            case Skill.TwinStrike:       return "Chance to fire two projectiles at once.";
            case Skill.IncreaseMaxHP:    return "Permanently gain +20 HP (One extra Heart).";
            case Skill.IncreaseHealSlot: return "Carry an additional healing potion.";
            case Skill.IncreaseShieldSlot: return "Shield recharges faster.";
            default: return "A powerful cosmic ability.";
        }
    }

    string GetSkillName(Skill s)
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
            case Skill.IncreaseHealSlot:   return "Heal Potion +";
            case Skill.IncreaseShieldSlot: return "Shield +";
            default: return s.ToString();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltipObj == null) return;
        
        Debug.Log($"🖱️ Hovering over skill: {gameObject.name}");
        
        RectTransform nodeRect = GetComponent<RectTransform>();
        SkillNodeButton btn = GetComponent<SkillNodeButton>();
        
        // Transfer the hover icon to the tooltip
        if (tooltipSkillIcon != null)
        {
            Sprite iconSprite = null;
            
            // First try to get it from the SkillNodeButton's radial icon
            if (btn != null && btn.radialIcon != null)
            {
                iconSprite = btn.radialIcon.sprite;
            }
            
            // If that didn't work, try to find a child explicitly named "Icon"
            if (iconSprite == null)
            {
                Transform iconTransform = transform.Find("Icon");
                if (iconTransform != null)
                {
                    Image iconImg = iconTransform.GetComponent<Image>();
                    if (iconImg != null)
                    {
                        iconSprite = iconImg.sprite;
                    }
                }
            }

            if (iconSprite != null)
            {
                tooltipSkillIcon.sprite = iconSprite;
                tooltipSkillIcon.color = Color.white; 
                tooltipSkillIcon.gameObject.SetActive(true); // Ensure it's active
            }
            else
            {
                tooltipSkillIcon.gameObject.SetActive(false); // Hide if no icon found
            }
        }
        
        // Format tooltip with description and cost
        string formattedText = $"{description}\n\n<color=#FFD700>Cost: {cost}</color>";
        
        // Update Description Text
        if (tooltipDescText != null)
        {
            tooltipDescText.fontStyle = FontStyles.Normal; // Ensure it's not underlined
            tooltipDescText.text = formattedText;
        }

        // Update Skill Name Text
        if (tooltipNameText != null && btn != null)
        {
            tooltipNameText.text = GetSkillName(btn.skill);
        }
        
        // Stop any existing fade animation
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        // Start fade-in animation
        tooltipObj.SetActive(true);
        fadeCoroutine = StartCoroutine(FadeIn());
        
        Debug.Log($"✅ Tooltip shown with fade-in: '{description}'");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltipObj == null) return;
        
        // Don't stop coroutine - let it finish naturally
        // Just hide the tooltip immediately
        tooltipCanvasGroup.alpha = 0f;
        tooltipObj.SetActive(false);
        Debug.Log($"👋 Stopped hovering over: {gameObject.name}");
    }
    
    IEnumerator FadeIn()
    {
        if (tooltipCanvasGroup == null)
        {
            Debug.LogError("❌ CanvasGroup is null! Can't fade.");
            yield break;
        }
        
        float duration = 0.15f; // Faster fade
        float elapsed = 0f;
        
        tooltipCanvasGroup.alpha = 0f;
        Debug.Log("🎬 Starting fade-in animation...");
        
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // Use unscaled time
            tooltipCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }
        
        tooltipCanvasGroup.alpha = 1f;
        Debug.Log($"✅ Fade-in complete! Alpha: {tooltipCanvasGroup.alpha}");
    }
}
