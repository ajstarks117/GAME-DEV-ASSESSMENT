using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    [System.Serializable]
    public class TutorialStep
    {
        [TextArea(3, 5)]
        public string instructionText;
        public TutorialAction requiredAction;
        public TutorialForm requiredForm; 
        public float requiredDuration = 0f; 
        public float postActionDelay = 0f;  
        public GameObject[] tutorialProps;
        public Sprite specificAvatar;
        
        [Header("Skill Highlight (Tutorial Only)")]
        public Skill highlightSkill;           // Which skill node to highlight
        public bool showSkillHighlight = false; // Enable highlight for this step
    }

    public enum TutorialForm
    {
        Any,
        MovementCat, // White Cat
        AttackCat    // Black Cat
    }

    public enum TutorialAction
    {
        None,
        Move,
        Jump,
        Attack,
        Melee,
        SwitchForm,
        Dash,
        DoubleJump,
        WallSlide,
        ToggleSkillTree,
        Overpower,
        WaitForLowHealth,
        UseHeal,
        UseShield,
        SurviveHit,
        OpenRadialMenu
    }

    [System.Serializable]
    public class SkillQueueEntry
    {
        public Skill skill;
        [TextArea(2, 4)]
        public string dialogue;
        public TutorialAction practiceAction;
    }

    [Header("Tutorial Sequence")]
    public List<TutorialStep> steps = new List<TutorialStep>();
    public Sprite defaultAvatar;
    
    [Header("Settings")]
    public float stepDelay = 0.5f; 
    public string nextSceneName; 
    public AudioClip[] tutorialSoundClips; // Common audio for all steps

    [Header("Input Behavior")]
    public bool lockPlayerActionsByStep = false;

    private int currentStepIndex = -1;
    private float actionTimer = 0f;
    private bool isTutorialActive = false;
    private bool waitingForDelay = false; 
    private bool stepStartIsAttackMode = false;
    private PlayerController playerRef; 
    [Header("Settings")]
    public float skillTreeAutoCloseDelay = 1.0f;

    // Skill highlight state
    private Coroutine pulseCoroutine;
    private GameObject skillHighlightArrow;
    private SkillNodeButton highlightedNode;
    private Skill highlightedSkill;
    private bool hasActiveHighlight = false;

    // Skill highlight QUEUE — editable in Inspector; defaults match original hardcoded order.
    [Header("Skill Unlock Queue")]
    [Tooltip("Skills the tutorial walks the player through unlocking, in order. Each entry has its own dialogue and practice action.")]
    public List<SkillQueueEntry> skillQueue = new List<SkillQueueEntry>
    {
        new SkillQueueEntry { skill = Skill.Dash,        dialogue = "Diagnostic update: Dash module unlocked. Execute Shift in White Cat form.",                                                                       practiceAction = TutorialAction.Dash },
        new SkillQueueEntry { skill = Skill.WallSlide,   dialogue = "Diagnostic update: Wall Slide module unlocked. Contact a wall in White Cat form and hold directional input.",                                    practiceAction = TutorialAction.WallSlide },
        new SkillQueueEntry { skill = Skill.MeleeI,      dialogue = "Diagnostic update: Melee module unlocked. Switch to Black Cat form and use Left Click to slash.",                                                practiceAction = TutorialAction.Melee },
        new SkillQueueEntry { skill = Skill.Parry,       dialogue = "Diagnostic update: Parry module unlocked. Press F in Black Cat form to deflect hostile attacks.",                                                practiceAction = TutorialAction.None },
        new SkillQueueEntry { skill = Skill.MeleeCombo,  dialogue = "Diagnostic update: Melee Combo module unlocked. Perform two rapid Left Click attacks in Black Cat form.",                                        practiceAction = TutorialAction.Melee },
        new SkillQueueEntry { skill = Skill.Overpowered, dialogue = "Diagnostic update: Overpowered module unlocked. Press P to activate. Health drains over time until manual deactivation or health reaches 1.",    practiceAction = TutorialAction.Overpower },
    };
    private int skillHighlightIndex = -1; // -1 = queue not active
    private Coroutine skillQueueCoroutine;
    private bool waitingForSkillPractice = false;
    private bool skillQueueFinished = false; // Flag to track full queue completion

    // Narrative intro lines — editable in Inspector; blank fields fall back to defaults below.
    [Header("Narrative Lines (leave blank to use defaults)")]
    [TextArea(2, 4)] public string introLine1Override;
    [TextArea(2, 4)] public string introLine2Override;
    [TextArea(2, 4)] public string mobilityPhaseLineOverride;
    [TextArea(2, 4)] public string combatPhaseLineOverride;

    private const string DefaultIntroLine1 = "Initialization complete. Running supervised diagnostics for experiment subjects #409 and #592.";
    private const string DefaultIntroLine2 = "White Cat profile is optimized for mobility. Black Cat profile is optimized for combat.";
    private const string DefaultMobilityPhaseLine = "Phase 1: Mobility diagnostics commencing.";
    private const string DefaultCombatPhaseLine = "Phase 2: Combat diagnostics commencing.";

    private string IntroLine1 => string.IsNullOrWhiteSpace(introLine1Override) ? DefaultIntroLine1 : introLine1Override;
    private string IntroLine2 => string.IsNullOrWhiteSpace(introLine2Override) ? DefaultIntroLine2 : introLine2Override;
    private string MobilityPhaseLine => string.IsNullOrWhiteSpace(mobilityPhaseLineOverride) ? DefaultMobilityPhaseLine : mobilityPhaseLineOverride;
    private string CombatPhaseLine => string.IsNullOrWhiteSpace(combatPhaseLineOverride) ? DefaultCombatPhaseLine : combatPhaseLineOverride;


    void Start()
    {
        playerRef = FindAnyObjectByType<PlayerController>();
        
        if (steps.Count > 0)
        {
             StartTutorial();
        }
    }

    public void StartTutorial()
    {
        if (playerRef == null) playerRef = FindAnyObjectByType<PlayerController>();

        EnsureNarrativeIntroSteps();

        // UNLOCK ALL SKILLS TEMPORARILY
        SetAllSkills(true);

        // Equip a temporary projectile so the player can actually fire during the
        // ranged combat step. SetAllSkills already unlocked ElementLight; force the
        // radial menu to pick it up as the active projectile.
        RadialMenuController radial = FindAnyObjectByType<RadialMenuController>(FindObjectsInactive.Include);
        if (radial != null)
            radial.AutoSelectFirstUnlockedElement();

        // Optional per-step input locking (disabled by default so players keep full control).
        if (playerRef != null)
        {
            playerRef.tutorialMode = lockPlayerActionsByStep;
            playerRef.allowedTutorialActions.Clear();
        }

        currentStepIndex = 0;
        isTutorialActive = true;
        ShowCurrentStep();
    }

    void EnsureNarrativeIntroSteps()
    {
        if (steps == null) return;

        bool hasIntro1 = steps.Count > 0 && steps[0] != null && steps[0].instructionText == IntroLine1;
        bool hasIntro2 = steps.Count > 1 && steps[1] != null && steps[1].instructionText == IntroLine2;
        if (!hasIntro1)
        {
            steps.Insert(0, new TutorialStep
            {
                instructionText = IntroLine1,
                requiredAction = TutorialAction.None,
                requiredDuration = 3.0f
            });
        }

        if (!hasIntro2)
        {
            steps.Insert(1, new TutorialStep
            {
                instructionText = IntroLine2,
                requiredAction = TutorialAction.None,
                requiredDuration = 3.5f
            });
        }

        bool hasMobilityPhase = false;
        bool hasCombatPhase = false;
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i] == null) continue;
            if (steps[i].instructionText == MobilityPhaseLine) hasMobilityPhase = true;
            if (steps[i].instructionText == CombatPhaseLine) hasCombatPhase = true;
        }

        if (!hasMobilityPhase)
        {
            steps.Insert(2, new TutorialStep
            {
                instructionText = MobilityPhaseLine,
                requiredAction = TutorialAction.None,
                requiredDuration = 2.2f
            });
        }

        if (!hasCombatPhase)
        {
            int insertIndex = steps.Count;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i] != null && steps[i].requiredAction == TutorialAction.SwitchForm)
                {
                    insertIndex = i;
                    break;
                }
            }

            steps.Insert(insertIndex, new TutorialStep
            {
                instructionText = CombatPhaseLine,
                requiredAction = TutorialAction.None,
                requiredDuration = 2.2f
            });
        }
    }

    void Update()
    {
        if (!isTutorialActive || currentStepIndex >= steps.Count || waitingForDelay) return;
        
        // CRITICAL FIX: Constantly enforce unlocked skills during tutorial
        if (playerRef != null && !playerRef.dashUnlocked)
        {
            SetAllSkills(true);
        }

        CheckStepCompletion();
    }

    void ShowCurrentStep()
    {
        if (currentStepIndex >= steps.Count)
        {
            CompleteTutorial();
            return;
        }

        TutorialStep step = steps[currentStepIndex];
        if (playerRef != null)
            stepStartIsAttackMode = playerRef.isAttackMode;
        
        // Enable Props
        if (step.tutorialProps != null)
        {
            foreach (var prop in step.tutorialProps)
            {
                if (prop != null) prop.SetActive(true);
            }
        }
        
        Sprite avatarToShow = step.specificAvatar != null ? step.specificAvatar : defaultAvatar;
        
        // Use the common audio clips for every step
        DialogueManager.Instance.ShowTutorialMessage(HighlightTutorialText(step.instructionText), avatarToShow, tutorialSoundClips);
        
        // Set allowed actions for this step
        ApplyTutorialRestrictions(step);
        
        // Skill node highlight
        if (step.showSkillHighlight)
        {
            skillQueueFinished = false; // Reset flag when starting a highlight step
            ShowSkillHighlight(step.highlightSkill);
        }
        
        actionTimer = 0f; 

        // Initial Logic for Powerup Steps — use Radial Menu (middle mouse)
        if (step.requiredAction == TutorialAction.UseHeal)
        {
            // GRANT HEAL
            if (playerRef != null)
            {
                var buff = playerRef.GetComponent<PlayerPowerupBuffer>();
                if (buff != null)
                {
                    buff.healCount = 1;
                    // DAMAGE PLAYER if full health so they can heal
                    if (playerRef.currentHP >= playerRef.maxHP)
                    {
                        playerRef.TakeDamage(20);
                    }
                }
            }
        }
        else if (step.requiredAction == TutorialAction.UseShield)
        {
            // GRANT SHIELD
            if (playerRef != null)
            {
                var buff = playerRef.GetComponent<PlayerPowerupBuffer>();
                if (buff != null && buff.shieldCount == 0 && !buff.shieldActive)
                {
                    buff.shieldCount = 1;
                }
            }
        }
        else if (step.requiredAction == TutorialAction.SurviveHit)
        {
            // Spawn (Move) Enemy NEAR the player (offset)
            if (playerRef != null && step.tutorialProps != null)
            {
                foreach(var prop in step.tutorialProps)
                {
                    if (prop != null)
                    {
                        // Reposition to player's location with OFFSET
                        // Check player facing direction to spawn in front? 
                        // Or just spawn to the right, assuming linear progression.
                        // Let's spawn 2.5 units to the right, slightly up.
                        float spawnDir = 1f;
                         if (playerRef.transform.localScale.x < 0) spawnDir = -1f; // crude facing check

                        prop.transform.position = playerRef.transform.position + new Vector3(spawnDir * 2.5f, 0.5f, 0);
                    }
                }
            }
        }
    }

    void ApplyTutorialRestrictions(TutorialStep step)
    {
        if (playerRef == null) return;
        if (!lockPlayerActionsByStep) return;
        
        // Don't clear — actions STACK across steps (once unlocked, stays unlocked)
        
        // Map the required action to PlayerController action names
        switch (step.requiredAction)
        {
            case TutorialAction.None:
                // No input needed — lock everything
                break;
            case TutorialAction.Move:
                playerRef.allowedTutorialActions.Add("Move");
                break;
            case TutorialAction.Jump:
                playerRef.allowedTutorialActions.Add("Jump");
                // Move is implicitly allowed in PlayerController when Jump is active
                break;
            case TutorialAction.DoubleJump:
                playerRef.allowedTutorialActions.Add("Jump");
                // Move implicitly allowed when Jump is active
                break;
            case TutorialAction.SwitchForm:
                playerRef.allowedTutorialActions.Add("SwitchForm");
                break;
            case TutorialAction.Attack:
                playerRef.allowedTutorialActions.Add("Attack");
                // Allow form switch if they need to be in Attack Cat
                if (step.requiredForm == TutorialForm.AttackCat && !playerRef.isAttackMode)
                    playerRef.allowedTutorialActions.Add("SwitchForm");
                break;
            case TutorialAction.Melee:
                playerRef.allowedTutorialActions.Add("Melee");
                if (step.requiredForm == TutorialForm.AttackCat && !playerRef.isAttackMode)
                    playerRef.allowedTutorialActions.Add("SwitchForm");
                break;
            case TutorialAction.Dash:
                playerRef.allowedTutorialActions.Add("Dash");
                // Move is implicitly allowed in PlayerController when Dash is active
                if (step.requiredForm == TutorialForm.MovementCat && playerRef.isAttackMode)
                    playerRef.allowedTutorialActions.Add("SwitchForm");
                break;
            case TutorialAction.WallSlide:
                playerRef.allowedTutorialActions.Add("WallSlide");
                playerRef.allowedTutorialActions.Add("Jump");
                // Move + Jump implicitly allowed in PlayerController
                break;
            case TutorialAction.ToggleSkillTree:
                // Handled by SkillTreeManager, no PlayerController action needed
                break;
            case TutorialAction.Overpower:
                // Handled by PlayerOverpowerAbility, allow movement to see the effect
                playerRef.allowedTutorialActions.Add("Move");
                playerRef.allowedTutorialActions.Add("Jump");
                playerRef.allowedTutorialActions.Add("Attack");
                playerRef.allowedTutorialActions.Add("Melee");
                playerRef.allowedTutorialActions.Add("Dash");
                playerRef.allowedTutorialActions.Add("SwitchForm");
                break;
            case TutorialAction.WaitForLowHealth:
                // Player needs to be able to play normally while HP drains
                playerRef.allowedTutorialActions.Add("Move");
                playerRef.allowedTutorialActions.Add("Jump");
                break;
            case TutorialAction.SurviveHit:
                // Allow movement/jumping to position for the hit
                playerRef.allowedTutorialActions.Add("Move");
                playerRef.allowedTutorialActions.Add("Jump");
                break;
        }
    }

    bool IsFire1PressedOrHeld()
    {
        return Input.GetButtonDown("Fire1") || Input.GetButton("Fire1");
    }

    bool IsFire2PressedOrHeld()
    {
        return Input.GetButtonDown("Fire2") || Input.GetButton("Fire2");
    }

    bool StepTextPrefersLeftClick(TutorialStep step)
    {
        if (step == null || string.IsNullOrEmpty(step.instructionText)) return false;
        string text = step.instructionText.ToLowerInvariant();
        return text.Contains("left click") || text.Contains("slash") || text.Contains("melee");
    }

    bool StepTextPrefersRightClick(TutorialStep step)
    {
        if (step == null || string.IsNullOrEmpty(step.instructionText)) return false;
        string text = step.instructionText.ToLowerInvariant();
        return text.Contains("right click") || text.Contains("projectile") || text.Contains("range attack") || text.Contains("ranged");
    }

    bool DetectCombatInputForStep(TutorialStep step, TutorialAction action)
    {
        bool left = IsFire1PressedOrHeld();
        bool right = IsFire2PressedOrHeld();

        bool preferLeft = StepTextPrefersLeftClick(step);
        bool preferRight = StepTextPrefersRightClick(step);

        // If step text clearly states the button, trust it over serialized enum values.
        if (preferLeft && !preferRight) return left;
        if (preferRight && !preferLeft) return right;

        // Fallback to action defaults.
        return action == TutorialAction.Melee ? left : right;
    }

    string HighlightToken(string input, string token, string colorHex)
    {
        if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(token)) return input;
        return Regex.Replace(
            input,
            Regex.Escape(token),
            m => $"<b><color={colorHex}>{m.Value}</color></b>",
            RegexOptions.IgnoreCase
        );
    }

    string HighlightTutorialText(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        // Avoid repeatedly nesting TMP rich text tags.
        if (text.Contains("<color=") || text.Contains("<b>")) return text;

        string output = text;

        // Controls and key inputs.
        output = HighlightToken(output, "Left Click", "#FFD54F");
        output = HighlightToken(output, "Right Click", "#FFD54F");
        output = HighlightToken(output, "Middle Mouse", "#FFD54F");
        output = HighlightToken(output, "Escape", "#FFD54F");
        output = HighlightToken(output, "SPACE", "#FFD54F");
        output = HighlightToken(output, "Shift", "#FFD54F");
        output = HighlightToken(output, "Press E", "#FFD54F");
        output = HighlightToken(output, "Press P", "#FFD54F");
        output = HighlightToken(output, "Press T", "#FFD54F");
        output = HighlightToken(output, "Press F", "#FFD54F");
        output = HighlightToken(output, "A / D", "#FFD54F");

        // Gameplay entities / terms.
        output = HighlightToken(output, "White Cat", "#80DEEA");
        output = HighlightToken(output, "Black Cat", "#FF8A80");
        output = HighlightToken(output, "Overpowered", "#FFB74D");
        output = HighlightToken(output, "Radial Menu", "#B39DDB");
        output = HighlightToken(output, "Skill Tree", "#B39DDB");
        output = HighlightToken(output, "Potion", "#81C784");
        output = HighlightToken(output, "Shield", "#64B5F6");
        output = HighlightToken(output, "projectile", "#FFCC80");
        output = HighlightToken(output, "melee", "#EF9A9A");
        output = HighlightToken(output, "dash", "#FFE082");
        output = HighlightToken(output, "wall slide", "#FFE082");
        output = HighlightToken(output, "double jump", "#FFE082");

        // Phase headers.
        output = HighlightToken(output, "Phase 1", "#AED581");
        output = HighlightToken(output, "Phase 2", "#FFAB91");

        return output;
    }

    void CheckStepCompletion()
    {
        TutorialStep step = steps[currentStepIndex];
        
        // 1. Check Form Constraint
        if (playerRef != null)
        {
            bool skipStrictFormCheck = step.requiredAction == TutorialAction.SwitchForm;
            if (!skipStrictFormCheck)
            {
                if (step.requiredForm == TutorialForm.MovementCat && playerRef.isAttackMode) return;
                if (step.requiredForm == TutorialForm.AttackCat && !playerRef.isAttackMode) return;
            }
        }

        bool actionDetected = false;

        switch (step.requiredAction)
        {
            case TutorialAction.None:
                actionTimer += Time.deltaTime;
                if (actionTimer >= (step.requiredDuration > 0 ? step.requiredDuration : 3f))
                    actionDetected = true;
                if (Input.GetKeyDown(KeyCode.Return)) 
                    actionDetected = true;
                break;

            case TutorialAction.Move:
                if (Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1f)
                {
                    actionTimer += Time.deltaTime;
                    if (actionTimer >= step.requiredDuration) actionDetected = true;
                }
                break;

            case TutorialAction.Jump:
                if (Input.GetButtonDown("Jump"))
                {
                    actionDetected = true;
                }
                else if (playerRef != null)
                {
                    Rigidbody2D rb = playerRef.GetComponent<Rigidbody2D>();
                    if (rb != null && rb.linearVelocity.y > 0.1f)
                        actionDetected = true;
                }
                break;

            case TutorialAction.DoubleJump:
                // Detect two jump intents while in movement form (tolerant to frame timing).
                if (playerRef != null && !playerRef.isAttackMode && Input.GetButtonDown("Jump"))
                {
                    actionTimer += 1f;
                    if (actionTimer >= 2f) // Need 2 jump presses (first jump + double jump)
                        actionDetected = true;
                }
                break;

            case TutorialAction.SwitchForm:
                // Robust completion: accept either explicit switch key press or observed form change.
                if (playerRef != null)
                {
                    bool switchedToAttackCat = playerRef.isAttackMode;
                    bool changedFormSinceStepStart = playerRef.isAttackMode != stepStartIsAttackMode;
                    if (Input.GetKeyDown(KeyCode.E) || switchedToAttackCat || changedFormSinceStepStart)
                        actionDetected = true;
                }
                else if (Input.GetKeyDown(KeyCode.E))
                {
                    actionDetected = true;
                }
                break;

            case TutorialAction.Attack:
                if (playerRef.isAttackMode && DetectCombatInputForStep(step, TutorialAction.Attack)) actionDetected = true;
                break;
                
            case TutorialAction.Melee:
                if (playerRef.isAttackMode && DetectCombatInputForStep(step, TutorialAction.Melee)) actionDetected = true;
                break;
                
            case TutorialAction.Dash:
                if (!playerRef.isAttackMode && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftShift))) actionDetected = true;
                // If isAttackMode, ignore dash input
                break;
                
            case TutorialAction.WallSlide:
                if (playerRef != null && !playerRef.isAttackMode) // Wall Slide is Movement Cat feature
                {
                    bool looksLikeSliding = playerRef.GetComponent<Rigidbody2D>().linearVelocity.y < 0 
                                            && (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D));
                    
                    if (looksLikeSliding)
                    {
                         actionTimer += Time.deltaTime;
                         if (actionTimer >= (step.requiredDuration > 0 ? step.requiredDuration : 0.5f))
                            actionDetected = true;
                    }
                }
                break;

            case TutorialAction.ToggleSkillTree:
                // Advance when skill tree is opened then closed
                if (SkillTreeController.Instance != null)
                {
                    if (SkillTreeController.Instance.IsOpen)
                        actionTimer = 1f; // Mark as opened
                    if (actionTimer > 0 && !SkillTreeController.Instance.IsOpen)
                        actionDetected = true; // Closed after opening
                }
                break;

            case TutorialAction.Overpower:
                // Simplified: press P once to activate Overpower, then wait a beat.
                // The previous version required an attack while Overpower was still
                // active — too easy to miss if the player toggled it off before clicking.
                if (Input.GetKeyDown(KeyCode.P))
                {
                    actionTimer = 0.01f; // mark "pressed"
                }
                if (actionTimer > 0f)
                {
                    actionTimer += Time.deltaTime;
                    if (actionTimer >= 1.5f)
                        actionDetected = true;
                }
                break;

            case TutorialAction.WaitForLowHealth:
                if (playerRef != null && playerRef.currentHP <= 1) 
                    actionDetected = true;
                break;

            case TutorialAction.UseHeal:
                // Check if buffer is empty (meaning they used it) OR hp increased
                if (playerRef != null)
                {
                    PlayerPowerupBuffer buff = playerRef.GetComponent<PlayerPowerupBuffer>();
                    if (buff != null && buff.healCount == 0) 
                        actionDetected = true;
                }
                break;

            case TutorialAction.UseShield:
                // Check if shield is active
                if (playerRef != null)
                {
                    PlayerPowerupBuffer buff = playerRef.GetComponent<PlayerPowerupBuffer>();
                    if (buff != null && buff.shieldActive) 
                        actionDetected = true;
                }
                break;
                
            case TutorialAction.OpenRadialMenu:
                // Complete when the radial menu has been opened and closed at least once
                if (RadialMenuController.IsOpen)
                    actionTimer = 1f; // Mark as opened
                if (actionTimer > 0 && !RadialMenuController.IsOpen)
                    actionDetected = true; // Closed after opening
                break;

            case TutorialAction.SurviveHit:
                // Completed if shield is BROKEN (no longer active)
                // OR if the enemy is gone (TutorialEnemy destroys itself on hit)
                if (playerRef != null)
                {
                    PlayerPowerupBuffer buff = playerRef.GetComponent<PlayerPowerupBuffer>();
                    // Check if shield was used up (active turned false)
                    // Note: We need to make sure they HAD it first. 
                    // Simpler check: If the tutorial enemy prop is null (despawned), we progress.
                    
                    bool enemyDefeated = true;
                    if (step.tutorialProps != null)
                    {
                        foreach(var prop in step.tutorialProps)
                        {
                            if (prop != null) 
                            { 
                                enemyDefeated = false; 
                                break; 
                            }
                        }
                    }
                    if (enemyDefeated) actionDetected = true;
                }
                break;
        }

        if (actionDetected)
        {
            StartCoroutine(AdvanceStepRoutine());
        }
    }

    System.Collections.IEnumerator AdvanceStepRoutine()
    {
        waitingForDelay = true; // Stop checking input
        TutorialStep currentStep = steps[currentStepIndex];

        // Use Realtime so delays work even when Time.timeScale = 0 (skill tree open)
        if (currentStep.postActionDelay > 0)
        {
            yield return new WaitForSecondsRealtime(currentStep.postActionDelay);
        }
        else
        {
            yield return new WaitForSecondsRealtime(stepDelay);
        }

        // Disable Props
        if (currentStep.tutorialProps != null)
        {
            foreach (var prop in currentStep.tutorialProps)
            {
                if (prop != null) prop.SetActive(false);
            }
        }

        // Cleanup UI Pulse if needed
        if (currentStep.requiredAction == TutorialAction.UseHeal || currentStep.requiredAction == TutorialAction.UseShield)
        {
            StopUIPulse();
        }

        // NOTE: Skill highlight is NOT cleared here — it persists until
        // the player hold-clicks the skill (OnSkillHoldCompleted callback)

        // Move Next
        currentStepIndex++;
        waitingForDelay = false;
        
        ShowCurrentStep();
    }

    void CompleteTutorial()
    {
        isTutorialActive = false;
        DialogueManager.Instance.HideTutorialMessage();
        ClearSkillHighlight(); // Safety net
        skillHighlightIndex = -1;

        // Disable tutorial input locking
        if (playerRef != null)
        {
            playerRef.tutorialMode = false;
            playerRef.allowedTutorialActions.Clear();
        }

        // Force-stop Overpower mode if active (prevents OP music bleeding into next scene)
        PlayerOverpowerAbility opAbility = FindAnyObjectByType<PlayerOverpowerAbility>();
        if (opAbility != null)
            opAbility.ForceDeactivate();

        // Stop any override music just in case
        if (MusicManager.instance != null)
            MusicManager.instance.StopOverrideMusic();

        // FULL RESET — wipe all tutorial progress so next scene starts clean
        PlayerProgress.ResetProgress();
        PlayerProgress.skillPoints = 0;

        // Re-apply default unlocks from the SkillTreeManager so defaults survive
        if (SkillTreeManager.Instance != null)
        {
            SkillTreeManager.Instance.Reset();
            SkillTreeManager.Instance.RefreshAllNodes();
            SkillTreeManager.Instance.UpdatePointsUI();
        }

        // Reset radial menu active projectile
        RadialMenuController radial = FindAnyObjectByType<RadialMenuController>(FindObjectsInactive.Include);
        if (radial != null)
            radial.AutoSelectFirstUnlockedElement();

        Debug.Log("Tutorial Completed! All progress reset for next scene.");

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            if (LevelLoader.Instance != null)
                LevelLoader.Instance.LoadScene(nextSceneName);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.Log("Tutorial Finished but no Next Scene set!");
        }
    }
    
    void SetAllSkills(bool unlocked)
    {
        if (playerRef != null)
        {
            playerRef.dashUnlocked = unlocked;
            playerRef.powerShotUnlocked = unlocked;
            playerRef.wallSlideUnlocked = unlocked;
            playerRef.doubleJumpUnlocked = unlocked;
            playerRef.meleeAttackUnlocked = unlocked;
            playerRef.meleeComboUnlocked = unlocked;
            playerRef.parryUnlocked = unlocked;
        }

        // Update all PlayerProgress flags
        PlayerProgress.dashUnlocked        = unlocked;
        PlayerProgress.wallSlideUnlocked   = unlocked;
        PlayerProgress.meleeIUnlocked      = unlocked;
        PlayerProgress.parryUnlocked       = unlocked;
        PlayerProgress.meleeComboUnlocked  = unlocked;
        PlayerProgress.overpoweredUnlocked = unlocked;
        PlayerProgress.powerShotUnlocked   = unlocked;
        PlayerProgress.meleeAttackUnlocked = unlocked;
        PlayerProgress.doubleJumpUnlocked  = unlocked;

        // Always lock non-default skills
        // Keep baseline projectile available in tutorial so ranged practice works.
        PlayerProgress.projectileIUnlocked   = true;
        PlayerProgress.projectileIIUnlocked  = false;
        PlayerProgress.projectileIIIUnlocked = false;
        PlayerProgress.elementIceUnlocked    = false;
        PlayerProgress.elementFireUnlocked   = false;
        PlayerProgress.elementWindUnlocked   = false;
        PlayerProgress.elementLightUnlocked  = true;
        PlayerProgress.meleeIIUnlocked       = false;
        PlayerProgress.stonePillarUnlocked   = false;
        PlayerProgress.hpTier1Unlocked       = false;
        PlayerProgress.hpTier2Unlocked       = false;

        // Refresh skill tree UI if available
        if (SkillTreeManager.Instance != null)
        {
            // Keep runtime unlocked list in sync so HasElement() returns true immediately in tutorial.
            if (!SkillTreeManager.Instance.unlocked.Contains(Skill.ProjectileI))
                SkillTreeManager.Instance.unlocked.Add(Skill.ProjectileI);
            if (!SkillTreeManager.Instance.unlocked.Contains(Skill.ElementLight))
                SkillTreeManager.Instance.unlocked.Add(Skill.ElementLight);

            SkillTreeManager.Instance.RefreshAllNodes();
            SkillTreeManager.Instance.UpdatePointsUI();
        }
    }

    // EDITOR HELPER
    [ContextMenu("Generate All Controls Tutorial")]
    public void GenerateAllControlsTutorial()
    {
        // Try to preserve Props from existing Overpower step if present
        GameObject[] preservedOverpowerProps = null;
        foreach (var s in steps)
        {
            if (s.requiredAction == TutorialAction.Overpower && s.tutorialProps != null && s.tutorialProps.Length > 0)
            {
                preservedOverpowerProps = s.tutorialProps;
                Debug.Log($"[Tutorial] Preserved {s.tutorialProps.Length} props for Overpower step.");
                break;
            }
        }

        steps.Clear();

        // Story context intro
        steps.Add(new TutorialStep { instructionText = IntroLine1, requiredAction = TutorialAction.None, requiredDuration = 3.5f });
        steps.Add(new TutorialStep { instructionText = IntroLine2, requiredAction = TutorialAction.None, requiredDuration = 4.0f });
        steps.Add(new TutorialStep { instructionText = MobilityPhaseLine, requiredAction = TutorialAction.None, requiredDuration = 2.5f });

        // White Cat (movement) first
        steps.Add(new TutorialStep { instructionText = "Mobility test 01: apply lateral input with A or D.", requiredAction = TutorialAction.Move, requiredDuration = 1.25f, requiredForm = TutorialForm.MovementCat });
        steps.Add(new TutorialStep { instructionText = "Mobility test 02: press SPACE to clear the gap.", requiredAction = TutorialAction.Jump, requiredForm = TutorialForm.MovementCat });
        steps.Add(new TutorialStep { instructionText = "Mobility test 03: perform a second jump mid-air to reach the elevated platform.", requiredAction = TutorialAction.DoubleJump, requiredForm = TutorialForm.MovementCat });
        steps.Add(new TutorialStep { instructionText = "Mobility test 04: execute a forward dash with Shift in White Cat form.", requiredAction = TutorialAction.Dash, requiredForm = TutorialForm.MovementCat });
        steps.Add(new TutorialStep { instructionText = "Mobility test 05: engage wall contact, then hold directional input to maintain wall slide.", requiredAction = TutorialAction.WallSlide, requiredForm = TutorialForm.MovementCat, requiredDuration = 0.5f });

        steps.Add(new TutorialStep { instructionText = CombatPhaseLine, requiredAction = TutorialAction.None, requiredDuration = 2.2f });

        // Switch to Black Cat and do combat steps
        steps.Add(new TutorialStep { instructionText = "Combat test 01: press E to switch to Black Cat profile.", requiredAction = TutorialAction.SwitchForm, requiredForm = TutorialForm.MovementCat });
        steps.Add(new TutorialStep { instructionText = "Combat test 02: execute a melee strike with Left Click.", requiredAction = TutorialAction.Melee, requiredForm = TutorialForm.AttackCat });
        steps.Add(new TutorialStep { instructionText = "Combat test 03: fire a projectile with Right Click.", requiredAction = TutorialAction.Attack, requiredForm = TutorialForm.AttackCat });

        // Radial Menu — middle mouse click + drag
        steps.Add(new TutorialStep { instructionText = "System tool check: hold Middle Mouse to open the radial menu, then drag and release to confirm selection.", requiredAction = TutorialAction.OpenRadialMenu });

        // Powerup Tutorial — heal & shield via radial menu
        steps.Add(new TutorialStep { instructionText = "Recovery protocol: open the radial menu and route selection to Potion for healing.", requiredAction = TutorialAction.UseHeal });

        steps.Add(new TutorialStep { instructionText = "Defense protocol: open the radial menu and route selection to Shield.", requiredAction = TutorialAction.UseShield });

        steps.Add(new TutorialStep { instructionText = "Shield behavior note: one hostile impact is fully absorbed.", requiredAction = TutorialAction.None, requiredDuration = 3.0f });

        // Skill Tree — just open, look, and close
        steps.Add(new TutorialStep { instructionText = "Upgrade interface check: press T to open the skill tree, then close with Escape or T.", requiredAction = TutorialAction.ToggleSkillTree });

        // Checkpoint — info only. Checkpoints are placed across each level; walk up to one and press Z to activate it.
        steps.Add(new TutorialStep { instructionText = "Recovery system briefing: checkpoint terminals are distributed across every level.", requiredAction = TutorialAction.None, requiredDuration = 3.5f });
        steps.Add(new TutorialStep { instructionText = "Approach any checkpoint and press Z to register it. On death, you respawn at the last registered checkpoint.", requiredAction = TutorialAction.None, requiredDuration = 4.0f });

        // Overpower
        TutorialStep opStep = new TutorialStep { instructionText = "Power stress test: press P to activate Overpowered mode, then land one attack. Output increases by 10x while health drains until manual deactivation or health reaches 1.", requiredAction = TutorialAction.Overpower };
        if (preservedOverpowerProps != null)
        {
            opStep.tutorialProps = preservedOverpowerProps;
            Debug.Log("[Tutorial] Re-assigned preserved Overpower props.");
        }
        steps.Add(opStep);

        Debug.Log("Tutorial Generated! Check Inspector.");
    }

    // =====================================================
    // SKILL NODE HIGHLIGHT (Tutorial Only)
    // =====================================================

    void ShowSkillHighlight(Skill targetSkill)
    {
        ClearSkillHighlight(); // Clean any previous highlight

        // If the queue hasn't started yet, start from the beginning
        if (skillHighlightIndex < 0)
        {
            skillHighlightIndex = 0;
        }

        // Use the queue skill instead of the step's skill
        if (skillQueue == null || skillQueue.Count == 0) return;
        if (skillHighlightIndex >= skillQueue.Count) return;
        Skill currentQueueSkill = skillQueue[skillHighlightIndex].skill;
        
        // Find the matching skill node in the scene
        SkillNodeButton[] allNodes = FindObjectsByType<SkillNodeButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var node in allNodes)
        {
            if (node.skill == currentQueueSkill)
            {
                highlightedNode = node;
                break;
            }
        }

        if (highlightedNode == null)
        {
            Debug.LogWarning($"[Tutorial] Could not find SkillNodeButton for {currentQueueSkill}");
            return;
        }

        // Start pulsing animation
        pulseCoroutine = StartCoroutine(PulseSkillNode(highlightedNode.transform));

        // Track which skill is highlighted
        highlightedSkill = currentQueueSkill;
        hasActiveHighlight = true;

        Debug.Log($"[Tutorial] Highlighting skill: {currentQueueSkill} (queue index {skillHighlightIndex})");

        // Create arrow + text overlay
        CreateHighlightArrow(highlightedNode.transform);
    }

    void ClearSkillHighlight()
    {
        if (pulseCoroutine != null)
        {
            StopCoroutine(pulseCoroutine);
            pulseCoroutine = null;
        }

        // Reset scale if we were pulsing
        if (highlightedNode != null)
        {
            // SkillNodeButton.Update() will handle returning to original scale
            highlightedNode = null;
        }

        // Destroy the arrow
        if (skillHighlightArrow != null)
        {
            Destroy(skillHighlightArrow);
            skillHighlightArrow = null;
        }

        hasActiveHighlight = false;
    }

    /// <summary>
    /// Called by SkillNodeButton when the player completes a hold-click on a skill node.
    /// Starts the close-practice-reopen cycle.
    /// </summary>
    public void OnSkillHoldCompleted(Skill skill)
    {
        if (!hasActiveHighlight || skill != highlightedSkill) return;

        ClearSkillHighlight();

        // Get info for current skill
        string dialogue = "";
        TutorialAction practiceAction = TutorialAction.None;
        if (skillQueue != null && skillHighlightIndex >= 0 && skillHighlightIndex < skillQueue.Count)
        {
            dialogue = skillQueue[skillHighlightIndex].dialogue;
            practiceAction = skillQueue[skillHighlightIndex].practiceAction;
        }

        // Start the full cycle
        if (skillQueueCoroutine != null) StopCoroutine(skillQueueCoroutine);
        skillQueueCoroutine = StartCoroutine(SkillUnlockCycle(dialogue, practiceAction));
    }

    IEnumerator SkillUnlockCycle(string dialogue, TutorialAction practiceAction)
    {
        // STEP 0: Wait a moment so player sees the "Unlocked" state
        yield return new WaitForSecondsRealtime(skillTreeAutoCloseDelay);

        // STEP 1: Close skill tree automatically
        if (SkillTreeController.Instance != null)
            SkillTreeController.Instance.CloseSkillTree();
        yield return null; // Wait a frame for timeScale to restore

        // STEP 2: Show dialogue explaining the skill
        if (!string.IsNullOrEmpty(dialogue))
            DialogueManager.Instance.ShowTutorialMessage(HighlightTutorialText(dialogue), defaultAvatar, tutorialSoundClips);

        // STEP 3: If there's an action to practice, enable it and wait
        if (practiceAction != TutorialAction.None)
        {
            EnableActionsForPractice(practiceAction);
            yield return new WaitForSeconds(1.5f); // Let player read

            waitingForSkillPractice = true;
            yield return StartCoroutine(WaitForAction(practiceAction));
            waitingForSkillPractice = false;

            DialogueManager.Instance.ShowTutorialMessage(HighlightTutorialText("Diagnostic checkpoint passed."), defaultAvatar, tutorialSoundClips);
            yield return new WaitForSeconds(1.5f);
        }
        else
        {
            // No action to practice (e.g. MaxHP) — just wait a bit
            yield return new WaitForSeconds(2.5f);
        }

        // STEP 4: Advance to next skill
        skillHighlightIndex++;
        if (skillQueue != null && skillHighlightIndex < skillQueue.Count)
        {
            DialogueManager.Instance.ShowTutorialMessage(
                HighlightTutorialText("Diagnostic control: opening skill tree."), defaultAvatar, tutorialSoundClips);
            yield return new WaitForSeconds(1f);

            // Auto-open skill tree
            if (SkillTreeController.Instance != null)
                SkillTreeController.Instance.OpenSkillTree();
            yield return new WaitForSecondsRealtime(0.5f);

            // Show highlight on the next skill
            ShowSkillHighlight(skillQueue[skillHighlightIndex].skill);
        }
        else
        {
            // All skills done
            skillHighlightIndex = -1;
            DialogueManager.Instance.ShowTutorialMessage(
                HighlightTutorialText("All skill diagnostics complete. Combat readiness confirmed."), defaultAvatar, tutorialSoundClips);
            Debug.Log("[Tutorial] All skill highlights complete!");
            
            // Mark queue as finished so CheckStepCompletion can advance the tutorial step
            skillQueueFinished = true;
        }
    }

    void EnableActionsForPractice(TutorialAction action)
    {
        if (playerRef == null) return;
        switch (action)
        {
            case TutorialAction.Dash:
                playerRef.allowedTutorialActions.Add("Dash");
                playerRef.allowedTutorialActions.Add("Move");
                break;
            case TutorialAction.Attack:
                playerRef.allowedTutorialActions.Add("Attack");
                playerRef.allowedTutorialActions.Add("SwitchForm");
                playerRef.allowedTutorialActions.Add("Move");
                break;
            case TutorialAction.WallSlide:
                playerRef.allowedTutorialActions.Add("WallSlide");
                playerRef.allowedTutorialActions.Add("Move");
                playerRef.allowedTutorialActions.Add("Jump");
                break;
            case TutorialAction.Melee:
                playerRef.allowedTutorialActions.Add("Melee");
                playerRef.allowedTutorialActions.Add("SwitchForm");
                playerRef.allowedTutorialActions.Add("Move");
                break;
            case TutorialAction.DoubleJump:
                playerRef.allowedTutorialActions.Add("Jump");
                playerRef.allowedTutorialActions.Add("Move");
                break;
            case TutorialAction.Overpower:
                playerRef.allowedTutorialActions.Add("Move");
                playerRef.allowedTutorialActions.Add("Jump");
                playerRef.allowedTutorialActions.Add("Attack");
                playerRef.allowedTutorialActions.Add("Melee");
                playerRef.allowedTutorialActions.Add("Dash");
                playerRef.allowedTutorialActions.Add("SwitchForm");
                break;
        }
    }

    IEnumerator WaitForAction(TutorialAction action)
    {
        bool actionDone = false;
        float timer = 0f;
        while (!actionDone)
        {
            switch (action)
            {
                case TutorialAction.Dash:
                    if (!playerRef.isAttackMode && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftShift)))
                        actionDone = true;
                    break;
                case TutorialAction.Attack:
                    if (playerRef.isAttackMode && IsFire2PressedOrHeld())
                        actionDone = true;
                    break;
                case TutorialAction.WallSlide:
                    if (playerRef != null && !playerRef.isAttackMode)
                    {
                        bool sliding = playerRef.GetComponent<Rigidbody2D>().linearVelocity.y < 0
                            && (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D));
                        if (sliding) { timer += Time.deltaTime; if (timer >= 0.3f) actionDone = true; }
                    }
                    break;
                case TutorialAction.Melee:
                    if (playerRef.isAttackMode && IsFire1PressedOrHeld())
                        actionDone = true;
                    break;
                case TutorialAction.DoubleJump:
                    if (Input.GetButtonDown("Jump"))
                    {
                        timer += 1f;
                        if (timer >= 2f) actionDone = true;
                    }
                    break;
                case TutorialAction.Overpower:
                    if (timer <= 0f)
                    {
                        if (Input.GetKeyDown(KeyCode.P))
                        {
                            timer = 1f;
                        }
                    }
                    else
                    {
                        PlayerOverpowerAbility opAbility = playerRef != null ? playerRef.GetComponent<PlayerOverpowerAbility>() : null;
                        bool overpowerActive = opAbility == null || opAbility.IsOverpoweredActive;
                        bool attackedInOverpower = playerRef != null
                            && playerRef.isAttackMode
                            && (IsFire1PressedOrHeld() || IsFire2PressedOrHeld());
                        if (overpowerActive && attackedInOverpower) actionDone = true;
                    }
                    break;
            }
            yield return null;
        }
    }

    IEnumerator PulseSkillNode(Transform nodeTransform)
    {
        Vector3 baseScale = nodeTransform.localScale;
        float pulseSpeed = 2.5f;
        float pulseAmount = 0.2f; // 20% scale variation
        
        while (true)
        {
            float scale = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount;
            nodeTransform.localScale = baseScale * scale;
            yield return null;
        }
    }

    void CreateHighlightArrow(Transform nodeTransform)
    {
        // Create container as child of the node's parent (Canvas space)
        skillHighlightArrow = new GameObject("TutorialSkillArrow");
        
        // Parent to the node's parent so it sits alongside the node in the skill tree
        skillHighlightArrow.transform.SetParent(nodeTransform.parent, false);
        
        RectTransform arrowRect = skillHighlightArrow.AddComponent<RectTransform>();
        
        // Position below the skill node
        Vector3 nodeLocalPos = nodeTransform.localPosition;
        arrowRect.localPosition = new Vector3(nodeLocalPos.x, nodeLocalPos.y - 140f, 0);
        arrowRect.sizeDelta = new Vector2(350f, 160f);

        // Arrow text "▲" pointing up
        GameObject arrowTextObj = new GameObject("ArrowSymbol");
        arrowTextObj.transform.SetParent(skillHighlightArrow.transform, false);
        RectTransform arrowTextRect = arrowTextObj.AddComponent<RectTransform>();
        arrowTextRect.anchoredPosition = new Vector2(0, 45f); // Slightly higher
        arrowTextRect.sizeDelta = new Vector2(80f, 80f);
        
        TextMeshProUGUI arrowTMP = arrowTextObj.AddComponent<TextMeshProUGUI>();
        arrowTMP.text = "▲";
        arrowTMP.fontSize = 42;
        arrowTMP.color = new Color(1f, 0.84f, 0f); // Gold (#FFD700)
        arrowTMP.alignment = TextAlignmentOptions.Center;
        arrowTMP.raycastTarget = false;
        
        // Add Outline to Arrow so it stands out
        Outline arrowOutline = arrowTextObj.AddComponent<Outline>();
        arrowOutline.effectColor = Color.black;
        arrowOutline.effectDistance = new Vector2(2, -2);

        // Instruction text
        GameObject instructionObj = new GameObject("InstructionText");
        instructionObj.transform.SetParent(skillHighlightArrow.transform, false);
        RectTransform instrRect = instructionObj.AddComponent<RectTransform>();
        instrRect.anchoredPosition = new Vector2(0, -20f);
        instrRect.sizeDelta = new Vector2(340f, 80f);
        
        TextMeshProUGUI instrTMP = instructionObj.AddComponent<TextMeshProUGUI>();
        // Use Rich Text for better styling
        instrTMP.text = "<size=120%><color=#FFD700><b>HOLD CLICK</b></color></size>\n<size=90%>to unlock skill</size>"; 
        instrTMP.fontSize = 24;
        instrTMP.color = Color.white;
        instrTMP.alignment = TextAlignmentOptions.Center;
        instrTMP.raycastTarget = false;
        
        // Add Shadow to Text
        Outline textShadow = instructionObj.AddComponent<Outline>();
        textShadow.effectColor = new Color(0,0,0,0.5f);
        textShadow.effectDistance = new Vector2(2, -2);

        // Add a nice background panel
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(skillHighlightArrow.transform, false);
        bgObj.transform.SetAsFirstSibling(); // Behind text
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchoredPosition = new Vector2(0, -10f); // Adjust center slightly lower
        bgRect.sizeDelta = new Vector2(300f, 110f); // Wider
        
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.12f, 1f); // Dark Slate/Black fully opaque
        bgImage.raycastTarget = false;
        
        // Add Gold Border to BG
        Outline bgBorder = bgObj.AddComponent<Outline>();
        bgBorder.effectColor = new Color(1f, 0.84f, 0f); // Gold
        bgBorder.effectDistance = new Vector2(3, -3); // Thicker border
        
        // Animate the arrow bobbing up and down
        StartCoroutine(BobArrow(arrowTextRect));
    }

    IEnumerator BobArrow(RectTransform arrowRect)
    {
        Vector2 basePos = arrowRect.anchoredPosition;
        float bobSpeed = 3f;
        float bobAmount = 8f;
        
        while (arrowRect != null)
        {
            float offset = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;
            arrowRect.anchoredPosition = basePos + new Vector2(0, offset);
            yield return null;
        }
    }


    // =====================================================
    // UI HIGHLIGHT (Powerups)
    // =====================================================

    void CreateUIHighlightArrow(RectTransform targetUI, string text)
    {
        ClearSkillHighlight(); // Ensure no previous arrow exists
        if (targetUI == null) return;

        // Create container as child of the UI element so it moves with it
        skillHighlightArrow = new GameObject("TutorialUIArrow");
        skillHighlightArrow.transform.SetParent(targetUI, false);
        
        RectTransform arrowRect = skillHighlightArrow.AddComponent<RectTransform>();
        
        // Position to the LEFT of the button (assuming vertical list or side panel)
        // Adjust based on your UI layout. If buttons are on right edge, arrow should be on left.
        arrowRect.anchoredPosition = new Vector2(-120f, 0); 
        arrowRect.sizeDelta = new Vector2(250f, 100f);

        // Arrow text "►" pointing right (towards button)
        GameObject arrowTextObj = new GameObject("ArrowSymbol");
        arrowTextObj.transform.SetParent(skillHighlightArrow.transform, false);
        RectTransform arrowTextRect = arrowTextObj.AddComponent<RectTransform>();
        arrowTextRect.anchoredPosition = new Vector2(60f, 0); 
        arrowTextRect.sizeDelta = new Vector2(60f, 60f);
        
        TextMeshProUGUI arrowTMP = arrowTextObj.AddComponent<TextMeshProUGUI>();
        arrowTMP.text = "►";
        arrowTMP.fontSize = 36;
        arrowTMP.color = new Color(1f, 0.84f, 0f); // Gold
        arrowTMP.alignment = TextAlignmentOptions.Center;
        arrowTMP.raycastTarget = false;
        
        Outline arrowOutline = arrowTextObj.AddComponent<Outline>();
        arrowOutline.effectColor = Color.black;
        arrowOutline.effectDistance = new Vector2(2, -2);

        // Instruction text
        GameObject instructionObj = new GameObject("InstructionText");
        instructionObj.transform.SetParent(skillHighlightArrow.transform, false);
        RectTransform instrRect = instructionObj.AddComponent<RectTransform>();
        instrRect.anchoredPosition = new Vector2(-60f, 0f);
        instrRect.sizeDelta = new Vector2(200f, 80f);
        
        TextMeshProUGUI instrTMP = instructionObj.AddComponent<TextMeshProUGUI>();
        instrTMP.text = $"<color=#FFD700><b>{text}</b></color>"; 
        instrTMP.fontSize = 20;
        instrTMP.color = Color.white;
        instrTMP.alignment = TextAlignmentOptions.Right;
        instrTMP.raycastTarget = false;
        
        Outline textShadow = instructionObj.AddComponent<Outline>();
        textShadow.effectColor = new Color(0,0,0,0.5f);
        textShadow.effectDistance = new Vector2(1, -1);

        // Background Panel
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(skillHighlightArrow.transform, false);
        bgObj.transform.SetAsFirstSibling();
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchoredPosition = new Vector2(-30f, 0);
        bgRect.sizeDelta = new Vector2(240f, 60f);
        
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.12f, 0.9f);
        bgImage.raycastTarget = false;
        
        Outline bgBorder = bgObj.AddComponent<Outline>();
        bgBorder.effectColor = new Color(1f, 0.84f, 0f); // Gold
        bgBorder.effectDistance = new Vector2(2, -2);
        
        // Horizontal Bobbing
        StartCoroutine(BobArrowHorizontal(arrowRect));
    }

    IEnumerator BobArrowHorizontal(RectTransform arrowRect)
    {
        Vector2 basePos = arrowRect.anchoredPosition;
        float bobSpeed = 4f;
        float bobAmount = 10f;
        
        while (arrowRect != null)
        {
            float offset = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;
            arrowRect.anchoredPosition = basePos + new Vector2(offset, 0);
            yield return null;
        }
    }

    // =====================================================
    // UI PULSE (Powerups)
    // =====================================================

    Coroutine currentPulseRoutine;

    void StartUIPulse(RectTransform targetUI)
    {
        if (targetUI == null) return;
        
        // Stop previous if any
        if (currentPulseRoutine != null) StopCoroutine(currentPulseRoutine);
        
        currentPulseRoutine = StartCoroutine(PulseUIElement(targetUI));
    }

    void StopUIPulse()
    {
        if (currentPulseRoutine != null) 
        {
            StopCoroutine(currentPulseRoutine);
            currentPulseRoutine = null;
        }
        
        // Also reset scale of any pulsing elements if possible?
        // Note: For simplicity, the coroutine handles reset when it finishes, 
        // but if we stop it manually, we might leave it scaled.
        // Ideally we'd track the target too, but for this tutorial flow it's acceptable.
    }

    IEnumerator PulseUIElement(RectTransform target)
    {
        Vector3 originalScale = Vector3.one; 
        float speed = 0.4f;
        float magnitude = 0.2f; // Scale up to 1.2
        
        while (target != null)
        {
            float scale = 1f + Mathf.PingPong(Time.unscaledTime * speed, magnitude);
            target.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        if (target != null) target.localScale = originalScale;
    }
}
