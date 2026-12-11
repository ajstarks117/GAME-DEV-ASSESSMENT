using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum Skill
{
    // ── DEFAULT UNLOCKED ──────────────────────────────────
    Dash,           // Wall Slide
    WallSlide,      // Dash
    MeleeI,         // Melee I  (was MeleeAttack)
    Parry,          // Parry
    MeleeCombo,     // Melee Combo
    Overpowered,    // Overpowered (OP Mode)

    // ── LOCKED: Projectile tiers ──────────────────────────
    ProjectileI,    // Projectile I   — enables shooting (blank until element unlocked)
    ProjectileII,   // Projectile II
    ProjectileIII,  // Projectile III

    // ── LOCKED: Elements ─────────────────────────────────
    ElementLight,   // Light (Lightning)
    ElementFire,    // Fire
    ElementIce,     // Ice
    ElementWind,    // Wind

    // ── LOCKED: Melee upgrades ────────────────────────────
    MeleeII,        // Melee II
    StonePillar,    // Stone Pillar

    // ── LOCKED: Mobility ─────────────────────────────────
    DoubleJump,     // Double Jump

    // ── LOCKED: HP ───────────────────────────────────────
    HPTier1,        // HP I
    HPTier2,        // HP II

    // ── LEGACY (kept for save-data compatibility) ─────────
    PowerShot,
    MeleeAttack,    // alias of MeleeI — do not use for new nodes
    EnergyShield,
    SwiftStrike,
    CosmicBurst,
    PhaseShift,
    PrecisionAim,
    TwinStrike,
    IncreaseMaxHP,
    IncreaseHealSlot,
    IncreaseShieldSlot
}

public class SkillTreeManager : MonoBehaviour
{
    public static SkillTreeManager Instance { get; private set; }
    private const string HoldHintMessage = "Press and Hold the skill to unlock it";

    [Header("UI")]
    public GameObject skillTreeCanvas;  // assign your SkillTreeCanvas
    public TextMeshProUGUI infoText;    // drag your info text here — shows points normally, swaps to messages temporarily

    [Header("Player")]
    public PlayerController player;       // assign player (or Find in Awake)

    [Header("State")]
    public int skillPoints = 0;
    public List<Skill> unlocked = new List<Skill>();

    [Header("Default Unlocks")]
    [Tooltip("Skills that are unlocked by default at the start of a new session. Check/uncheck in Inspector.")]
    public List<Skill> defaultUnlockedSkills = new List<Skill>
    {
        Skill.Dash, Skill.WallSlide, Skill.MeleeI, Skill.Parry, Skill.MeleeCombo, Skill.Overpowered, Skill.ProjectileI
    };

    [Header("Audio")]
    public AudioSource audioSource;
    [Range(0f, 2f)] public float sfxVolume = 1.0f;
    public AudioClip unlockSuccessClip;
    public AudioClip unlockFailClip; // Plays when not enough points or locked

    [Header("Debug / Testing")]
    public int startingSkillPoints = 20; // Set this in Inspector to start with points!
    private PauseMenuManager pauseMenuManager;

    public void Reset()
    {
        skillPoints = 0;
        unlocked.Clear();
        PlayerProgress.ResetProgress();

        // Re-apply Inspector defaults so they survive the reset
        foreach (Skill s in defaultUnlockedSkills)
        {
            if (!unlocked.Contains(s))
                unlocked.Add(s);
        }
        SyncDefaultsToPlayerProgress();

        Debug.Log($"[SkillTree] Progress reset! Defaults re-applied: {unlocked.Count} skills");
    }
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        if (player == null)
            player = FindObjectOfType<PlayerController>();

        skillPoints = PlayerProgress.skillPoints;

