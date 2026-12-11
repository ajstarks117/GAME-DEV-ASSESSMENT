public static class PlayerProgress
{
    // ── DEFAULT UNLOCKED ─────────────────────────────────
    public static bool dashUnlocked        = true;
    public static bool wallSlideUnlocked   = true;
    public static bool meleeIUnlocked      = true;   // Melee I
    public static bool parryUnlocked       = true;
    public static bool meleeComboUnlocked  = true;
    public static bool overpoweredUnlocked = true;   // Overpowered

    // ── LOCKED BY DEFAULT ─────────────────────────────────
    public static bool projectileIUnlocked   = false;
    public static bool projectileIIUnlocked  = false;
    public static bool projectileIIIUnlocked = false;
    public static bool elementLightUnlocked  = false;
    public static bool elementFireUnlocked   = false;
    public static bool elementIceUnlocked    = false;
    public static bool elementWindUnlocked   = false;
    public static bool meleeIIUnlocked       = false;
    public static bool stonePillarUnlocked   = false;
    public static bool doubleJumpUnlocked    = false;
    public static bool hpTier1Unlocked       = false;
    public static bool hpTier2Unlocked       = false;

    // ── LEGACY ────────────────────────────────────────────
    public static bool powerShotUnlocked     = true;
    public static bool meleeAttackUnlocked   = true;   // legacy alias of meleeI
    public static bool increaseMaxHPUnlocked = false;

    // Stats
    public static int currentHP = -1; // -1 indicates not initialized
    public static int maxHP = 100;

    // Experience
    public static int currentXP = 0;
    public static int totalXPEarned = 0;
    public static int skillPoints = 0;
    public static int totalLevelUps = 0;

    // Death tracking
    public static int totalDeathCount = 0;
    public const  int deathsUntilFullReset = 9;

    // Accessibility — Story Mode softens platforming deaths and enables idle hints.
    // Set from the main menu before loading the game scene. Default = Hardcore (off).
    public static bool storyMode = false;

    public static void ResetProgress()
    {
        // Default unlocked
        dashUnlocked        = true;
        wallSlideUnlocked   = true;
        meleeIUnlocked      = true;
        parryUnlocked       = true;
        meleeComboUnlocked  = true;
        overpoweredUnlocked = true;

        // Locked
        projectileIUnlocked   = false;
        projectileIIUnlocked  = false;
        projectileIIIUnlocked = false;
        elementLightUnlocked  = false;
        elementFireUnlocked   = false;
        elementIceUnlocked    = false;
        elementWindUnlocked   = false;
        meleeIIUnlocked       = false;
        stonePillarUnlocked   = false;
        doubleJumpUnlocked    = false;
        hpTier1Unlocked       = false;
        hpTier2Unlocked       = false;

        // Legacy
        powerShotUnlocked     = true;
        meleeAttackUnlocked   = true;
        increaseMaxHPUnlocked = false;

        currentHP = -1;
        maxHP = 100;

        currentXP = 0;
        totalXPEarned = 0;
        skillPoints = 0;
        totalLevelUps = 0;

        totalDeathCount = 0;
    }
}
