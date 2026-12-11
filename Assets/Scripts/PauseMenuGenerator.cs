using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// USE-AND-THROW: Attach this to any GameObject in the scene.
/// In the Inspector, right-click this component → "Generate Pause Menu".
/// It creates the full UI hierarchy as SCENE OBJECTS you can edit.
/// After generating, delete this component — the pause menu works on its own.
/// </summary>
public class PauseMenuGenerator : MonoBehaviour
{
    // ============================================
    // Layout Constants
    // ============================================
    private const float CANVAS_REF_WIDTH = 1920f;
    private const float CANVAS_REF_HEIGHT = 1080f;

    private const float MENU_WIDTH = 900f;
    private const float MENU_HEIGHT = 580f;

    private const float LEFT_PANEL_WIDTH = 270f;
    private const float PAGE_WIDTH = 630f; // MENU_WIDTH - LEFT_PANEL_WIDTH

    private const float NAV_BUTTON_HEIGHT = 44f;
    private const float NAV_BUTTON_SPACING = 8f;

    private const float ACTION_BUTTON_HEIGHT = 40f;
    private const float ACTION_BUTTON_SPACING = 6f;

    private const float ROW_HEIGHT = 28f;
    private const float ROW_SPACING = 8f;
    private const float SECTION_SPACING = 18f;

    private const float SLIDER_HEIGHT = 22f;
    private const float SELECTOR_HEIGHT = 28f;
    private const float KEYBIND_BOX_SIZE = 36f;
    private const float CHECKBOX_SIZE = 28f;

    private const float SAVE_RESET_BTN_WIDTH = 140f;
    private const float SAVE_RESET_BTN_HEIGHT = 38f;

    private const int TITLE_FONT_SIZE = 28;
    private const int LABEL_FONT_SIZE = 18;
    private const int VALUE_FONT_SIZE = 16;
    private const int BTN_FONT_SIZE = 18;

    // ============================================
    // Colors -- edit in Inspector BEFORE generating
    // ============================================
    [Header("Background / Panel Colors")]
    [SerializeField] private Color overlayColor       = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private Color menuBgColor        = new Color(0.82f, 0.72f, 0.55f, 1f);
    [SerializeField] private Color leftPanelColor     = new Color(0.78f, 0.68f, 0.5f, 1f);
    [SerializeField] private Color borderColor        = new Color(0.35f, 0.15f, 0.12f, 1f);
    [SerializeField] private Color pageBgColor        = new Color(0.82f, 0.72f, 0.55f, 1f);

    [Header("Text Colors")]
    [SerializeField] private Color textColor          = new Color(0.90f, 0.35f, 0.55f, 1f);   // Pink
    [SerializeField] private Color titleColor         = new Color(0.88f, 0.20f, 0.45f, 1f);   // Deeper pink
    [SerializeField] private Color arrowColor         = new Color(0.90f, 0.35f, 0.55f, 1f);   // Pink arrows

    [Header("Button Colors")]
    [SerializeField] private Color navActiveColor     = new Color(0.72f, 0.62f, 0.45f, 1f);
    [SerializeField] private Color navInactiveColor   = new Color(0.75f, 0.65f, 0.48f, 1f);
    [SerializeField] private Color btnOutlineColor    = new Color(0.3f, 0.2f, 0.12f, 1f);
    [SerializeField] private Color actionBtnColor     = new Color(0.72f, 0.62f, 0.44f, 1f);

    [Header("Slider Colors")]
    [SerializeField] private Color sliderBgColor      = new Color(0.65f, 0.55f, 0.4f, 1f);
    [SerializeField] private Color sliderFillColor    = new Color(0.25f, 0.5f, 0.6f, 1f);
    [SerializeField] private Color sliderHandleColor  = new Color(0.2f, 0.15f, 0.1f, 1f);

    [Header("Checkbox Colors")]
    [SerializeField] private Color checkboxBgColor    = new Color(0.7f, 0.6f, 0.43f, 1f);
    [SerializeField] private Color checkboxCheckColor = new Color(0.25f, 0.5f, 0.6f, 1f);
    [SerializeField] private Color keybindBoxColor    = new Color(0.7f, 0.6f, 0.43f, 1f);

