using UnityEngine;

/// Attach to the Player. When Story Mode is on and the player hasn't made
/// meaningful movement for `idleThreshold` seconds, spawn a floating arrow
/// above them pointing in the current "forward" direction. Any move or
/// attack input clears the arrow and resets the timer.
///
/// Per-scene direction hints: drop a HintDirectionZone trigger volume on
/// sections where "forward" is up / down / left, and this component will
/// read from whichever zone the player is currently inside.
public class StoryModeAssist : MonoBehaviour
{
    [Header("Timing")]
    public float idleThreshold = 12f;
    public float movementDeadzone = 0.15f;   // world units of X+Y travel that count as "moving"

    [Header("Arrow Visual")]
    public float arrowHeight = 1.8f;
    public float arrowSize   = 0.9f;
    public float bobAmplitude = 0.15f;
    public float bobSpeed     = 3f;
    public Color arrowColor   = new Color(1f, 0.85f, 0.2f, 1f);

    // ── Internal ────────────────────────────────────────────
    Vector3 lastSamplePos;
    float   idleTimer = 0f;
    bool    arrowVisible = false;
    GameObject arrowObj;
    SpriteRenderer arrowSR;
    Vector2 currentDirection = Vector2.right;

    void Awake()
    {
        StoryModeHintDirection.Clear();
    }

    void Start()
    {
        lastSamplePos = transform.position;
    }

    void Update()
    {
        if (!PlayerProgress.storyMode)
        {
            if (arrowVisible) HideArrow();
            return;
        }

        // Refresh "forward" direction from any HintDirectionZone the player stands in.
        // HintDirectionZone sets StoryModeHintDirection.Current while the player is inside.
        currentDirection = StoryModeHintDirection.Current;

        // Any explicit input from the player resets idle
        if (HasPlayerInput())
        {
            idleTimer = 0f;
            if (arrowVisible) HideArrow();
            lastSamplePos = transform.position;
            return;
        }

        // Movement-based reset — if the player is being pushed, carried, falling etc
        // that still counts as "something is happening" and shouldn't nag them.
        float travelled = Vector3.Distance(transform.position, lastSamplePos);
        if (travelled > movementDeadzone)
        {
            idleTimer = 0f;
            if (arrowVisible) HideArrow();
            lastSamplePos = transform.position;
            return;
        }

        idleTimer += Time.deltaTime;
        if (idleTimer >= idleThreshold && !arrowVisible)
            ShowArrow();

        if (arrowVisible) UpdateArrowTransform();
    }

    bool HasPlayerInput()
    {
        if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f) return true;
        if (Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f) return true;
        if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W)) return true;
        if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) return true;
        return false;
    }

    void ShowArrow()
    {
        arrowVisible = true;

        if (arrowObj == null)
        {
            arrowObj = new GameObject("StoryModeAssistArrow");
            arrowObj.transform.SetParent(transform, false);
            arrowSR = arrowObj.AddComponent<SpriteRenderer>();
            arrowSR.sprite = GenerateArrowSprite(96);
            arrowSR.sortingOrder = 50;
            arrowSR.color = arrowColor;
        }
        arrowObj.SetActive(true);
        arrowObj.transform.localScale = Vector3.one * arrowSize;
        UpdateArrowTransform();
    }

    void HideArrow()
    {
        arrowVisible = false;
        if (arrowObj != null) arrowObj.SetActive(false);
    }

    void UpdateArrowTransform()
    {
        if (arrowObj == null) return;
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        arrowObj.transform.localPosition = new Vector3(0f, arrowHeight + bob, 0f);

        Vector2 dir = currentDirection.sqrMagnitude < 0.01f ? Vector2.right : currentDirection.normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        arrowObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // Procedural chevron-style arrow pointing +X by default.
    static Sprite cachedArrow;
    static Sprite GenerateArrowSprite(int size)
    {
        if (cachedArrow != null) return cachedArrow;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] px = new Color32[size * size];
        Color32 fill = new Color32(255, 255, 255, 255);
        Color32 clear = new Color32(0, 0, 0, 0);

        // Arrow pointing right: a triangle on the right + a rectangular tail on the left.
        // Normalized coordinates: x in [0,1] = left→right.
        float thickness = 0.28f;     // tail thickness
        float tailLeftX = 0.10f;
        float tailRightX = 0.58f;
        float headLeftX = 0.50f;
        float headRightX = 0.92f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1);
                float v = y / (float)(size - 1);
                float dy = Mathf.Abs(v - 0.5f);

                bool inTail = (u >= tailLeftX && u <= tailRightX && dy <= thickness * 0.5f);

                // Head triangle: width tapers from full at headLeftX to zero at headRightX
                bool inHead = false;
                if (u >= headLeftX && u <= headRightX)
                {
                    float tHead = Mathf.InverseLerp(headLeftX, headRightX, u);
                    float halfHeight = Mathf.Lerp(0.42f, 0f, tHead);
                    inHead = dy <= halfHeight;
                }

                px[y * size + x] = (inTail || inHead) ? fill : clear;
            }
        }

        tex.SetPixels32(px);
        tex.Apply();

        cachedArrow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedArrow;
    }
}
