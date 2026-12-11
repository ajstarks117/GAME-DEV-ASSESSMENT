using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drifting star background for the skill tree.
/// Supports converge-to-node (while holding) and burst-away (on unlock).
/// </summary>
public class SkillTreeStarfield : MonoBehaviour
{
    public static SkillTreeStarfield Instance { get; private set; }

    [Header("Star Count")]
    public int starCount = 80;

    [Header("Size Range (pixels)")]
    public float minStarSize = 1.5f;
    public float maxStarSize = 4.5f;

    [Header("Drift Speed Range")]
    public float minDriftSpeed = 8f;
    public float maxDriftSpeed = 28f;

    [Header("Twinkle")]
    public float twinkleSpeed  = 1.2f;
    public float minAlpha      = 0.15f;
    public float maxAlpha      = 0.85f;

    [Header("Converge")]
    [Tooltip("How strongly stars are pulled toward the held node at full hold progress.")]
    public float maxConvergeSpeed = 320f;

    [Header("Burst (on unlock)")]
    [Tooltip("Speed at which stars burst outward when a skill is unlocked.")]
    public float burstSpeed    = 600f;
    [Tooltip("How quickly the burst velocity decays back to normal drift.")]
    public float burstDecay    = 3.5f;

    [Header("Colors")]
    public Color[] starColors = new Color[]
    {
        new Color(1f,   1f,   1f,   1f),
        new Color(0.6f, 0.9f, 1f,   1f),
        new Color(0.8f, 0.7f, 1f,   1f),
        new Color(0f,   1f,   1f,   1f),
    };

    // ── internals ────────────────────────────────────────────────────────────
    private struct Star
    {
        public RectTransform rect;
        public Image         image;
        public Vector2       driftVelocity;  // constant base drift
        public Vector2       burstVelocity;  // temporary, decays to zero
        public float         twinkleOffset;
        public float         baseAlpha;
    }

    private Star[]        _stars;
    private RectTransform _canvasRect;
    private RectTransform _containerRect;

    // converge state
    private bool    _converging;
    private Vector2 _convergeTarget;   // container-local coords
    private float   _convergeStrength; // 0→1 driven by hold progress

    // ── public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Call every frame while a node is being held.
    /// nodeRect  : the skill node's RectTransform
    /// progress  : hold progress 0–1
    /// </summary>
    public void SetConverge(RectTransform nodeRect, float progress)
    {
        _converging       = true;
        _convergeTarget   = NodeToContainerLocal(nodeRect);
        _convergeStrength = progress;
    }

    /// <summary>Call when hold is cancelled (pointer up / exit before unlock).</summary>
    public void StopConverge()
    {
        _converging       = false;
        _convergeStrength = 0f;
    }

    /// <summary>Call immediately after a skill is unlocked — stars burst outward.</summary>
    public void BurstFrom(RectTransform nodeRect)
    {
        _converging       = false;
        _convergeStrength = 0f;

        if (_stars == null) return;
        Vector2 origin = NodeToContainerLocal(nodeRect);

        for (int i = 0; i < _stars.Length; i++)
        {
            Vector2 dir = (_stars[i].rect.anchoredPosition - origin);
            if (dir.sqrMagnitude < 0.01f)
                dir = Random.insideUnitCircle.normalized;
            else
                dir = dir.normalized;

            _stars[i].burstVelocity = dir * burstSpeed;
        }
    }

    /// <summary>Returns every star's RectTransform (used by SkillTreeConstellations).</summary>
    public RectTransform[] GetStarRects()
    {
        if (_stars == null) return null;
        var rects = new RectTransform[_stars.Length];
        for (int i = 0; i < _stars.Length; i++) rects[i] = _stars[i].rect;
        return rects;
    }

    // ── Unity ────────────────────────────────────────────────────────────────
    void Awake()
    {
        Instance = this;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) { Debug.LogError("[Starfield] No Canvas found in parents."); return; }
        _canvasRect = canvas.GetComponent<RectTransform>();