    // ============================================
    // ENTRY POINT
    // ============================================
    [ContextMenu("Generate Pause Menu")]
    public void GeneratePauseMenu()
    {
        if (GameObject.Find("PauseMenu_Canvas") != null)
        {
            Debug.LogWarning("[PauseMenuGenerator] 'PauseMenu_Canvas' already exists! Delete it first to regenerate.");
            return;
        }

        // Find or create PauseMenuManager
        PauseMenuManager manager = FindObjectOfType<PauseMenuManager>();
        if (manager == null)
        {
            GameObject managerObj = new GameObject("PauseMenuManager");
            manager = managerObj.AddComponent<PauseMenuManager>();
            Debug.Log("[PauseMenuGenerator] Created PauseMenuManager GameObject.");
        }

        // ============================
        // 1. CANVAS
        // ============================
        GameObject canvasObj = new GameObject("PauseMenu_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(CANVAS_REF_WIDTH, CANVAS_REF_HEIGHT);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // ============================
        // 2. ROOT OVERLAY
        // ============================
        GameObject rootObj = CreateUI("PauseMenuRoot", canvasObj.transform);
        Image rootImg = rootObj.AddComponent<Image>();
        rootImg.color = overlayColor;
        rootImg.raycastTarget = true;
        Stretch(rootObj);

        // ============================
        // 3. MENU CONTAINER
        // ============================
        GameObject menuBox = CreateUI("MenuContainer", rootObj.transform);
        Image menuBg = menuBox.AddComponent<Image>();
        menuBg.color = menuBgColor;
        RectTransform menuRect = menuBox.GetComponent<RectTransform>();
        menuRect.anchorMin = new Vector2(0.5f, 0.5f);
        menuRect.anchorMax = new Vector2(0.5f, 0.5f);
        menuRect.pivot = new Vector2(0.5f, 0.5f);
        menuRect.sizeDelta = new Vector2(MENU_WIDTH, MENU_HEIGHT);
        menuRect.anchoredPosition = Vector2.zero;

        // Menu border (outline image behind)
        GameObject borderObj = CreateUI("MenuBorder", rootObj.transform);
        Image borderImg = borderObj.AddComponent<Image>();
        borderImg.color = borderColor;
        RectTransform borderRect = borderObj.GetComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0.5f, 0.5f);
        borderRect.anchorMax = new Vector2(0.5f, 0.5f);
        borderRect.pivot = new Vector2(0.5f, 0.5f);
        borderRect.sizeDelta = new Vector2(MENU_WIDTH + 8f, MENU_HEIGHT + 8f);
        borderRect.anchoredPosition = Vector2.zero;
        borderObj.transform.SetSiblingIndex(0); // Behind menu

        // ============================
        // 4. LEFT PANEL
        // ============================
        GameObject leftPanel = CreateUI("LeftPanel", menuBox.transform);
        Image leftBg = leftPanel.AddComponent<Image>();
        leftBg.color = leftPanelColor;
        RectTransform leftRect = leftPanel.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0f, 0f);
        leftRect.anchorMax = new Vector2(0f, 1f);
        leftRect.pivot = new Vector2(0f, 0.5f);
        leftRect.sizeDelta = new Vector2(LEFT_PANEL_WIDTH, 0f);
        leftRect.anchoredPosition = Vector2.zero;

        // Left panel border
        GameObject leftBorder = CreateUI("LeftPanelBorder", leftPanel.transform);
        Image leftBorderImg = leftBorder.AddComponent<Image>();
        leftBorderImg.color = borderColor;
        Stretch(leftBorder);
        // Make it an outline by adding the panel content on top
        GameObject leftInner = CreateUI("LeftPanelInner", leftPanel.transform);
        Image leftInnerImg = leftInner.AddComponent<Image>();
        leftInnerImg.color = leftPanelColor;
        RectTransform leftInnerRect = leftInner.GetComponent<RectTransform>();
        leftInnerRect.anchorMin = Vector2.zero;
        leftInnerRect.anchorMax = Vector2.one;
        leftInnerRect.offsetMin = new Vector2(3f, 3f);
        leftInnerRect.offsetMax = new Vector2(-3f, -3f);

        // --- PAUSE TITLE ---
        GameObject pauseTitle = CreateUI("PauseTitle", leftInner.transform);
        TextMeshProUGUI pauseTmp = pauseTitle.AddComponent<TextMeshProUGUI>();
        pauseTmp.text = "PAUSE";
        pauseTmp.fontSize = 32;
        pauseTmp.fontStyle = FontStyles.Bold;
        pauseTmp.color = titleColor;
        pauseTmp.alignment = TextAlignmentOptions.Top;
        RectTransform pauseRect = pauseTitle.GetComponent<RectTransform>();
        pauseRect.anchorMin = new Vector2(0f, 1f);
        pauseRect.anchorMax = new Vector2(1f, 1f);
        pauseRect.pivot = new Vector2(0.5f, 1f);
        pauseRect.sizeDelta = new Vector2(0f, 45f);
        pauseRect.anchoredPosition = new Vector2(0f, -10f);

        // --- SETTINGS SUBTITLE ---
        GameObject settingsLabel = CreateUI("SettingsLabel", leftInner.transform);
        TextMeshProUGUI settingsTmp = settingsLabel.AddComponent<TextMeshProUGUI>();
        settingsTmp.text = "·•SETTINGS•·";
        settingsTmp.fontSize = 14;
        settingsTmp.color = textColor;
        settingsTmp.alignment = TextAlignmentOptions.Top;
        RectTransform settingsRect = settingsLabel.GetComponent<RectTransform>();
        settingsRect.anchorMin = new Vector2(0f, 1f);
        settingsRect.anchorMax = new Vector2(1f, 1f);
        settingsRect.pivot = new Vector2(0.5f, 1f);
        settingsRect.sizeDelta = new Vector2(0f, 22f);
        settingsRect.anchoredPosition = new Vector2(0f, -55f);

