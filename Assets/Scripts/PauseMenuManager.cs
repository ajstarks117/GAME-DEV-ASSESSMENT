using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class PauseMenuManager : MonoBehaviour
{
    public static PauseMenuManager Instance;
    public static bool IsPaused = false;

    [Header("Main References (Set by Generator)")]
    public GameObject pauseMenuRoot;

    [Header("Panel Slide Transition")]
    public RectTransform leftPanelRect;
    public RectTransform rightViewportRect;
    public float panelSlideSpeed = 12f;
    public float leftSlideDistance = 400f;
    public float rightSlideDistance = 700f;

    // Transition state
    private enum TransitionState { Idle, Opening, Closing }
    private TransitionState transitionState = TransitionState.Idle;
    private Vector2 leftPanelOriginalPos;
    private Vector2 rightViewportOriginalPos;
    private bool panelRefsFound = false;
    private float closeThreshold = 2f; // pixels from target to snap
    private GameObject menuContainer; // hidden instantly on close so its background doesn't linger
    private GameObject menuBorder;    // border sibling — also hidden instantly on close
    private Image pauseRootImage;     // black overlay on PauseMenuRoot — disabled instantly on close

    [Header("Settings Navigation (Set by Generator)")]
    public RectTransform rightPanelContainer;
    public float pageWidth = 590f;
    public float settingsSlideSpeed = 10f;
    private int targetPageIndex = 0;

    [Header("Nav Button Highlight")]
    public Button[] navButtons;
    public Color navActiveColor = new Color(0.45f, 0.35f, 0.25f, 1f);
    public Color navInactiveColor = new Color(0.25f, 0.2f, 0.15f, 1f);

    [Header("HUD Transitions")]
    public float hudSlideDistance = 500f;
    public float hudSlideSpeed = 8f;

    // HUD References (Found dynamically each scene)
    private RectTransform barContainer;
    private RectTransform formUI;
    private Vector2 barContainerOriginalPos;
    private Vector2 formUIOriginalPos;
    private bool hudFound = false;

    [Header("Configuration")]
    public List<string> blockedScenes = new List<string> { "MainMenu", "Lore" };

    [Header("Action Buttons (Set by Generator)")]
    public Button almanacButton;
    public Button resumeButton;
    public Button tutorialButton;
    public Button quitButton;

    [Header("Volume (Set by Generator)")]
    public Slider volumeSlider;
    public TMPro.TextMeshProUGUI volumeValueText;

    // ── Color Theme ───────────────────────────────────────────────
    [Header("Color Theme (edit & hit Apply Theme)")]
    [SerializeField] Color themeTextColor       = new Color(0.90f, 0.35f, 0.55f, 1f); // pink
    [SerializeField] Color themeTitleColor      = new Color(0.88f, 0.20f, 0.45f, 1f); // deep pink
    [SerializeField] Color themeButtonColor     = new Color(0.72f, 0.62f, 0.45f, 1f); // button fill
    [SerializeField] Color themeButtonOutline   = new Color(0.30f, 0.20f, 0.12f, 1f); // button border
    [SerializeField] Color themeCheckboxBg      = new Color(0.70f, 0.60f, 0.43f, 1f); // checkbox bg
    [SerializeField] Color themeCheckboxCheck   = new Color(0.25f, 0.50f, 0.60f, 1f); // checkmark
    [SerializeField] Color themeSliderBg        = new Color(0.65f, 0.55f, 0.40f, 1f); // slider track
    [SerializeField] Color themeSliderFill      = new Color(0.25f, 0.50f, 0.60f, 1f); // slider fill
    [SerializeField] Color themeSliderHandle    = new Color(0.20f, 0.15f, 0.10f, 1f); // slider handle
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this); // Destroy component only, not the parent Canvases prefab
            return;
        }
        Instance = this;

        // DontDestroyOnLoad is handled by PersistAcrossScenes on the parent prefab root.
        // Subscribe to sceneLoaded so we can re-find HUD elements in new scenes.
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    void Start()
    {
        // Guarantee unpaused state on scene load (fixes bug where level starts stuck)
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        
        // Also reset the other PauseManager script if it was left paused
        if (PauseManager.IsPaused)
        {
            PauseManager.Resume();
        }

        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        FindHUDElements();
        CachePanelPositions();
        WireButtons();
        ApplyTheme();
    }
    // ── Theme Application ─────────────────────────────────────────
    [ContextMenu("Apply Theme")]
    public void ApplyTheme()
    {
        if (pauseMenuRoot == null) return;

        // --- All TMP text ---
        foreach (var tmp in pauseMenuRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            // Titles: objects named "Title", "PauseTitle", "SettingsLabel"
            string n = tmp.gameObject.name;
            if (n == "PauseTitle" || n == "Title")
                tmp.color = themeTitleColor;
            else
                tmp.color = themeTextColor;
        }

        // --- Nav & action buttons (Inner fill image) ---
        if (navButtons != null)
        {
            foreach (var btn in navButtons)
            {
                if (btn == null) continue;
                ApplyButtonColors(btn.transform);
            }
        }
        // Also cover action buttons (Resume / Tutorial / Quit)
        foreach (string btnName in new[]{ "Btn_RESUME","Btn_TUTORIAL","Btn_QUIT","Btn_SAVE","Btn_RESET",
                                          "Btn_DISPLAY","Btn_AUDIO","Btn_VIDEO","Btn_CONTROLS" })
        {
            var t = FindDeep(pauseMenuRoot.transform, btnName);
            if (t != null) ApplyButtonColors(t);
        }

        // --- Sliders ---
        foreach (var slider in pauseMenuRoot.GetComponentsInChildren<Slider>(true))
        {
            // Background track
            var bg = slider.transform.Find("Background");
            if (bg) { var img = bg.GetComponent<Image>(); if (img) img.color = themeSliderBg; }
            // Fill
            if (slider.fillRect) { var img = slider.fillRect.GetComponent<Image>(); if (img) img.color = themeSliderFill; }
            // Handle
            if (slider.handleRect) { var img = slider.handleRect.GetComponent<Image>(); if (img) img.color = themeSliderHandle; }
        }

        // --- Checkboxes (objects named "YesCheckbox" / "NoCheckbox" or anything with a child "Check") ---
        foreach (var go in FindAllDeep(pauseMenuRoot.transform, "YesCheckbox"))
            ApplyCheckboxColors(go);
        foreach (var go in FindAllDeep(pauseMenuRoot.transform, "NoCheckbox"))
            ApplyCheckboxColors(go);

        Debug.Log("[PauseMenuManager] Theme applied.");
    }

    void ApplyButtonColors(Transform btnRoot)
    {
        // Outer border image
        var outerImg = btnRoot.GetComponent<Image>();
        if (outerImg) outerImg.color = themeButtonOutline;
        // Inner fill image
        var inner = btnRoot.Find("Inner");
        if (inner) { var img = inner.GetComponent<Image>(); if (img) img.color = themeButtonColor; }
    }

    void ApplyCheckboxColors(Transform cbRoot)
    {
        var bg = cbRoot.GetComponent<Image>();
        if (bg) bg.color = themeCheckboxBg;
        var check = cbRoot.Find("Check");
        if (check) { var img = check.GetComponent<Image>(); if (img) img.color = themeCheckboxCheck; }
    }

    // Recursive find by name (first match)
    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform c in root)
        { var r = FindDeep(c, name); if (r) return r; }
        return null;
    }
    // All matches
    static List<Transform> FindAllDeep(Transform root, string name)
    {
        var list = new List<Transform>();
        CollectDeep(root, name, list);
        return list;
    }
    static void CollectDeep(Transform root, string name, List<Transform> list)
    {
        if (root.name == name) list.Add(root);
        foreach (Transform c in root) CollectDeep(c, name, list);
    }

    void CachePanelPositions()
    {
        panelRefsFound = false;

        // If not assigned, try to find them dynamically
        if (pauseMenuRoot != null)
        {
            pauseRootImage = pauseMenuRoot.GetComponent<Image>();

            Transform mc = pauseMenuRoot.transform.Find("MenuContainer");
            if (mc != null) menuContainer = mc.gameObject;

            Transform mb = pauseMenuRoot.transform.Find("MenuBorder");
            if (mb != null) menuBorder = mb.gameObject;

            if (leftPanelRect == null)
            {
                Transform lp = pauseMenuRoot.transform.Find("MenuContainer/LeftPanel");
                if (lp != null) leftPanelRect = lp.GetComponent<RectTransform>();
            }
            if (rightViewportRect == null)
            {
                Transform rv = pauseMenuRoot.transform.Find("MenuContainer/RightViewport");
                if (rv != null) rightViewportRect = rv.GetComponent<RectTransform>();
            }
        }

        if (leftPanelRect != null)
        {
            leftPanelOriginalPos = leftPanelRect.anchoredPosition;
            panelRefsFound = true;
        }
        if (rightViewportRect != null)
        {
            rightViewportOriginalPos = rightViewportRect.anchoredPosition;
            panelRefsFound = true;
        }
    }

    void WireButtons()
    {
        // Wire nav buttons → ShowPage(i)
        if (navButtons != null)
        {
            for (int i = 0; i < navButtons.Length; i++)
            {
                if (navButtons[i] == null) continue;
                int pageIndex = i; // capture for closure
                navButtons[i].onClick.AddListener(() => ShowPage(pageIndex));
            }
        }

        // Wire action buttons
        if (almanacButton != null) almanacButton.onClick.AddListener(() => Resume()); // Almanac is page 0
        if (resumeButton != null) resumeButton.onClick.AddListener(() => Resume());
        if (tutorialButton != null) tutorialButton.onClick.AddListener(() => LoadTutorial());
        if (quitButton != null) quitButton.onClick.AddListener(() => QuitGame());

        // Wire volume slider
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.AddListener((val) =>
            {
                SetVolume(val);
                if (volumeValueText != null)
                    volumeValueText.text = Mathf.RoundToInt(val * 100f) + "%";
            });
            volumeSlider.value = 1f;
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindHUDElements();
        Resume();
    }
    void FindHUDElements()
    {
        hudFound = false;

        GameObject barObj = GameObject.Find("BarContainer");
        if (barObj != null)
        {
            barContainer = barObj.GetComponent<RectTransform>();
            barContainerOriginalPos = barContainer.anchoredPosition;
        }
        else
        {
            barContainer = null;
        }

        GameObject formObj = GameObject.Find("FormUI");
        if (formObj != null)
        {
            formUI = formObj.GetComponent<RectTransform>();
            formUIOriginalPos = formUI.anchoredPosition;
        }
        else
        {
            formUI = null;
        }

        hudFound = (barContainer != null || formUI != null);
    }
    public void EscapePressed()
    {
        // This can be called by other scripts to trigger the same logic as pressing Escape
        if (transitionState != TransitionState.Idle) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) return;

        if (IsPaused) Resume();
        else Pause();
    }
    void Update()
    {
        // Scene Blocking
        string currentScene = SceneManager.GetActiveScene().name;
        if (blockedScenes.Contains(currentScene) && currentScene != "Tutorial")
        {
            if (IsPaused) Resume();
            return;
        }

        // Input Handling
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Don't allow input during transitions
            if (transitionState != TransitionState.Idle) return;

            // Don't pause if dialogue is open
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) return;

            // Don't open pause menu if skill tree is open — let it close first
            if (!IsPaused && SkillTreeController.Instance != null && SkillTreeController.Instance.IsOpen) return;

            if (IsPaused) Resume();
            else Pause();
        }

        // Panel slide transitions
        AnimatePanelTransition();

        // Settings Page Slide (smooth, uses unscaled time so it works when paused)
        if (rightPanelContainer != null)
        {
            float targetX = -1f * targetPageIndex * pageWidth;
            Vector2 currentPos = rightPanelContainer.anchoredPosition;
            float newX = Mathf.Lerp(currentPos.x, targetX, Time.unscaledDeltaTime * settingsSlideSpeed);
            rightPanelContainer.anchoredPosition = new Vector2(newX, currentPos.y);
        }

        // HUD Slide
        AnimateHUD();
    }

    void AnimatePanelTransition()
    {
        if (!panelRefsFound || transitionState == TransitionState.Idle) return;

        float dt = Time.unscaledDeltaTime;
        bool leftDone = true;
        bool rightDone = true;

        if (transitionState == TransitionState.Opening)
        {
            // Left panel slides in from the left → to original position
            if (leftPanelRect != null)
            {
                float targetX = leftPanelOriginalPos.x;
                float newX = Mathf.Lerp(leftPanelRect.anchoredPosition.x, targetX, dt * panelSlideSpeed);
                leftPanelRect.anchoredPosition = new Vector2(newX, leftPanelRect.anchoredPosition.y);
                leftDone = Mathf.Abs(newX - targetX) < closeThreshold;
            }

            // Right viewport slides in from the right → to original position
            if (rightViewportRect != null)
            {
                float targetX = rightViewportOriginalPos.x;
                float newX = Mathf.Lerp(rightViewportRect.anchoredPosition.x, targetX, dt * panelSlideSpeed);
                rightViewportRect.anchoredPosition = new Vector2(newX, rightViewportRect.anchoredPosition.y);
                rightDone = Mathf.Abs(newX - targetX) < closeThreshold;
            }

            // Snap when close enough
            if (leftDone && rightDone)
            {
                if (leftPanelRect != null) leftPanelRect.anchoredPosition = leftPanelOriginalPos;
                if (rightViewportRect != null) rightViewportRect.anchoredPosition = rightViewportOriginalPos;
                transitionState = TransitionState.Idle;
            }
        }
        else if (transitionState == TransitionState.Closing)
        {
            // Left panel slides out to the left
            if (leftPanelRect != null)
            {
                float targetX = leftPanelOriginalPos.x - leftSlideDistance;
                float newX = Mathf.Lerp(leftPanelRect.anchoredPosition.x, targetX, dt * panelSlideSpeed);
                leftPanelRect.anchoredPosition = new Vector2(newX, leftPanelRect.anchoredPosition.y);
                leftDone = Mathf.Abs(newX - targetX) < closeThreshold;
            }

            // Right viewport slides out to the right
            if (rightViewportRect != null)
            {
                float targetX = rightViewportOriginalPos.x + rightSlideDistance;
                float newX = Mathf.Lerp(rightViewportRect.anchoredPosition.x, targetX, dt * panelSlideSpeed);
                rightViewportRect.anchoredPosition = new Vector2(newX, rightViewportRect.anchoredPosition.y);
                rightDone = Mathf.Abs(newX - targetX) < closeThreshold;
            }

            // When fully off-screen, hide everything
            if (leftDone && rightDone)
            {
                if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
                Time.timeScale = 1f;
                transitionState = TransitionState.Idle;
            }
        }
    }
    void AnimateHUD()
    {
        if (!hudFound) return;

        float targetOffsetX = IsPaused ? -hudSlideDistance : 0f;

        if (barContainer != null)
        {
            float targetX = barContainerOriginalPos.x + targetOffsetX;
            float newX = Mathf.Lerp(barContainer.anchoredPosition.x, targetX, Time.unscaledDeltaTime * hudSlideSpeed);
            barContainer.anchoredPosition = new Vector2(newX, barContainer.anchoredPosition.y);
        }

        if (formUI != null)
        {
            float targetX = formUIOriginalPos.x + targetOffsetX;
            float newX = Mathf.Lerp(formUI.anchoredPosition.x, targetX, Time.unscaledDeltaTime * hudSlideSpeed);
            formUI.anchoredPosition = new Vector2(newX, formUI.anchoredPosition.y);
        }
    }

    // ============================================
    // Public Methods
    // ============================================

    public void ShowPage(int index)
    {
        targetPageIndex = index;
        UpdateNavHighlight(index);
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;

        ShowPage(0);

        // Re-enable everything (were hidden on last close)
        if (pauseRootImage != null) pauseRootImage.enabled = true;
        if (menuContainer != null) menuContainer.SetActive(true);
        if (menuBorder != null) menuBorder.SetActive(true);

        // Set panels to off-screen positions before showing
        if (panelRefsFound)
        {
            if (leftPanelRect != null)
                leftPanelRect.anchoredPosition = new Vector2(leftPanelOriginalPos.x - leftSlideDistance, leftPanelOriginalPos.y);
            if (rightViewportRect != null)
                rightViewportRect.anchoredPosition = new Vector2(rightViewportOriginalPos.x + rightSlideDistance, rightViewportOriginalPos.y);
        }

        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(true);

        transitionState = TransitionState.Opening;
    }

    public void Resume()
    {
        IsPaused = false;

        // Hide everything instantly so nothing lingers while panels slide out
        if (pauseRootImage != null) pauseRootImage.enabled = false;
        if (menuContainer != null) menuContainer.SetActive(false);
        if (menuBorder != null) menuBorder.SetActive(false);

        if (panelRefsFound && pauseMenuRoot != null && pauseMenuRoot.activeSelf)
        {
            transitionState = TransitionState.Closing;
        }
        else
        {
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
            Time.timeScale = 1f;
        }
    }

    public void LoadTutorial()
    {
        // Force close immediately for scene transition
        IsPaused = false;
        transitionState = TransitionState.Idle;
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        Time.timeScale = 1f;

        if (LevelLoader.Instance != null) LevelLoader.Instance.LoadScene("Tutorial");
        else SceneManager.LoadScene("Tutorial");
    }

    public void QuitGame()
    {
        Debug.Log("[PauseMenuManager] Quit requested.");
        Application.Quit();
    }

    public void SetVolume(float volume)
    {
        if (MusicManager.instance != null) MusicManager.instance.SetVolume(volume);
    }

    // ============================================
    // Nav Highlight
    // ============================================

    void UpdateNavHighlight(int activeIndex)
    {
        if (navButtons == null) return;
        for (int i = 0; i < navButtons.Length; i++)
        {
            if (navButtons[i] == null) continue;
            // Target the "Inner" child image (button's fill), not the outer border
            Transform inner = navButtons[i].transform.Find("Inner");
            Image img = inner != null ? inner.GetComponent<Image>() : navButtons[i].GetComponent<Image>();
            if (img != null)
            {
                img.color = (i == activeIndex) ? navActiveColor : navInactiveColor;
            }
        }
    }
}