        GameObject container = new GameObject("_Starfield");
        container.transform.SetParent(transform, false);
        _containerRect            = container.AddComponent<RectTransform>();
        _containerRect.anchorMin  = Vector2.zero;
        _containerRect.anchorMax  = Vector2.one;
        _containerRect.offsetMin  = Vector2.zero;
        _containerRect.offsetMax  = Vector2.zero;
        container.transform.SetAsFirstSibling();

        CanvasGroup cg       = container.AddComponent<CanvasGroup>();
        cg.interactable      = false;
        cg.blocksRaycasts    = false;

        SpawnStars(container.transform);
    }

    void SpawnStars(Transform parent)
    {
        _stars = new Star[starCount];
        Vector2 area = _canvasRect.rect.size;

        for (int i = 0; i < starCount; i++)
        {
            GameObject go = new GameObject("Star_" + i);
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);

            float size           = Random.Range(minStarSize, maxStarSize);
            rt.sizeDelta         = new Vector2(size, size);
            rt.anchoredPosition  = new Vector2(
                Random.Range(-area.x * 0.5f, area.x * 0.5f),
                Random.Range(-area.y * 0.5f, area.y * 0.5f));

            Image img         = go.AddComponent<Image>();
            Color baseCol     = starColors[Random.Range(0, starColors.Length)];
            float alpha       = Random.Range(minAlpha, maxAlpha);
            img.color         = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);
            img.raycastTarget = false;

            float angle = Random.Range(-25f, 25f) * Mathf.Deg2Rad;
            float speed = Random.Range(minDriftSpeed, maxDriftSpeed);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            _stars[i] = new Star
            {
                rect          = rt,
                image         = img,
                driftVelocity = vel,
                burstVelocity = Vector2.zero,
                twinkleOffset = Random.Range(0f, Mathf.PI * 2f),
                baseAlpha     = alpha
            };
        }
    }

    void Update()
    {
        if (_stars == null) return;

        float dt   = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;
        Vector2 area = _canvasRect.rect.size;
        float halfW  = area.x * 0.5f;
        float halfH  = area.y * 0.5f;

        for (int i = 0; i < _stars.Length; i++)
        {
            ref Star s = ref _stars[i];

            Vector2 pos = s.rect.anchoredPosition;

            // ── Drift (always active — gives stars momentum even while converging) ──
            pos += s.driftVelocity * dt;

            // ── Converge pull ──────────────────────────────────────────────
            if (_converging && _convergeStrength > 0f)
            {
                Vector2 toTarget = _convergeTarget - pos;
                float dist       = toTarget.magnitude;
                float pullSpeed  = maxConvergeSpeed * _convergeStrength;
                float step       = pullSpeed * dt;

                // Snap when very close to avoid jitter
                pos = dist <= step ? _convergeTarget : pos + toTarget / dist * step;

                // Skip wrap while converging — stars should cluster at the node
                s.rect.anchoredPosition = pos;
            }
            else
            {
                // ── Burst ──────────────────────────────────────────────────
                if (s.burstVelocity.sqrMagnitude > 0.1f)
                {
                    pos            += s.burstVelocity * dt;
                    s.burstVelocity = Vector2.Lerp(s.burstVelocity, Vector2.zero, burstDecay * dt);
                }

                // ── Wrap (only when not converging) ────────────────────────
                if (pos.x >  halfW) pos.x = -halfW;
                if (pos.x < -halfW) pos.x =  halfW;
                if (pos.y >  halfH) pos.y = -halfH;
                if (pos.y < -halfH) pos.y =  halfH;

                s.rect.anchoredPosition = pos;
            }

            // ── Twinkle ────────────────────────────────────────────────────
            float t     = Mathf.Sin(time * twinkleSpeed * Mathf.PI * 2f + s.twinkleOffset);
            float alpha = Mathf.Lerp(minAlpha, s.baseAlpha, t * 0.5f + 0.5f);
            Color c     = s.image.color;
            s.image.color = new Color(c.r, c.g, c.b, alpha);
        }
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    Vector2 NodeToContainerLocal(RectTransform nodeRect)
    {
        // Get the canvas camera (null for Screen Space Overlay)
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera : null;

        // World → screen → container local space (same coords as anchoredPosition)
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, nodeRect.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _containerRect, screenPoint, cam, out Vector2 localPoint);
        return localPoint;
    }
}
