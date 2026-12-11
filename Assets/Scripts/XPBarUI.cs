using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI bar showing XP progress toward next skill point.
/// Subscribes to ExperienceManager events.
/// </summary>
public class XPBarUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Image fillBar;                    // Assign a UI Image with Image Type = Filled
    public TextMeshProUGUI xpText;           // Optional: "15/20 XP"
    public TextMeshProUGUI levelUpText;      // Optional: shows "+1 Skill Point!" briefly
    
    [Header("Animation")]
    public float fillSpeed = 5f;             // How fast bar fills (lerp speed)
    public float levelUpDisplayTime = 1.5f;
    
    private float targetFill = 0f;
    private float displayFill = 0f;
    
    void Start()
    {
        // Subscribe to XP events
        if (ExperienceManager.Instance != null)
        {
            ExperienceManager.Instance.OnXPChanged += OnXPChanged;
            ExperienceManager.Instance.OnLevelUp += OnLevelUp;
            
            // Initialize with current values
            UpdateDisplay(ExperienceManager.Instance.currentXP, ExperienceManager.Instance.xpPerLevel);
        }
        else
        {
            // Fallback if Manager isn't ready yet or missing
            UpdateDisplay(0, 20);
        }
        
        if (levelUpText != null)
            levelUpText.gameObject.SetActive(false);
    }
    
    void OnDestroy()
    {
        // Unsubscribe
        if (ExperienceManager.Instance != null)
        {
            ExperienceManager.Instance.OnXPChanged -= OnXPChanged;
            ExperienceManager.Instance.OnLevelUp -= OnLevelUp;
        }
    }
    
    void Update()
    {
        // Smooth fill animation
        displayFill = Mathf.Lerp(displayFill, targetFill, fillSpeed * Time.deltaTime);
        
        if (fillBar != null)
            fillBar.fillAmount = displayFill;
    }
    
    void OnXPChanged(int currentXP, int xpPerLevel)
    {
        UpdateDisplay(currentXP, xpPerLevel);
    }
    
    void UpdateDisplay(int currentXP, int xpPerLevel)
    {
        targetFill = (float)currentXP / xpPerLevel;
        
        if (xpText != null)
            xpText.text = $"{currentXP}/{xpPerLevel}";
    }
    
    [Header("Level Up Visuals")]
    public GameObject coinPrefab;        // Assign UI Prefab with Image (Coin)
    public Transform effectSpawnPoint;   // Where to spawn them (usually center of bar)
    public TMP_FontAsset skillEarnedFont; // Font for the "Skill Earned!" popup

    void OnLevelUp(int skillPoints)
    {
        // Flash level up message (Legacy text, keep if you want both)
        if (levelUpText != null)
        {
            levelUpText.text = $"+{skillPoints} Skill Point!";
            levelUpText.gameObject.SetActive(true);
            CancelInvoke(nameof(HideLevelUpText));
            Invoke(nameof(HideLevelUpText), levelUpDisplayTime);
        }
        
        // Reset fill to show new progress from 0
        displayFill = 0f;

        // --- SPAWN VISUALS ---
        SpawnLevelUpEffects(skillPoints);
    }
    
    void SpawnLevelUpEffects(int points)
    {
        Vector3 spawnPos = effectSpawnPoint != null ? effectSpawnPoint.position : transform.position;

        // 1. Spawn Coin (Bounce)
        if (coinPrefab != null)
        {
            GameObject coin = Instantiate(coinPrefab, spawnPos, Quaternion.identity, transform.parent); // Spawn on parent canvas
            
            // Add effect if missing
            if (coin.GetComponent<UIFloatingEffect>() == null)
            {
                var effect = coin.AddComponent<UIFloatingEffect>();
                effect.Setup(Vector2.up, 150f, 1.5f);
            }
        }

        // 2. Spawn Text ("Skill Earned!") - Generated from Code (Like DamagePopup)
        GameObject txtObj = new GameObject("SkillText_Generated");
        txtObj.transform.SetParent(transform.parent, false);
        // Start slightly offset to avoid overlap with coin
        txtObj.transform.position = spawnPos + Vector3.right * 50f + Vector3.up * 40f; 

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        
        if (skillEarnedFont != null) tmp.font = skillEarnedFont;
        tmp.fontStyle = FontStyles.Normal; // Ensure it's not underlined
        
        tmp.text = "Skill Earned!";
        tmp.fontSize = 36;
        tmp.color = Color.yellow; // Match Overpowered Text Color
        tmp.alignment = TextAlignmentOptions.Center;
        
        // Add Floating Effect
        var txtEffect = txtObj.AddComponent<UIFloatingEffect>();
        txtEffect.Setup(Vector2.up, 80f, 2.0f); // Float up slowly
    }

    void HideLevelUpText()
    {
        if (levelUpText != null)
            levelUpText.gameObject.SetActive(false);
    }
}
