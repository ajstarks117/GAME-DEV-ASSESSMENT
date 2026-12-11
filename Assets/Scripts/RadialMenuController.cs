using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RadialMenuController : MonoBehaviour
{
    [System.Serializable]
    public class RadialButton
    {
        public GameObject imageObject;
        public Sprite clickedSprite;   // icon shown on hover when unlocked
        public PowerupAction action;
        public TextMeshProUGUI countText;
        [Tooltip("Locked by default — unlock via PlayerProgress or Inspector")]
        public bool locked = false;
        [HideInInspector] public Image image;       // Image on imageObject (background/button)
        [HideInInspector] public Image iconImage;   // Image on the Icon child
        [HideInInspector] public Sprite originalIconSprite;   // auto-captured from Icon child at Start
        [HideInInspector] public Sprite originalButtonSprite; // auto-captured from parent button at Start
        [HideInInspector] public Vector2 targetPosition;
        [HideInInspector] public bool isHighlighted;
        [HideInInspector] public Vector3 baseScale;
    }

    // Consumable = uses a count and fires immediately on release
    // Selector   = switches active projectile type, no count
    public enum PowerupAction { None, Heal, Shield, IceProjectile, LightningProjectile, WindProjectile, FireProjectile }

    [Header("Radial Menu Setup")]
    public RectTransform menuPanel;
    public List<RadialButton> buttons = new List<RadialButton>();

    [Header("Projectile Prefabs")]
    public GameObject iceProjectilePrefab;
    public GameObject lightningProjectilePrefab;
    public GameObject windProjectilePrefab;
    public GameObject fireProjectilePrefab;

    [Header("Animation")]
    public float openDuration = 0.18f;
    public float closeDuration = 0.12f;

    [Header("Highlight")]
    public float highlightScale = 1.2f;

    [Header("Lock Visuals")]
    [Tooltip("Shared lock icon shown on all locked buttons")]
    public Sprite lockedSprite;
    [Tooltip("Tint applied to the button background when locked")]
    public Color lockedTint = new Color(0.45f, 0.45f, 0.45f, 1f);

    public static bool IsOpen { get; private set; }

    // Which projectile type is currently selected (persists between radial opens)
    public static PowerupAction ActiveProjectileType { get; private set; } = PowerupAction.None;

    bool menuOpen = false;
    bool closing = false;
    RadialButton hoveredButton = null;

    PlayerController player;
    PlayerPowerupBuffer buffer;
    GameObject defaultProjectilePrefab;

    // Heal and Shield are never locked
    bool IsLockable(RadialButton btn)
        => btn.action != PowerupAction.Heal && btn.action != PowerupAction.Shield;

    void Start()
    {
        InitButtonVisuals();
        FindSceneReferences();
        HideAll();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        FindSceneReferences();
        HideAll();
    }

    void FindSceneReferences()
    {
        player = FindObjectOfType<PlayerController>();
        buffer = FindObjectOfType<PlayerPowerupBuffer>();

        if (player != null)
        {
            defaultProjectilePrefab = player.projectilePrefab;
            AutoSelectFirstUnlockedElement();
            ApplyProjectileType(ActiveProjectileType);
        }
    }

    void InitButtonVisuals()
    {
        foreach (var btn in buttons)
        {
            if (btn.imageObject == null) continue;
            btn.image = btn.imageObject.GetComponent<Image>();
            btn.targetPosition = btn.imageObject.GetComponent<RectTransform>().anchoredPosition;
            btn.baseScale = btn.imageObject.transform.localScale;
            if (btn.image != null)
                btn.originalButtonSprite = btn.image.sprite;

            // Auto-find Icon child and save its sprite — no manual assignment needed
            var iconTransform = btn.imageObject.transform.Find("Icon");
            if (iconTransform != null)
            {
                btn.iconImage = iconTransform.GetComponent<Image>();
                if (btn.iconImage != null)
                    btn.originalIconSprite = btn.iconImage.sprite;
            }
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(2) && !menuOpen && !closing)
            OpenMenu();

        if (Input.GetMouseButtonUp(2) && menuOpen)
            CloseMenu();

        if (menuOpen && !closing)
        {
            UpdateHover();
            UpdateCounts();
        }
    }

    void HideAll()
    {
        foreach (var btn in buttons)
            if (btn.imageObject != null)
                btn.imageObject.SetActive(false);

        if (menuPanel != null)
            menuPanel.gameObject.SetActive(false);
    }

    void OpenMenu()
    {
        menuOpen = true;
        closing = false;
        hoveredButton = null;
        IsOpen = true;

        // Sync element lock states from skill tree before showing buttons
        SyncElementLocks();

        if (menuPanel != null)
            menuPanel.gameObject.SetActive(true);

        StopAllCoroutines();

        foreach (var btn in buttons)
        {
            if (btn.imageObject == null) continue;

            btn.imageObject.SetActive(true);
            btn.isHighlighted = false;
            btn.imageObject.transform.localScale = btn.baseScale;

            bool effectiveLocked = IsLockable(btn) && btn.locked;

            // Swap Icon child sprite
            if (btn.iconImage != null)
                btn.iconImage.sprite = (effectiveLocked && lockedSprite != null)
                    ? lockedSprite
                    : btn.originalIconSprite;

            // Background tint
            if (btn.image != null)
                btn.image.color = effectiveLocked ? lockedTint : Color.white;

            var rt = btn.imageObject.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            StartCoroutine(AnimateTo(rt, Vector2.zero, btn.targetPosition, openDuration));
        }
    }

    void CloseMenu()
    {
        if (closing || !menuOpen) return;
        closing = true;
        menuOpen = false;

        RadialButton toExecute = hoveredButton;

        StopAllCoroutines();
        StartCoroutine(CloseRoutine(toExecute));
    }

    IEnumerator CloseRoutine(RadialButton toExecute)
    {
        var rts = new List<(RadialButton btn, RectTransform rt, Vector2 from)>();
        foreach (var btn in buttons)
        {
            if (btn.imageObject == null) continue;
            var rt = btn.imageObject.GetComponent<RectTransform>();
            rts.Add((btn, rt, rt.anchoredPosition));
        }

        float elapsed = 0f;
        while (elapsed < closeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / closeDuration));
            foreach (var (btn, rt, from) in rts)
                rt.anchoredPosition = Vector2.Lerp(from, Vector2.zero, t);
            yield return null;
        }

        foreach (var (btn, rt, from) in rts)
        {
            rt.anchoredPosition = Vector2.zero;
            btn.imageObject.SetActive(false);
        }

        closing = false;
        IsOpen = false;
        if (menuPanel != null)
            menuPanel.gameObject.SetActive(false);

        if (toExecute != null)
            OnButtonSelected(toExecute);
    }

    void UpdateHover()
    {
        Vector2 panelCenter = GetPanelCenterScreen();
        Vector2 delta = (Vector2)Input.mousePosition - panelCenter;

        RadialButton best = null;

        if (delta.magnitude > 15f)
        {
            float bestDot = -1f;
            foreach (var btn in buttons)
            {
                if (btn.imageObject == null) continue;
                float dot = Vector2.Dot(delta.normalized, btn.targetPosition.normalized);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = btn;
                }
            }
            if (bestDot < 0.3f) best = null;
        }

        foreach (var btn in buttons)
        {
            bool should = (btn == best);
            if (should != btn.isHighlighted)
            {
                btn.isHighlighted = should;
                ApplyHighlight(btn, should);
            }
        }

        hoveredButton = best;
    }

    void UpdateCounts()
    {
        if (buffer == null) return;
        foreach (var btn in buttons)
        {
            if (btn.countText == null) continue;
            if (IsProjectileSelector(btn.action)) { btn.countText.text = ""; continue; }
            int count = btn.action switch
            {
                PowerupAction.Heal   => buffer.healCount,
                PowerupAction.Shield => buffer.shieldCount,
                _                    => 0
            };
            btn.countText.text = count > 0 ? count.ToString() : "";
        }
    }

    void ApplyHighlight(RadialButton btn, bool on)
    {
        bool effectiveLocked = IsLockable(btn) && btn.locked;

        btn.imageObject.transform.localScale = (on && !effectiveLocked) ? btn.baseScale * highlightScale : btn.baseScale;
        if (btn.image == null) return;

        if (effectiveLocked)
        {
            if (btn.iconImage != null && lockedSprite != null)
                btn.iconImage.sprite = lockedSprite;
            btn.image.color = lockedTint;
        }
        else
        {
            // Hover changes parent button sprite only, never the child icon
            btn.image.sprite = (on && btn.clickedSprite != null) ? btn.clickedSprite : btn.originalButtonSprite;
            if (btn.iconImage != null)
                btn.iconImage.sprite = btn.originalIconSprite;
            btn.image.color = Color.white;
        }
    }

    void OnButtonSelected(RadialButton btn)
    {
        if (IsLockable(btn) && btn.locked) return;

        switch (btn.action)
        {
            case PowerupAction.Heal:
                if (buffer == null || buffer.healCount <= 0) return;
                if (player.GetHP() >= player.maxHP) return;
                buffer.healCount--;
                player.Heal(50);
                break;

            case PowerupAction.Shield:
                if (buffer == null || buffer.shieldCount <= 0) return;
                if (buffer.shieldActive) return;
                buffer.shieldCount--;
                buffer.shieldActive = true;
                break;

            case PowerupAction.IceProjectile:
            case PowerupAction.LightningProjectile:
            case PowerupAction.WindProjectile:
            case PowerupAction.FireProjectile:
                ActiveProjectileType = btn.action;
                ApplyProjectileType(ActiveProjectileType);
                break;
        }
    }

    void ApplyProjectileType(PowerupAction type)
    {
        if (player == null) return;
        player.projectilePrefab = type switch
        {
            PowerupAction.IceProjectile       => iceProjectilePrefab       != null ? iceProjectilePrefab       : defaultProjectilePrefab,
            PowerupAction.LightningProjectile => lightningProjectilePrefab != null ? lightningProjectilePrefab : defaultProjectilePrefab,
            PowerupAction.WindProjectile      => windProjectilePrefab      != null ? windProjectilePrefab      : defaultProjectilePrefab,
            PowerupAction.FireProjectile      => fireProjectilePrefab      != null ? fireProjectilePrefab      : defaultProjectilePrefab,
            _                                 => defaultProjectilePrefab
        };
    }

    bool IsProjectileSelector(PowerupAction action)
        => action == PowerupAction.IceProjectile
        || action == PowerupAction.LightningProjectile
        || action == PowerupAction.WindProjectile
        || action == PowerupAction.FireProjectile;

    Vector2 GetPanelCenterScreen()
    {
        if (menuPanel == null) return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector3[] corners = new Vector3[4];
        menuPanel.GetWorldCorners(corners);
        return ((Vector2)corners[0] + (Vector2)corners[2]) * 0.5f;
    }

    void SyncElementLocks()
    {
        foreach (var btn in buttons)
        {
            if (!IsProjectileSelector(btn.action)) continue;
            btn.locked = btn.action switch
            {
                PowerupAction.IceProjectile       => !PlayerProgress.elementIceUnlocked,
                PowerupAction.FireProjectile      => !PlayerProgress.elementFireUnlocked,
                PowerupAction.WindProjectile      => !PlayerProgress.elementWindUnlocked,
                PowerupAction.LightningProjectile => !PlayerProgress.elementLightUnlocked,
                _                                 => btn.locked
            };
        }
    }

    /// <summary>
    /// Auto-selects the first unlocked element. If the currently selected element
    /// is still locked (or None), switches to the first available one.
    /// </summary>
    public void AutoSelectFirstUnlockedElement()
    {
        // If current selection is already unlocked, keep it
        if (ActiveProjectileType != PowerupAction.None && IsElementUnlocked(ActiveProjectileType))
            return;

        // Pick the first unlocked element
        PowerupAction first = PowerupAction.None;
        if (PlayerProgress.elementIceUnlocked)        first = PowerupAction.IceProjectile;
        else if (PlayerProgress.elementFireUnlocked)   first = PowerupAction.FireProjectile;
        else if (PlayerProgress.elementWindUnlocked)   first = PowerupAction.WindProjectile;
        else if (PlayerProgress.elementLightUnlocked)  first = PowerupAction.LightningProjectile;

        ActiveProjectileType = first;
        if (first != PowerupAction.None && player != null)
            ApplyProjectileType(first);
    }

    bool IsElementUnlocked(PowerupAction action)
    {
        return action switch
        {
            PowerupAction.IceProjectile       => PlayerProgress.elementIceUnlocked,
            PowerupAction.FireProjectile      => PlayerProgress.elementFireUnlocked,
            PowerupAction.WindProjectile      => PlayerProgress.elementWindUnlocked,
            PowerupAction.LightningProjectile => PlayerProgress.elementLightUnlocked,
            _                                 => false
        };
    }

    IEnumerator AnimateTo(RectTransform rt, Vector2 from, Vector2 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            rt.anchoredPosition = Vector2.Lerp(from, to, t);
            yield return null;
        }
        rt.anchoredPosition = to;
    }
}
