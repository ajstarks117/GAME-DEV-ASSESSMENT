using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Attach to the minimap RawImage in the pause menu.
/// Automatically creates a MinimapCamera at runtime and feeds its render texture
/// into the RawImage. Includes zoom in/out buttons.
///
/// Setup:
///   1. In the pause menu, create a RawImage where the minimap should appear.
///   2. Attach this script to that RawImage.
///   3. Optionally assign zoomInButton / zoomOutButton (can be children of the RawImage).
///   4. Set cullingMask to choose which layers the minimap shows.
/// </summary>
public class MinimapUI : MonoBehaviour
{
    [Header("Zoom Buttons (optional)")]
    public Button zoomInButton;
    public Button zoomOutButton;
    public float zoomStep = 5f;

    [Header("Camera Settings")]
    [Tooltip("Which layers to render on the minimap. Default: Everything.")]
    public LayerMask cullingMask = ~0; // Everything by default

    [Tooltip("Starting zoom level (orthographic size).")]
    public float startZoom = 30f;

    [Header("Shape")]
    [Tooltip("If true, the minimap is masked to a circle instead of a square.")]
    public bool circularMask = true;

    [Tooltip("Resolution of the generated circle mask texture. Higher = smoother edge.")]
    public int circleMaskResolution = 256;

    [Header("Player Icon (optional)")]
    [Tooltip("Small image centered on the minimap to mark the player's position.")]
    public GameObject playerIcon;

    private MinimapCamera minimapCam;
    private RawImage rawImage;
    private bool circleMaskInstalled;

    void Start()
    {
        rawImage = GetComponent<RawImage>();
        CreateMinimapCamera();
        WireButtons();
        if (circularMask) InstallCircleMask();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        // Clean up the camera we created
        if (minimapCam != null)
            Destroy(minimapCam.gameObject);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Camera's target auto-finds PlayerController, so just reset target
        if (minimapCam != null)
            minimapCam.target = null;
    }

    void CreateMinimapCamera()
    {
        // Don't duplicate if one already exists
        if (minimapCam != null) return;

        GameObject camObj = new GameObject("MinimapCamera");
        DontDestroyOnLoad(camObj); // persist with the UI

        minimapCam = camObj.AddComponent<MinimapCamera>();
        minimapCam.zoomLevel = startZoom;

        // Apply culling mask
        Camera cam = camObj.GetComponent<Camera>();
        if (cam != null)
            cam.cullingMask = cullingMask;

        // Feed the render texture to the RawImage
        if (rawImage != null)
            rawImage.texture = minimapCam.GetRenderTexture();
    }

    void WireButtons()
    {
        if (zoomInButton != null)
            zoomInButton.onClick.AddListener(() => { if (minimapCam != null) minimapCam.AdjustZoom(-zoomStep); });
        if (zoomOutButton != null)
            zoomOutButton.onClick.AddListener(() => { if (minimapCam != null) minimapCam.AdjustZoom(zoomStep); });
    }

    // ── Circle mask ──────────────────────────────────────────
    // Wraps the RawImage in a parent GameObject that carries a UI Mask with a
    // procedurally-generated circular sprite. No art assets or shaders needed.
    void InstallCircleMask()
    {
        if (circleMaskInstalled || rawImage == null) return;

        RectTransform rawRT = rawImage.rectTransform;
        Transform originalParent = rawRT.parent;
        if (originalParent == null) return; // RawImage is a scene root — bail

        // Create the mask container and slot it into the RawImage's original position.
        GameObject maskObj = new GameObject("MinimapCircleMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        RectTransform maskRT = maskObj.GetComponent<RectTransform>();
        int siblingIndex = rawRT.GetSiblingIndex();
        maskRT.SetParent(originalParent, false);
        maskRT.SetSiblingIndex(siblingIndex);

        // Copy the RawImage's rect settings so layout is preserved.
        maskRT.anchorMin        = rawRT.anchorMin;
        maskRT.anchorMax        = rawRT.anchorMax;
        maskRT.anchoredPosition = rawRT.anchoredPosition;
        maskRT.sizeDelta        = rawRT.sizeDelta;
        maskRT.pivot            = rawRT.pivot;
        maskRT.localScale       = rawRT.localScale;
        maskRT.localRotation    = rawRT.localRotation;

        // Install the procedural circle sprite on the mask graphic.
        Image maskImage = maskObj.GetComponent<Image>();
        maskImage.sprite = GenerateCircleSprite(Mathf.Max(32, circleMaskResolution));
        maskImage.type = Image.Type.Simple;
        maskImage.color = Color.white;

        // Show the mask graphic so the circle is visible as the minimap's border.
        Mask mask = maskObj.GetComponent<Mask>();
        mask.showMaskGraphic = true;

        // Reparent the RawImage under the mask and stretch it to fill.
        rawRT.SetParent(maskRT, false);
        rawRT.anchorMin        = Vector2.zero;
        rawRT.anchorMax        = Vector2.one;
        rawRT.anchoredPosition = Vector2.zero;
        rawRT.sizeDelta        = Vector2.zero;
        rawRT.pivot            = new Vector2(0.5f, 0.5f);

        // If a player icon is set and it's currently a child of the RawImage's
        // original parent, reparent it under the mask too so it shows through.
        if (playerIcon != null && playerIcon.transform.parent == originalParent)
            playerIcon.transform.SetParent(maskRT, false);

        circleMaskInstalled = true;
    }

    Sprite GenerateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float radius = size * 0.5f;
        float edgeStart = radius - 1.5f; // 1.5px soft edge for anti-aliasing

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                byte alpha;
                if (dist <= edgeStart)
                    alpha = 255;
                else if (dist >= radius)
                    alpha = 0;
                else
                    alpha = (byte)(255 * (1f - (dist - edgeStart) / (radius - edgeStart)));

                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
