using UnityEngine;

/// Konami code: Up Up Down Down Left Right Left Right B A
/// Type this sequence with keyboard arrow keys + B + A to unlock everything.
public class CheatCodeManager : MonoBehaviour
{
    static readonly KeyCode[] KonamiSequence =
    {
        KeyCode.UpArrow, KeyCode.UpArrow,
        KeyCode.DownArrow, KeyCode.DownArrow,
        KeyCode.LeftArrow, KeyCode.RightArrow,
        KeyCode.LeftArrow, KeyCode.RightArrow,
        KeyCode.B, KeyCode.A
    };

    int progress = 0;

    void Update()
    {
        foreach (KeyCode key in KonamiSequence)
        {
            if (!Input.GetKeyDown(key)) continue;

            if (key == KonamiSequence[progress])
            {
                progress++;
                if (progress == KonamiSequence.Length)
                {
                    UnlockAll();
                    progress = 0;
                }
            }
            else
            {
                // Wrong key — restart but check if it matches the first key
                progress = (key == KonamiSequence[0]) ? 1 : 0;
            }
            break;
        }
    }

    void UnlockAll()
    {
        // ── PlayerProgress flags: every skill in the tree ──
        PlayerProgress.dashUnlocked          = true;
        PlayerProgress.wallSlideUnlocked     = true;
        PlayerProgress.meleeIUnlocked        = true;
        PlayerProgress.parryUnlocked         = true;
        PlayerProgress.meleeComboUnlocked    = true;
        PlayerProgress.overpoweredUnlocked   = true;

        PlayerProgress.projectileIUnlocked   = true;
        PlayerProgress.projectileIIUnlocked  = true;
        PlayerProgress.projectileIIIUnlocked = true;

        PlayerProgress.elementLightUnlocked  = true;
        PlayerProgress.elementFireUnlocked   = true;
        PlayerProgress.elementIceUnlocked    = true;
        PlayerProgress.elementWindUnlocked   = true;

        PlayerProgress.meleeIIUnlocked       = true;
        PlayerProgress.stonePillarUnlocked   = true;
        PlayerProgress.doubleJumpUnlocked    = true;
        PlayerProgress.hpTier1Unlocked       = true;
        PlayerProgress.hpTier2Unlocked       = true;

        // Legacy aliases still read by older code paths
        PlayerProgress.powerShotUnlocked     = true;
        PlayerProgress.meleeAttackUnlocked   = true;
        PlayerProgress.increaseMaxHPUnlocked = true;

        // Big pile of skill points so the tree is fully lit and the tester
        // has enough headroom to click anything without running out.
        PlayerProgress.skillPoints = 999;

        // ── Push into the live SkillTreeManager so the UI matches ──
        var stm = SkillTreeManager.Instance;
        if (stm != null)
        {
            stm.skillPoints = 999;

            void AddIfMissing(Skill s)
            {
                if (!stm.unlocked.Contains(s)) stm.unlocked.Add(s);
            }
            AddIfMissing(Skill.Dash);
            AddIfMissing(Skill.WallSlide);
            AddIfMissing(Skill.MeleeI);
            AddIfMissing(Skill.Parry);
            AddIfMissing(Skill.MeleeCombo);
            AddIfMissing(Skill.Overpowered);
            AddIfMissing(Skill.ProjectileI);
            AddIfMissing(Skill.ProjectileII);
            AddIfMissing(Skill.ProjectileIII);
            AddIfMissing(Skill.ElementLight);
            AddIfMissing(Skill.ElementFire);
            AddIfMissing(Skill.ElementIce);
            AddIfMissing(Skill.ElementWind);
            AddIfMissing(Skill.MeleeII);
            AddIfMissing(Skill.StonePillar);
            AddIfMissing(Skill.DoubleJump);
            AddIfMissing(Skill.HPTier1);
            AddIfMissing(Skill.HPTier2);

            stm.RefreshAllNodes();
            stm.UpdatePointsUI();
        }

        // Mirror flags onto the live PlayerController so abilities light up
        // instantly without requiring a scene reload.
        var pc = FindObjectOfType<PlayerController>();
        if (pc != null)
        {
            pc.dashUnlocked         = true;
            pc.wallSlideUnlocked    = true;
            pc.meleeAttackUnlocked  = true;
            pc.meleeComboUnlocked   = true;
            pc.doubleJumpUnlocked   = true;
        }

        // Unlock all radial menu buttons and re-pick the active element
        // so the projectile preview updates immediately.
        var radial = FindObjectOfType<RadialMenuController>();
        if (radial != null)
        {
            foreach (var btn in radial.buttons)
                btn.locked = false;
            radial.AutoSelectFirstUnlockedElement();
        }

        Debug.Log("[Cheat] ALL SKILLS + PROJECTILES UNLOCKED — 999 skill points granted");
    }
}