        LoadSkillsFromPersistence();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Debug.Log($"[SkillTree] Loaded Persistence in Awake | Points: {skillPoints}");
    }

    void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        // Re-find scene-specific references
        player = FindObjectOfType<PlayerController>();
        LoadSkillsFromPersistence();
        RefreshAllNodes();
        EnsureHoldHintText();
        UpdatePointsUI();
    }

    void Start()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        if (startingSkillPoints > 0)
        {
            skillPoints = startingSkillPoints;
            PlayerProgress.skillPoints = skillPoints;
            Debug.Log($"[SkillTree] DEBUG: Applied starting points: {startingSkillPoints}");
        }

        EnsureHoldHintText();
        RefreshAllNodes();
        UpdatePointsUI();
    }

    void EnsureHoldHintText()
    {
        if (skillTreeCanvas == null)
            return;

        TextMeshProUGUI[] texts = skillTreeCanvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var tmp in texts)
        {
            if (tmp != null && tmp.text == HoldHintMessage)
                return;
        }

        GameObject holdHint = new GameObject("HoldHint", typeof(RectTransform));
        holdHint.transform.SetParent(skillTreeCanvas.transform, false);

        RectTransform holdHintRect = holdHint.GetComponent<RectTransform>();
        holdHintRect.anchorMin = new Vector2(0.5f, 1f);
        holdHintRect.anchorMax = new Vector2(0.5f, 1f);
        holdHintRect.anchoredPosition = new Vector2(0, -210);
        holdHintRect.sizeDelta = new Vector2(900, 50);

        TextMeshProUGUI holdHintText = holdHint.AddComponent<TextMeshProUGUI>();
        holdHintText.text = HoldHintMessage;
        holdHintText.fontSize = 28;
        holdHintText.alignment = TextAlignmentOptions.Center;
        holdHintText.color = new Color(0.85f, 0.9f, 1f, 0.95f);
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, sfxVolume);
        }
    }

    void LoadSkillsFromPersistence()
    {
        unlocked.Clear();

        // Apply Inspector-configured defaults — these are always unlocked at session start.
        // To change which skills start unlocked, edit the "Default Unlocked Skills" list in Inspector.
        foreach (Skill s in defaultUnlockedSkills)
        {
            if (!unlocked.Contains(s))
                unlocked.Add(s);
        }

        // Force ProjectileI unlocked regardless of Inspector list — it is the baseline
        // ranged ability the rest of the game assumes is available.
        if (!unlocked.Contains(Skill.ProjectileI))
            unlocked.Add(Skill.ProjectileI);
        PlayerProgress.projectileIUnlocked = true;
        // Sync defaults into PlayerProgress flags so the rest of the game sees them
        SyncDefaultsToPlayerProgress();

        // Locked skills — only added if earned in a previous scene this session
        if (PlayerProgress.projectileIUnlocked)   unlocked.Add(Skill.ProjectileI);
        if (PlayerProgress.projectileIIUnlocked)  unlocked.Add(Skill.ProjectileII);
        if (PlayerProgress.projectileIIIUnlocked) unlocked.Add(Skill.ProjectileIII);
        if (PlayerProgress.elementLightUnlocked)  unlocked.Add(Skill.ElementLight);
        if (PlayerProgress.elementFireUnlocked)   unlocked.Add(Skill.ElementFire);
        if (PlayerProgress.elementIceUnlocked)    unlocked.Add(Skill.ElementIce);
        if (PlayerProgress.elementWindUnlocked)   unlocked.Add(Skill.ElementWind);
        if (PlayerProgress.meleeIIUnlocked)       unlocked.Add(Skill.MeleeII);
        if (PlayerProgress.stonePillarUnlocked)   unlocked.Add(Skill.StonePillar);
        if (PlayerProgress.doubleJumpUnlocked)    unlocked.Add(Skill.DoubleJump);
        if (PlayerProgress.hpTier1Unlocked)       unlocked.Add(Skill.HPTier1);
        if (PlayerProgress.hpTier2Unlocked)       unlocked.Add(Skill.HPTier2);
    }

    void SyncDefaultsToPlayerProgress()
    {
        // Push each default-unlocked skill into PlayerProgress so PlayerController etc. see it immediately
        foreach (Skill s in defaultUnlockedSkills)
        {
            switch (s)
            {
                case Skill.Dash:        PlayerProgress.dashUnlocked        = true; break;
                case Skill.WallSlide:   PlayerProgress.wallSlideUnlocked   = true; break;
                case Skill.MeleeI:      PlayerProgress.meleeIUnlocked      = true; break;
                case Skill.Parry:       PlayerProgress.parryUnlocked       = true; break;
                case Skill.MeleeCombo:  PlayerProgress.meleeComboUnlocked  = true; break;
                case Skill.Overpowered: PlayerProgress.overpoweredUnlocked = true; break;
                case Skill.ProjectileI: PlayerProgress.projectileIUnlocked = true; break;
                case Skill.DoubleJump:  PlayerProgress.doubleJumpUnlocked  = true; break;
                case Skill.HPTier1:     PlayerProgress.hpTier1Unlocked     = true; break;
                case Skill.HPTier2:     PlayerProgress.hpTier2Unlocked     = true; break;
                case Skill.ElementIce:  PlayerProgress.elementIceUnlocked  = true; break;
                case Skill.ElementFire: PlayerProgress.elementFireUnlocked = true; break;
                case Skill.ElementWind: PlayerProgress.elementWindUnlocked = true; break;
                case Skill.ElementLight:PlayerProgress.elementLightUnlocked= true; break;
                case Skill.MeleeII:     PlayerProgress.meleeIIUnlocked     = true; break;
                case Skill.StonePillar: PlayerProgress.stonePillarUnlocked = true; break;
            }
        }
    }

    // ── Blank-shot helpers ────────────────────────────────────────────────────
    /// <summary>Player can fire projectiles (ProjectileI is unlocked)</summary>
    public bool CanShoot() => IsUnlocked(Skill.ProjectileI);

    /// <summary>True if at least one element is unlocked — false = blank shot (animation only, no spawn)</summary>
    public bool HasElement() =>
        IsUnlocked(Skill.ElementLight) ||
        IsUnlocked(Skill.ElementFire)  ||
        IsUnlocked(Skill.ElementIce)   ||
        IsUnlocked(Skill.ElementWind);

    /// <summary>Returns the first unlocked element, or null if none</summary>
    public Skill? GetActiveElement()
    {
        if (IsUnlocked(Skill.ElementIce))   return Skill.ElementIce;
        if (IsUnlocked(Skill.ElementFire))  return Skill.ElementFire;
        if (IsUnlocked(Skill.ElementWind))  return Skill.ElementWind;
        if (IsUnlocked(Skill.ElementLight)) return Skill.ElementLight;
        return null;
    }

    public void GivePoints(int amount)
    {
        skillPoints += amount;
        PlayerProgress.skillPoints = skillPoints; // Save state
        Debug.Log($"[SkillTree] Given {amount} points. Total = {skillPoints}");
        UpdatePointsUI();
    }

    public void UpdatePointsUI()
    {
        if (infoText != null)
            infoText.text = $"Skill Points\n{skillPoints}";
    }

    public void RefreshAllNodes()
    {
        SkillNodeButton[] allNodes = FindObjectsOfType<SkillNodeButton>(true);
        foreach (var node in allNodes)
        {
            node.RefreshVisual();
        }
        Debug.Log($"[SkillTree] Refreshed {allNodes.Length} skill nodes");
    }

    public bool IsUnlocked(Skill s)
    {
        return unlocked.Contains(s);
    }

    // Called by SkillButton (UI)
    public void OnSkillClicked(Skill s)
    {
        // Already unlocked -> show message
        if (IsUnlocked(s))
        {
            ShowMessage("Already unlocked");
            PlaySound(unlockFailClip); // Optional: distinct sound for "already unlocked" vs "fail"
            return;
        }

        // Coming soon — not yet implemented in gameplay
        if (s == Skill.HPTier2 || s == Skill.MeleeII ||
            s == Skill.ProjectileII || s == Skill.ProjectileIII)
        {
            ShowMessage("Coming soon!");
            PlaySound(unlockFailClip);
            return;
        }

        // Check prerequisites
        if (!CheckPrerequisites(s, out string prerequisiteMessage))
        {
            ShowMessage(prerequisiteMessage);
            PlaySound(unlockFailClip);
            return;
        }

        // Get cost from SkillNodeTooltip component
        int cost = GetSkillCost(s);

        // Check if player has enough points
        if (skillPoints < cost)
        {
            ShowMessage($"Not enough skill points (need {cost})");
            PlaySound(unlockFailClip);
            return;
        }

        // Spend points and unlock
        skillPoints -= cost;
        PlayerProgress.skillPoints = skillPoints; // Save state
        unlocked.Add(s);
        ApplySkillToPlayer(s);

        UpdatePointsUI();
        RefreshAllNodes(); // Update all node visuals after unlock
        ShowMessage($"{s} unlocked!");
        PlaySound(unlockSuccessClip);
        Debug.Log($"[SkillTree] Unlocked {s} for {cost} points");
    }

    int GetSkillCost(Skill s)
    {
        // Find all SkillNodeTooltip components in the scene
        SkillNodeTooltip[] tooltips = FindObjectsOfType<SkillNodeTooltip>();

        foreach (var tooltip in tooltips)
        {
            // Check if this tooltip's button matches the skill
            SkillNodeButton button = tooltip.GetComponent<SkillNodeButton>();
            if (button != null && button.skill == s)
            {
                Debug.Log($"[SkillTree] Found cost for {s}: {tooltip.cost} points");
                return tooltip.cost;
            }
        }

        // Default to 1 if not found
        Debug.LogWarning($"[SkillTree] No tooltip found for {s}, defaulting to cost 1");
        return 1;
    }

    bool CheckPrerequisites(Skill s, out string message)
    {
        message = "";
        switch (s)
        {
            // ── No prerequisites (default unlocked) ──────────────────────────
            case Skill.Dash:
            case Skill.WallSlide:
            case Skill.MeleeI:
            case Skill.Parry:
            case Skill.MeleeCombo:
            case Skill.Overpowered:
                return true;

            // ── Projectile chain ─────────────────────────────────────────────
            case Skill.ProjectileI:
                return true; // No prereq — first unlock in that branch

            case Skill.ProjectileII:
                if (!IsUnlocked(Skill.ProjectileI)) { message = "Requires Projectile I"; return false; }
                return true;

            case Skill.ProjectileIII:
                if (!IsUnlocked(Skill.ProjectileII)) { message = "Requires Projectile II"; return false; }
                return true;

            // ── Elements (require Projectile I) ──────────────────────────────
            case Skill.ElementIce:
            case Skill.ElementFire:
            case Skill.ElementWind:
            case Skill.ElementLight:
                if (!IsUnlocked(Skill.ProjectileI)) { message = "Requires Projectile I"; return false; }
                return true;

            // ── Melee upgrades (require Melee I) ─────────────────────────────
            case Skill.MeleeII:
                if (!IsUnlocked(Skill.MeleeI)) { message = "Requires Melee I"; return false; }
                return true;

            case Skill.StonePillar:
                if (!IsUnlocked(Skill.MeleeI)) { message = "Requires Melee I"; return false; }
                return true;

            // ── Mobility ─────────────────────────────────────────────────────
            case Skill.DoubleJump:
                if (!IsUnlocked(Skill.WallSlide)) { message = "Requires Wall Slide"; return false; }
                return true;

            // ── HP upgrades ──────────────────────────────────────────────────
            case Skill.HPTier1:
                return true;

            case Skill.HPTier2:
                if (!IsUnlocked(Skill.HPTier1)) { message = "Requires HP I"; return false; }
                return true;

            default:
                return true;
        }
    }

    void ApplySkillToPlayer(Skill s)
    {
        // Save to PlayerProgress so the flag persists across scenes
        switch (s)
        {
            case Skill.Dash:
                PlayerProgress.dashUnlocked = true;
                if (player != null) player.dashUnlocked = true;
                break;

            case Skill.WallSlide:
                PlayerProgress.wallSlideUnlocked = true;
                if (player != null) player.wallSlideUnlocked = true;
                break;

            case Skill.MeleeI:
                PlayerProgress.meleeIUnlocked = true;
                if (player != null) player.meleeAttackUnlocked = true;
                break;

            case Skill.Parry:
                PlayerProgress.parryUnlocked = true;
                // wire to player.parryUnlocked if that field exists
                break;

            case Skill.MeleeCombo:
                PlayerProgress.meleeComboUnlocked = true;
                if (player != null) player.meleeComboUnlocked = true;
                break;

            case Skill.Overpowered:
                PlayerProgress.overpoweredUnlocked = true;
                // wire to player.opModeUnlocked if that field exists
                break;

            case Skill.ProjectileI:
                PlayerProgress.projectileIUnlocked = true;
                // PlayerController checks SkillTreeManager.Instance.CanShoot() at fire time
                break;

            case Skill.ProjectileII:
                PlayerProgress.projectileIIUnlocked = true;
                break;

            case Skill.ProjectileIII:
                PlayerProgress.projectileIIIUnlocked = true;
                break;

            case Skill.ElementIce:
                PlayerProgress.elementIceUnlocked = true;
                AutoEquipElement();
                break;

            case Skill.ElementFire:
                PlayerProgress.elementFireUnlocked = true;
                AutoEquipElement();
                break;

            case Skill.ElementWind:
                PlayerProgress.elementWindUnlocked = true;
                AutoEquipElement();
                break;

            case Skill.ElementLight:
                PlayerProgress.elementLightUnlocked = true;
                AutoEquipElement();
                break;

            case Skill.MeleeII:
                PlayerProgress.meleeIIUnlocked = true;
                break;

            case Skill.StonePillar:
                PlayerProgress.stonePillarUnlocked = true;
                // StonePillarAbility.Update() reads PlayerProgress.stonePillarUnlocked directly
                // so no extra wiring needed — ability activates immediately after this flag is set
                break;

            case Skill.DoubleJump:
                PlayerProgress.doubleJumpUnlocked = true;
                if (player != null) player.doubleJumpUnlocked = true;
                break;

            case Skill.HPTier1:
                PlayerProgress.hpTier1Unlocked = true;
                if (player != null) player.IncreaseMaxHP(20);
                break;

            case Skill.HPTier2:
                PlayerProgress.hpTier2Unlocked = true;
                if (player != null) player.IncreaseMaxHP(20);
                break;

            // Legacy
            case Skill.MeleeAttack:
                PlayerProgress.meleeAttackUnlocked = true;
                if (player != null) player.meleeAttackUnlocked = true;
                break;

            case Skill.IncreaseMaxHP:
                PlayerProgress.increaseMaxHPUnlocked = true;
                if (player != null) player.IncreaseMaxHP(20);
                break;
        }
    }



    public void ShowMessage(string msg)
    {
        if (infoText != null)
        {
            StopCoroutine(nameof(RevertToPointsRoutine));
            StartCoroutine(nameof(RevertToPointsRoutine), msg);
        }
        Debug.Log($"[SkillTree] {msg}");
    }

    IEnumerator RevertToPointsRoutine(string msg)
    {
        infoText.text = msg;
        yield return new WaitForSecondsRealtime(2f);
        UpdatePointsUI();
    }

    void AutoEquipElement()
    {
        RadialMenuController radial = FindObjectOfType<RadialMenuController>(true);
        if (radial != null) radial.AutoSelectFirstUnlockedElement();
    }

    // Merchant friendly helper
    public void GivePointsFromMerchant(int amount)
    {
        GivePoints(amount);
        // optionally auto-open skill tree or show some UI
    }
}