        // --- NAV SECTION ---
        GameObject navSection = CreateUI("NavSection", leftInner.transform);
        RectTransform navRect = navSection.GetComponent<RectTransform>();
        navRect.anchorMin = new Vector2(0f, 1f);
        navRect.anchorMax = new Vector2(1f, 1f);
        navRect.pivot = new Vector2(0.5f, 1f);
        navRect.anchoredPosition = new Vector2(0f, -85f);

        VerticalLayoutGroup navVlg = navSection.AddComponent<VerticalLayoutGroup>();
        navVlg.childAlignment = TextAnchor.UpperCenter;
        navVlg.spacing = NAV_BUTTON_SPACING;
        navVlg.padding = new RectOffset(30, 30, 5, 5);
        navVlg.childControlWidth = true;
        navVlg.childControlHeight = false;
        navVlg.childForceExpandWidth = true;
        navVlg.childForceExpandHeight = false;

        ContentSizeFitter navFitter = navSection.AddComponent<ContentSizeFitter>();
        navFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        string[] navLabels = { "DISPLAY", "AUDIO", "VIDEO", "CONTROLS" };
        Button[] navBtns = new Button[navLabels.Length];
        for (int i = 0; i < navLabels.Length; i++)
        {
            GameObject btnObj = CreateNavButton(navLabels[i], navSection.transform);
            navBtns[i] = btnObj.GetComponent<Button>();
        }

        // --- ACTION SECTION (Resume, Tutorial, Quit) ---
        GameObject actionSection = CreateUI("ActionSection", leftInner.transform);
        RectTransform actionRect = actionSection.GetComponent<RectTransform>();
        actionRect.anchorMin = new Vector2(0f, 0f);
        actionRect.anchorMax = new Vector2(1f, 0f);
        actionRect.pivot = new Vector2(0.5f, 0f);
        actionRect.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup actionVlg = actionSection.AddComponent<VerticalLayoutGroup>();
        actionVlg.childAlignment = TextAnchor.LowerCenter;
        actionVlg.spacing = ACTION_BUTTON_SPACING;
        actionVlg.padding = new RectOffset(30, 30, 5, 14);
        actionVlg.childControlWidth = true;
        actionVlg.childControlHeight = false;
        actionVlg.childForceExpandWidth = true;
        actionVlg.childForceExpandHeight = false;

        ContentSizeFitter actionFitter = actionSection.AddComponent<ContentSizeFitter>();
        actionFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject resumeBtn = CreateNavButton("RESUME", actionSection.transform);
        GameObject tutorialBtn = CreateNavButton("TUTORIAL", actionSection.transform);
        GameObject quitBtn = CreateNavButton("QUIT", actionSection.transform);

        // ============================
        // 5. RIGHT VIEWPORT
        // ============================
        GameObject viewport = CreateUI("RightViewport", menuBox.transform);
        Image viewImg = viewport.AddComponent<Image>();
        viewImg.color = pageBgColor;
        viewport.AddComponent<Mask>().showMaskGraphic = true;

        RectTransform viewRect = viewport.GetComponent<RectTransform>();
        viewRect.anchorMin = new Vector2(0f, 0f);
        viewRect.anchorMax = new Vector2(1f, 1f);
        viewRect.pivot = new Vector2(0f, 0.5f);
        viewRect.offsetMin = new Vector2(LEFT_PANEL_WIDTH, 0f);
        viewRect.offsetMax = Vector2.zero;

        // Right panel border
        GameObject rightBorder = CreateUI("RightPanelBorder", viewport.transform);
        Image rightBorderImg = rightBorder.AddComponent<Image>();
        rightBorderImg.color = borderColor;
        Stretch(rightBorder);
        GameObject rightInner = CreateUI("RightPanelInner", viewport.transform);
        Image rightInnerImg = rightInner.AddComponent<Image>();
        rightInnerImg.color = pageBgColor;
        RectTransform riRect = rightInner.GetComponent<RectTransform>();
        riRect.anchorMin = Vector2.zero;
        riRect.anchorMax = Vector2.one;
        riRect.offsetMin = new Vector2(3f, 3f);
        riRect.offsetMax = new Vector2(-3f, -3f);

