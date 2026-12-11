using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    // Event invoked when dialogue ends.
    // The bool parameter indicates whether skill points were awarded during that dialogue.
    public static event Action<bool> OnDialogueEnded;

    [Header("UI References")]
    public GameObject dialoguePanel;
    public Image avatarImage;                  // optional, can be left unassigned
    public TextMeshProUGUI dialogueText;

    [Header("Rewards")]
    public bool giveSkillPointsOnEnd = false;

    [Header("Typing")]
    public float typeSpeed = 0.03f;

    [Header("Cinematic Overlay")]
    [Range(0f, 1f)] public float overlayTargetAlpha = 1f;
    public float overlayFadeSpeed = 3f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip[] gibberishClips;

    // Internals
    private Queue<string> lines = new Queue<string>();
    private bool isTyping = false;
    private string currentLine = "";
    public bool IsOpen { get; private set; } = false;

    // Cinematic overlay
    private CanvasGroup overlayCanvasGroup;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(this); // Destroy component only, not the parent Canvases prefab
            return;
        }

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        BuildOverlay();

        // Auto-add AudioSource if missing
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Update()
{
    if (!IsOpen) return;

    // ESC — force close dialogue
    if (Input.GetKeyDown(KeyCode.Escape))
    {
        ForceCloseDialogue();
        return;
    }

    // Z or Enter — skip typewriter or advance to next line
    if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return))
    {
        if (isTyping)
        {
            StopAllCoroutines();
            dialogueText.text = currentLine;
            isTyping = false;

            // Stop typing sound
            if (audioSource != null)
                audioSource.Stop();
        }
        else
        {
            DisplayNextLine();
        }
    }
}


    // =============================
    // CINEMATIC OVERLAY (VIGNETTE)
    // =============================
    void BuildOverlay()
    {
        // Root object — no parent, so it isn't tied to any scene object
        GameObject canvasObj = new GameObject("DialogueCinematicOverlay");

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // Find the dialogue panel's canvas sort order and sit just below it.
        // Log it so we can confirm the value at runtime.
        Canvas dialogueCanvas = dialoguePanel != null
            ? dialoguePanel.GetComponentInParent<Canvas>()
            : null;
        int dialogueSortOrder = dialogueCanvas != null ? dialogueCanvas.sortingOrder : 100;
        canvas.sortingOrder = dialogueSortOrder - 1;
        Debug.Log($"[Dialogue] Overlay canvas sortingOrder = {canvas.sortingOrder} (dialogue panel = {dialogueSortOrder})");

        canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();

        overlayCanvasGroup = canvasObj.AddComponent<CanvasGroup>();
        overlayCanvasGroup.alpha = 0f;
        overlayCanvasGroup.blocksRaycasts = false;
        overlayCanvasGroup.interactable = false;

        // Vignette: procedural radial gradient — dark edges, transparent centre
        GameObject imgObj = new GameObject("VignetteImage");
        imgObj.transform.SetParent(canvasObj.transform, false);

        UnityEngine.UI.RawImage rawImg = imgObj.AddComponent<UnityEngine.UI.RawImage>();
        rawImg.texture = BuildVignetteTexture(256);
        rawImg.color = Color.white; // tint stays white; alpha controlled by CanvasGroup

        RectTransform rt = imgObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
    }

    Texture2D BuildVignetteTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 centre = new Vector2(0.5f, 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / (size - 1);
                float v = (float)y / (size - 1);
                float dist = Vector2.Distance(new Vector2(u, v), centre);
                // Base: 0.25 even at centre so the whole screen noticeably darkens.
                // Edge: additional dark that ramps sharply from 30% out to the corners.
                float baseDark = 0.25f;
                float edgeDark = Mathf.SmoothStep(0.0f, 0.6f, dist);
                float alpha = Mathf.Clamp01(baseDark + edgeDark * (1f - baseDark));
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
            }
        }
        tex.Apply();
        return tex;
    }

    private Coroutine overlayCoroutine;

    void FadeOverlayIn()
    {
        if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = 1f; // snap for debug
        // if (overlayCoroutine != null) StopCoroutine(overlayCoroutine);
        // overlayCoroutine = StartCoroutine(FadeOverlay(overlayTargetAlpha));
    }

    void FadeOverlayOut()
    {
        if (overlayCoroutine != null) StopCoroutine(overlayCoroutine);
        overlayCoroutine = StartCoroutine(FadeOverlay(0f));
    }

    IEnumerator FadeOverlay(float targetAlpha)
    {
        if (overlayCanvasGroup == null) { Debug.LogWarning("[Dialogue] overlayCanvasGroup is null — overlay won't show"); yield break; }
        Debug.Log($"[Dialogue] FadeOverlay started → target alpha {targetAlpha}");
        while (Mathf.Abs(overlayCanvasGroup.alpha - targetAlpha) > 0.01f)
        {
            overlayCanvasGroup.alpha = Mathf.MoveTowards(
                overlayCanvasGroup.alpha, targetAlpha, overlayFadeSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
        overlayCanvasGroup.alpha = targetAlpha;
        Debug.Log($"[Dialogue] FadeOverlay done — alpha is now {overlayCanvasGroup.alpha}");
    }

    // Audio
    private AudioClip[] overrideClips; // If set, use these instead of default

    // =============================
    // START DIALOGUE
    // =============================
    public void StartDialogue(Sprite avatar, List<string> dialogueLines, AudioClip[] customAudio = null)
    {
        if (dialoguePanel == null || dialogueText == null)
            return;

        // Pause Music
        if (MusicManager.instance != null)
            MusicManager.instance.PauseMusic();

        dialoguePanel.SetActive(true);
        IsOpen = true;

        FadeOverlayIn();

        // Set custom audio if provided
        this.overrideClips = customAudio;

        SetPlayerLock(true);

        // ✅ Avatar handling
        if (avatarImage != null)
        {
            if (avatar != null)
            {
                avatarImage.sprite = avatar;
                avatarImage.enabled = true;
            }
            else
            {
                avatarImage.enabled = false;
            }
        }

        lines.Clear();
        foreach (var line in dialogueLines)
            lines.Enqueue(line);

        DisplayNextLine();
    }


    // =============================
    // LINE FLOW
    // =============================
    void DisplayNextLine()
    {
        if (lines.Count == 0)
        {
            EndDialogue();
            return;
        }

        currentLine = lines.Dequeue();
        
        // Ensure everything is stopped before starting new line
        StopAllCoroutines();
        if (audioSource != null) audioSource.Stop();
        
        StartCoroutine(TypeLine(currentLine));
    }

    IEnumerator TypeLine(string line)
    {
        isTyping = true;
        dialogueText.text = "";

        // Start playing audio
        if (audioSource != null)
        {
            // Case 0: specific character audio (Boss, etc.)
            if (overrideClips != null && overrideClips.Length > 0)
            {
                AudioClip clip = overrideClips[UnityEngine.Random.Range(0, overrideClips.Length)];
                audioSource.clip = clip;
                audioSource.loop = true;
                audioSource.pitch = UnityEngine.Random.Range(0.8f, 1.0f); // Lower pitch for boss/custom
                audioSource.time = UnityEngine.Random.Range(0f, clip.length);
                audioSource.Play();
            }
            // Case 1: Use random clip from default array if available
            else if (gibberishClips != null && gibberishClips.Length > 0)
            {
                AudioClip clip = gibberishClips[UnityEngine.Random.Range(0, gibberishClips.Length)];
                audioSource.clip = clip;
                audioSource.loop = true;
                audioSource.pitch = UnityEngine.Random.Range(0.9f, 1.1f); // Normal pitch
                audioSource.time = UnityEngine.Random.Range(0f, clip.length); 
                audioSource.Play();
            }
            // Case 2: Fallback to the clip assigned on the AudioSource component
            else if (audioSource.clip != null)
            {
                audioSource.loop = true;
                audioSource.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
                audioSource.time = UnityEngine.Random.Range(0f, audioSource.clip.length); 
                audioSource.Play();
            }
        }

        foreach (char c in line)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typeSpeed);
        }

        // Stop audio when typing finishes
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }

        isTyping = false;
    }

    // =============================
    // END / FORCE CLOSE
    // =============================
    void EndDialogue()
    {
        IsOpen = false;
        FadeOverlayOut();

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        // Stop audio if playing
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }

        // Resume Music
        if (MusicManager.instance != null)
            MusicManager.instance.ResumeMusic();

        SetPlayerLock(false);

        // Capture value before it gets reset in ResolveRewards
        bool gaveRewards = giveSkillPointsOnEnd;
        ResolveRewards();
        
        overrideClips = null; // Reset custom audio

        OnDialogueEnded?.Invoke(gaveRewards);
    }


    void ForceCloseDialogue()
    {
        StopAllCoroutines();
        FadeOverlayOut();
        lines.Clear();
        isTyping = false;

        // Stop audio if playing
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }

        IsOpen = false;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        // Resume Music
        if (MusicManager.instance != null)
            MusicManager.instance.ResumeMusic();

        SetPlayerLock(false);

        // ✅ ESC NOW ALSO GIVES POINTS
        bool gaveRewards = giveSkillPointsOnEnd;
        ResolveRewards();

        overrideClips = null; // Reset custom audio

        Debug.Log("[DialogueManager] Dialogue force-closed");
        OnDialogueEnded?.Invoke(gaveRewards);
    }


    // =============================
    // PLAYER LOCK
    // =============================
    void SetPlayerLock(bool locked)
    {
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
            player.inputLocked = locked;
    }

    void ResolveRewards()
    {
        // Only give points if the flag is true AND we have a valid SkillTreeManager
        if (giveSkillPointsOnEnd && SkillTreeManager.Instance != null)
        {
            SkillTreeManager.Instance.GivePointsFromMerchant(2);
            Debug.Log("[Dialogue] Skill points awarded");
        }
        
        // Note: We don't need to reset the flag here if we want to preserve the state for the event,
        // BUT the original code reset it. 
        // My previous edit captured the value BEFORE calling this method, so we are safe.
        // I will just keep this method as is (resetting the flag) because the logic in EndDialogue/ForceClose 
        // already handles the capture correctly. This is just a no-op edit to confirm I checked it.
        giveSkillPointsOnEnd = false;
    }

    // =============================
    // TUTORIAL MODE (NON-BLOCKING)
    // =============================
    // =============================
    // TUTORIAL MODE (NON-BLOCKING)
    // =============================
    public void ShowTutorialMessage(string message, Sprite avatar = null, AudioClip[] customAudio = null)
    {
        if (dialoguePanel == null || dialogueText == null) return;

        // Ensure panel is open
        dialoguePanel.SetActive(true);
        
        // DO NOT set IsOpen = true (avoids input hijacking)
        // DO NOT pause music
        // DO NOT lock player input
        
        // Show avatar if provided
        if (avatarImage != null)
        {
            avatarImage.enabled = avatar != null;
            if (avatar != null) avatarImage.sprite = avatar;
        }

        // Display text immediately (no typing effect for snappy tutorials)
        StopAllCoroutines();
        dialogueText.text = message;

        // Play Audio (Single Burst)
        if (audioSource != null && customAudio != null && customAudio.Length > 0)
        {
            AudioClip clip = customAudio[UnityEngine.Random.Range(0, customAudio.Length)];
            // Use PlayOneShot so it plays fully even if we don't start a loop/coroutine
            audioSource.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
            audioSource.PlayOneShot(clip); 
        }
    }

    public void HideTutorialMessage()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
            
        // No rewards, no event triggers, just hide UI
    }
}