        // ============================
        // 6. RIGHT CONTENT (sliding)
        // ============================
        GameObject rightContent = CreateUI("RightContent", rightInner.transform);
        RectTransform contentRect = rightContent.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 0f);
        contentRect.anchorMax = new Vector2(0f, 1f);
        contentRect.pivot = new Vector2(0f, 0.5f);
        float totalWidth = navLabels.Length * PAGE_WIDTH;
        contentRect.sizeDelta = new Vector2(totalWidth, 0f);
        contentRect.anchoredPosition = Vector2.zero;

        // ============================
        // 7. BUILD ALL PAGES
        // ============================
        Slider masterVolumeSlider;
        TextMeshProUGUI masterVolumeValue;

        BuildDisplayPage(rightContent.transform, 0);
        BuildAudioPage(rightContent.transform, 1, out masterVolumeSlider, out masterVolumeValue);
        BuildVideoPage(rightContent.transform, 2);
        BuildControlsPage(rightContent.transform, 3);

        // ============================
        // 8. WIRE REFERENCES TO MANAGER
        // ============================
        manager.pauseMenuRoot = rootObj;
        manager.rightPanelContainer = contentRect;
        manager.pageWidth = PAGE_WIDTH;
        manager.navButtons = navBtns;
        manager.navActiveColor = navActiveColor;
        manager.navInactiveColor = navInactiveColor;
        manager.volumeSlider = masterVolumeSlider;
        manager.volumeValueText = masterVolumeValue;
        manager.resumeButton = resumeBtn.GetComponent<Button>();
        manager.tutorialButton = tutorialBtn.GetComponent<Button>();
        manager.quitButton = quitBtn.GetComponent<Button>();

        // Hide initially
        rootObj.SetActive(false);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(manager);
        UnityEditor.EditorUtility.SetDirty(canvasObj);
#endif

        Debug.Log("[PauseMenuGenerator] ✓ Pause Menu generated! You can now:\n" +
                  "  1. Replace placeholder sprites with Humble Gift sprites\n" +
                  "  2. Delete this PauseMenuGenerator component\n" +
                  "  3. Save the scene → Enter Play Mode to test");
    }

    // ============================================
    // PAGE BUILDERS
    // ============================================

    void BuildDisplayPage(Transform parent, int pageIndex)
    {
        Transform content;
        CreatePage("Page_Display", "DISPLAY", parent, pageIndex, out content);

        float y = 0f;

        // Resolution — selector
        BuildSelectorRow(content, "RESOLUTION", "640 x 360", ref y);

        // Brightness — slider
        BuildSliderRow(content, "BRIGHTNESS", 0.7f, ref y);

        // Shadow Quality — slider
        BuildSliderRow(content, "SHADOW QUALITY", 0.4f, ref y);

        // Language — selector
        BuildSelectorRow(content, "LANGUAGE", "ENGLISH", ref y);

        // Save / Reset
        BuildSaveResetRow(content, y);
    }

    void BuildAudioPage(Transform parent, int pageIndex, out Slider masterSlider, out TextMeshProUGUI masterValueText)
    {
        Transform content;
        CreatePage("Page_Audio", "AUDIO", parent, pageIndex, out content);

        float y = 0f;

        // Master Volume — slider (this one is wired to MusicManager)
        BuildSliderRow(content, "MASTER VOLUME", 1f, ref y);
        // Get the slider we just created
        Transform masterRow = content.Find("Row_MASTER VOLUME");
        masterSlider = masterRow.GetComponentInChildren<Slider>();
        masterValueText = null; // No separate value text needed for now

        // Sound — slider (UI only)
        BuildSliderRow(content, "SOUND", 0.7f, ref y);

        // Voice — slider (UI only)
        BuildSliderRow(content, "VOICE", 0.8f, ref y);

        // Mute All — checkboxes
        BuildMuteAllRow(content, ref y);

        // Save / Reset
        BuildSaveResetRow(content, y);
    }

    void BuildVideoPage(Transform parent, int pageIndex)
    {
        Transform content;
        CreatePage("Page_Video", "VIDEO", parent, pageIndex, out content);

        float y = 0f;

        // Fullscreen — selector (toggle style)
        BuildSelectorRow(content, "FULLSCREEN", "ON", ref y);

        // VSync — selector
        BuildSelectorRow(content, "VSYNC", "ON", ref y);

        // FPS Limit — selector
        BuildSelectorRow(content, "FPS LIMIT", "60", ref y);

        // Anti-Aliasing — selector
        BuildSelectorRow(content, "ANTI-ALIASING", "OFF", ref y);

        // Save / Reset
        BuildSaveResetRow(content, y);
    }

    void BuildControlsPage(Transform parent, int pageIndex)
    {
        Transform content;
        CreatePage("Page_Controls", "CONTROLS", parent, pageIndex, out content);

        float y = 0f;

        // Key bindings
        BuildKeybindRow(content, "MOVE UP", "W", ref y);
        BuildKeybindRow(content, "MOVE DOWN", "S", ref y);
        BuildKeybindRow(content, "MOVE LEFT", "A", ref y);
        BuildKeybindRow(content, "MOVE RIGHT", "D", ref y);
        BuildKeybindRow(content, "JUMP", "SPACE", ref y);

        // Save / Reset
        BuildSaveResetRow(content, y);
    }

    // ============================================
    // PAGE TEMPLATE
    // ============================================

    GameObject CreatePage(string name, string title, Transform parent, int pageIndex, out Transform contentTransform)
    {
        GameObject page = CreateUI(name, parent);
        Image pageImg = page.AddComponent<Image>();
        pageImg.color = pageBgColor;

        RectTransform pageRect = page.GetComponent<RectTransform>();
        pageRect.anchorMin = new Vector2(0f, 0f);
        pageRect.anchorMax = new Vector2(0f, 1f);
        pageRect.pivot = new Vector2(0f, 0.5f);
        pageRect.sizeDelta = new Vector2(PAGE_WIDTH, 0f);
        pageRect.anchoredPosition = new Vector2(pageIndex * PAGE_WIDTH, 0f);

        // Page border
        GameObject border = CreateUI("PageBorder", page.transform);
        Image borderImg = border.AddComponent<Image>();
        borderImg.color = borderColor;
        Stretch(border);

        GameObject inner = CreateUI("PageInner", page.transform);
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = pageBgColor;
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(3f, 3f);
        innerRect.offsetMax = new Vector2(-3f, -3f);

        // Title
        GameObject titleObj = CreateUI("Title", inner.transform);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        titleTmp.text = title;
        titleTmp.fontSize = TITLE_FONT_SIZE;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.color = titleColor;
        titleTmp.alignment = TextAlignmentOptions.Top;

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(-40f, 45f);
        titleRect.anchoredPosition = new Vector2(0f, -12f);

        // Content area (where rows go)
        GameObject contentArea = CreateUI("PageContent", inner.transform);
        RectTransform contentRect = contentArea.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 0f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 0.5f);
        contentRect.offsetMin = new Vector2(25f, 55f);  // Bottom padding for Save/Reset
        contentRect.offsetMax = new Vector2(-25f, -65f); // Top padding for title

        contentTransform = contentArea.transform;
        return page;
    }

    // ============================================
    // ROW BUILDERS
    // ============================================

    void BuildSliderRow(Transform parent, string label, float defaultValue, ref float yOffset)
    {
        float rowTotalHeight = ROW_HEIGHT + SLIDER_HEIGHT + 8f;

        GameObject row = CreateUI("Row_" + label, parent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.sizeDelta = new Vector2(0f, rowTotalHeight);
        rowRect.anchoredPosition = new Vector2(0f, -yOffset);

        // Label: "·• LABEL •·"
        GameObject labelObj = CreateUI("Label", row.transform);
        TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "·• " + label + " •·";
        labelTmp.fontSize = LABEL_FONT_SIZE;
        labelTmp.color = textColor;
        labelTmp.alignment = TextAlignmentOptions.Left;

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.sizeDelta = new Vector2(0f, ROW_HEIGHT);
        labelRect.anchoredPosition = new Vector2(5f, 0f);

        // Slider
        GameObject sliderObj = BuildSlider("Slider_" + label, row.transform);
        Slider slider = sliderObj.GetComponent<Slider>();
        slider.value = defaultValue;

        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 1f);
        sliderRect.anchorMax = new Vector2(0.85f, 1f);
        sliderRect.pivot = new Vector2(0f, 1f);
        sliderRect.sizeDelta = new Vector2(0f, SLIDER_HEIGHT);
        sliderRect.anchoredPosition = new Vector2(5f, -(ROW_HEIGHT + 4f));

        // Handle indicator (arrow below slider)
        GameObject indicator = CreateUI("HandleIndicator", row.transform);
        TextMeshProUGUI indTmp = indicator.AddComponent<TextMeshProUGUI>();
        indTmp.text = "▲";
        indTmp.fontSize = 12;
        indTmp.color = arrowColor;
        indTmp.alignment = TextAlignmentOptions.Center;

        RectTransform indRect = indicator.GetComponent<RectTransform>();
        indRect.anchorMin = new Vector2(0.4f, 0f);
        indRect.anchorMax = new Vector2(0.5f, 0f);
        indRect.pivot = new Vector2(0.5f, 0f);
        indRect.sizeDelta = new Vector2(30f, 16f);
        indRect.anchoredPosition = new Vector2(0f, 0f);

        yOffset += rowTotalHeight + SECTION_SPACING;
    }

    void BuildSelectorRow(Transform parent, string label, string defaultValue, ref float yOffset)
    {
        float rowTotalHeight = ROW_HEIGHT + 4f;

        GameObject row = CreateUI("Row_" + label, parent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.sizeDelta = new Vector2(0f, rowTotalHeight);
        rowRect.anchoredPosition = new Vector2(0f, -yOffset);

        // Label
        GameObject labelObj = CreateUI("Label", row.transform);
        TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "·• " + label + " •·";
        labelTmp.fontSize = LABEL_FONT_SIZE;
        labelTmp.color = textColor;
        labelTmp.alignment = TextAlignmentOptions.Left;

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.45f, 1f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.sizeDelta = Vector2.zero;
        labelRect.anchoredPosition = new Vector2(5f, 0f);

        // Left Arrow
        GameObject leftArrow = CreateUI("LeftArrow", row.transform);
        Button leftBtn = leftArrow.AddComponent<Button>();
        Image leftBtnImg = leftArrow.AddComponent<Image>();
        leftBtnImg.color = new Color(0, 0, 0, 0); // Transparent
        TextMeshProUGUI leftTmp = CreateUI("Text", leftArrow.transform).AddComponent<TextMeshProUGUI>();
        leftTmp.text = "◄";
        leftTmp.fontSize = VALUE_FONT_SIZE;
        leftTmp.color = arrowColor;
        leftTmp.alignment = TextAlignmentOptions.Center;
        Stretch(leftTmp.gameObject);

        RectTransform leftRect = leftArrow.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0.5f, 0f);
        leftRect.anchorMax = new Vector2(0.5f, 1f);
        leftRect.pivot = new Vector2(1f, 0.5f);
        leftRect.sizeDelta = new Vector2(28f, 0f);
        leftRect.anchoredPosition = new Vector2(-2f, 0f);

        // Value text
        GameObject valueObj = CreateUI("Value", row.transform);
        TextMeshProUGUI valueTmp = valueObj.AddComponent<TextMeshProUGUI>();
        valueTmp.text = defaultValue;
        valueTmp.fontSize = VALUE_FONT_SIZE;
        valueTmp.color = textColor;
        valueTmp.alignment = TextAlignmentOptions.Center;

        RectTransform valueRect = valueObj.GetComponent<RectTransform>();
        valueRect.anchorMin = new Vector2(0.5f, 0f);
        valueRect.anchorMax = new Vector2(0.85f, 1f);
        valueRect.pivot = new Vector2(0.5f, 0.5f);
        valueRect.sizeDelta = Vector2.zero;
        valueRect.anchoredPosition = Vector2.zero;

        // Right Arrow
        GameObject rightArrow = CreateUI("RightArrow", row.transform);
        Button rightBtn = rightArrow.AddComponent<Button>();
        Image rightBtnImg = rightArrow.AddComponent<Image>();
        rightBtnImg.color = new Color(0, 0, 0, 0);
        TextMeshProUGUI rightTmp = CreateUI("Text", rightArrow.transform).AddComponent<TextMeshProUGUI>();
        rightTmp.text = "►";
        rightTmp.fontSize = VALUE_FONT_SIZE;
        rightTmp.color = arrowColor;
        rightTmp.alignment = TextAlignmentOptions.Center;
        Stretch(rightTmp.gameObject);

        RectTransform rightRect = rightArrow.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.85f, 0f);
        rightRect.anchorMax = new Vector2(0.85f, 1f);
        rightRect.pivot = new Vector2(0f, 0.5f);
        rightRect.sizeDelta = new Vector2(28f, 0f);
        rightRect.anchoredPosition = new Vector2(2f, 0f);

        yOffset += rowTotalHeight + SECTION_SPACING;
    }

    void BuildMuteAllRow(Transform parent, ref float yOffset)
    {
        float rowHeight = CHECKBOX_SIZE + 8f;

        GameObject row = CreateUI("Row_MUTE ALL", parent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.sizeDelta = new Vector2(0f, rowHeight);
        rowRect.anchoredPosition = new Vector2(0f, -yOffset);

        // Label
        GameObject labelObj = CreateUI("Label", row.transform);
        TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "·• MUTE ALL •·";
        labelTmp.fontSize = LABEL_FONT_SIZE;
        labelTmp.color = textColor;
        labelTmp.alignment = TextAlignmentOptions.Left;

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.4f, 1f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.sizeDelta = Vector2.zero;
        labelRect.anchoredPosition = new Vector2(5f, 0f);

        // YES label + checkbox
        GameObject yesLabel = CreateUI("YesLabel", row.transform);
        TextMeshProUGUI yesTmp = yesLabel.AddComponent<TextMeshProUGUI>();
        yesTmp.text = "YES:";
        yesTmp.fontSize = VALUE_FONT_SIZE;
        yesTmp.color = textColor;
        yesTmp.alignment = TextAlignmentOptions.Right;
        RectTransform yesRect = yesLabel.GetComponent<RectTransform>();
        yesRect.anchorMin = new Vector2(0.4f, 0f);
        yesRect.anchorMax = new Vector2(0.52f, 1f);
        yesRect.sizeDelta = Vector2.zero;

        GameObject yesCheck = BuildCheckbox("YesCheckbox", row.transform, true);
        RectTransform yesCheckRect = yesCheck.GetComponent<RectTransform>();
        yesCheckRect.anchorMin = new Vector2(0.54f, 0.5f);
        yesCheckRect.anchorMax = new Vector2(0.54f, 0.5f);
        yesCheckRect.pivot = new Vector2(0f, 0.5f);
        yesCheckRect.sizeDelta = new Vector2(CHECKBOX_SIZE, CHECKBOX_SIZE);

        // NO label + checkbox
        GameObject noLabel = CreateUI("NoLabel", row.transform);
        TextMeshProUGUI noTmp = noLabel.AddComponent<TextMeshProUGUI>();
        noTmp.text = "NO:";
        noTmp.fontSize = VALUE_FONT_SIZE;
        noTmp.color = textColor;
        noTmp.alignment = TextAlignmentOptions.Right;
        RectTransform noRect = noLabel.GetComponent<RectTransform>();
        noRect.anchorMin = new Vector2(0.62f, 0f);
        noRect.anchorMax = new Vector2(0.72f, 1f);
        noRect.sizeDelta = Vector2.zero;

        GameObject noCheck = BuildCheckbox("NoCheckbox", row.transform, false);
        RectTransform noCheckRect = noCheck.GetComponent<RectTransform>();
        noCheckRect.anchorMin = new Vector2(0.74f, 0.5f);
        noCheckRect.anchorMax = new Vector2(0.74f, 0.5f);
        noCheckRect.pivot = new Vector2(0f, 0.5f);
        noCheckRect.sizeDelta = new Vector2(CHECKBOX_SIZE, CHECKBOX_SIZE);

        yOffset += rowHeight + SECTION_SPACING;
    }

    void BuildKeybindRow(Transform parent, string action, string key, ref float yOffset)
    {
        float rowHeight = KEYBIND_BOX_SIZE + 6f;

        GameObject row = CreateUI("Row_" + action, parent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.sizeDelta = new Vector2(0f, rowHeight);
        rowRect.anchoredPosition = new Vector2(0f, -yOffset);

        // Label
        GameObject labelObj = CreateUI("Label", row.transform);
        TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "·• " + action + " •·";
        labelTmp.fontSize = LABEL_FONT_SIZE;
        labelTmp.color = textColor;
        labelTmp.alignment = TextAlignmentOptions.Left;

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.55f, 1f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.sizeDelta = Vector2.zero;
        labelRect.anchoredPosition = new Vector2(5f, 0f);

        // Key box
        float boxWidth = key.Length > 1 ? 70f : KEYBIND_BOX_SIZE;
        GameObject keyBox = CreateUI("KeyBox", row.transform);
        Image keyBg = keyBox.AddComponent<Image>();
        keyBg.color = keybindBoxColor;
        RectTransform keyRect = keyBox.GetComponent<RectTransform>();
        keyRect.anchorMin = new Vector2(0.65f, 0.5f);
        keyRect.anchorMax = new Vector2(0.65f, 0.5f);
        keyRect.pivot = new Vector2(0.5f, 0.5f);
        keyRect.sizeDelta = new Vector2(boxWidth, KEYBIND_BOX_SIZE);

        // Key border
        GameObject keyBorderObj = CreateUI("KeyBorder", keyBox.transform);
        Image keyBorderImg = keyBorderObj.AddComponent<Image>();
        keyBorderImg.color = btnOutlineColor;
        Stretch(keyBorderObj);

        GameObject keyInner = CreateUI("KeyInner", keyBox.transform);
        Image keyInnerImg = keyInner.AddComponent<Image>();
        keyInnerImg.color = keybindBoxColor;
        RectTransform kiRect = keyInner.GetComponent<RectTransform>();
        kiRect.anchorMin = Vector2.zero;
        kiRect.anchorMax = Vector2.one;
        kiRect.offsetMin = new Vector2(2f, 2f);
        kiRect.offsetMax = new Vector2(-2f, -2f);

        // Key text
        GameObject keyTextObj = CreateUI("KeyText", keyBox.transform);
        TextMeshProUGUI keyTmp = keyTextObj.AddComponent<TextMeshProUGUI>();
        keyTmp.text = key;
        keyTmp.fontSize = VALUE_FONT_SIZE;
        keyTmp.fontStyle = FontStyles.Bold;
        keyTmp.color = textColor;
        keyTmp.alignment = TextAlignmentOptions.Center;
        Stretch(keyTextObj);

        yOffset += rowHeight + ROW_SPACING;
    }

    void BuildSaveResetRow(Transform parent, float yOffset)
    {
        // Positioned at bottom of page content
        GameObject row = CreateUI("SaveResetRow", parent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 0f);
        rowRect.anchorMax = new Vector2(1f, 0f);
        rowRect.pivot = new Vector2(0.5f, 0f);
        rowRect.sizeDelta = new Vector2(0f, SAVE_RESET_BTN_HEIGHT + 10f);
        rowRect.anchoredPosition = new Vector2(0f, -10f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 30f;
        hlg.padding = new RectOffset(40, 40, 0, 0);
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        // Save button
        CreatePageButton("SAVE", row.transform);

        // Reset button
        CreatePageButton("RESET", row.transform);
    }

    // ============================================
    // UI ELEMENT FACTORIES
    // ============================================

    GameObject CreateNavButton(string label, Transform parent)
    {
        GameObject btnObj = CreateUI("Btn_" + label, parent);

        // Outer border
        Image borderImg = btnObj.AddComponent<Image>();
        borderImg.color = btnOutlineColor;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = Color.white;
        btn.colors = colors;

        LayoutElement layout = btnObj.AddComponent<LayoutElement>();
        layout.preferredHeight = NAV_BUTTON_HEIGHT;
        layout.minHeight = NAV_BUTTON_HEIGHT;

        // Inner fill
        GameObject inner = CreateUI("Inner", btnObj.transform);
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = navInactiveColor;
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(2f, 2f);
        innerRect.offsetMax = new Vector2(-2f, -2f);

        // Label
        GameObject textObj = CreateUI("Label", inner.transform);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = BTN_FONT_SIZE;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        Stretch(textObj);

        return btnObj;
    }

    GameObject CreatePageButton(string label, Transform parent)
    {
        GameObject btnObj = CreateUI("Btn_" + label, parent);

        Image borderImg = btnObj.AddComponent<Image>();
        borderImg.color = btnOutlineColor;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = colors;

        LayoutElement layout = btnObj.AddComponent<LayoutElement>();
        layout.preferredWidth = SAVE_RESET_BTN_WIDTH;
        layout.preferredHeight = SAVE_RESET_BTN_HEIGHT;
        layout.minWidth = SAVE_RESET_BTN_WIDTH;
        layout.minHeight = SAVE_RESET_BTN_HEIGHT;

        // Inner
        GameObject inner = CreateUI("Inner", btnObj.transform);
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = actionBtnColor;
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(2f, 2f);
        innerRect.offsetMax = new Vector2(-2f, -2f);

        // Label
        GameObject textObj = CreateUI("Label", inner.transform);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = BTN_FONT_SIZE;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        Stretch(textObj);

        return btnObj;
    }

    GameObject BuildCheckbox(string name, Transform parent, bool isChecked)
    {
        GameObject obj = CreateUI(name, parent);

        // Border
        Image borderImg = obj.AddComponent<Image>();
        borderImg.color = btnOutlineColor;

        // Inner
        GameObject inner = CreateUI("Inner", obj.transform);
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = checkboxBgColor;
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(2f, 2f);
        innerRect.offsetMax = new Vector2(-2f, -2f);

        // Checkmark
        GameObject check = CreateUI("Checkmark", inner.transform);
        TextMeshProUGUI checkTmp = check.AddComponent<TextMeshProUGUI>();
        checkTmp.text = "v";
        checkTmp.fontSize = 18;
        checkTmp.fontStyle = FontStyles.Bold;
        checkTmp.color = isChecked ? checkboxCheckColor : new Color(0, 0, 0, 0);
        checkTmp.alignment = TextAlignmentOptions.Center;
        Stretch(check);

        // Toggle component
        Toggle toggle = obj.AddComponent<Toggle>();
        toggle.isOn = isChecked;
        toggle.graphic = checkTmp;
        toggle.targetGraphic = borderImg;

        return obj;
    }

    // ============================================
    // SLIDER FACTORY
    // ============================================

    GameObject BuildSlider(string name, Transform parent)
    {
        GameObject sliderObj = CreateUI(name, parent);
        Slider slider = sliderObj.AddComponent<Slider>();

        // Background
        GameObject bg = CreateUI("Background", sliderObj.transform);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = sliderBgColor;
        bgImg.type = Image.Type.Sliced;
        Stretch(bg);

        // Fill Area
        GameObject fillArea = CreateUI("Fill Area", sliderObj.transform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0f);
        fillAreaRect.anchorMax = new Vector2(1f, 1f);
        fillAreaRect.offsetMin = new Vector2(0f, 0f);
        fillAreaRect.offsetMax = new Vector2(-10f, 0f);

        // Fill
        GameObject fill = CreateUI("Fill", fillArea.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = sliderFillColor;
        fillImg.type = Image.Type.Sliced;
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;

        // Handle Slide Area
        GameObject handleArea = CreateUI("Handle Slide Area", sliderObj.transform);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(5f, 0f);
        handleAreaRect.offsetMax = new Vector2(-5f, 0f);

        // Handle
        GameObject handle = CreateUI("Handle", handleArea.transform);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = sliderHandleColor;
        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(14f, 0f);
        handleRect.anchorMin = new Vector2(0f, 0f);
        handleRect.anchorMax = new Vector2(0f, 1f);

        // Wire
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;

        return sliderObj;
    }

    // ============================================
    // UTILITY HELPERS
    // ============================================

    GameObject CreateUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.AddComponent<RectTransform>();
        obj.transform.SetParent(parent, false);
        return obj;
    }

    void Stretch(GameObject obj)
    {
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
    }
}
