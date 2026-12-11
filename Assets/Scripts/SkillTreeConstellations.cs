using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws fading constellation lines between nearby stars and between stars and
/// the mouse cursor — mirroring the main menu StarlineGraphic behaviour.
///
/// SETUP: Add this component to the SAME GameObject as SkillTreeStarfield
/// (or any sibling/child that shares the canvas). It self-configures on Start.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class SkillTreeConstellations : Graphic
{
    [Header("Distances (canvas units)")]
    public float connectDist = 160f;   // star ↔ star line max distance
    public float cursorReach = 220f;   // star ↔ cursor line max distance

    [Header("Line Width (pixels)")]
    public float lineWidth = 1.4f;

    [Header("Colors")]
    public Color starToStarColor = new Color(0f,   1f,   1f,   1f);  // cyan
    public Color cursorColor     = new Color(0.8f, 0.6f, 1f,   1f);  // soft purple

    // ── internals ────────────────────────────────────────────────────────────
    private SkillTreeStarfield _starfield;
    private RectTransform[]    _starRects;

    protected override void Start()
    {
        base.Start();

        // Don't block any clicks / raycasts
        raycastTarget = false;

        // Pull star rects from sibling/parent SkillTreeStarfield
        _starfield = GetComponentInParent<SkillTreeStarfield>();
        if (_starfield == null)
            _starfield = GetComponent<SkillTreeStarfield>();

        if (_starfield == null)
        {
            Debug.LogError("[SkillTreeConstellations] No SkillTreeStarfield found.");
            return;
        }

        // We need to re-fetch every frame because the starfield may not have
        // spawned yet on the same Start() call — use Update to lazy-init.
    }

    void Update()
    {
        // Lazy-fetch once stars are spawned
        if (_starRects == null && _starfield != null)
            _starRects = _starfield.GetStarRects();

        // Redraw every frame
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_starRects == null || _starRects.Length == 0) return;

        // Convert every star's anchoredPosition to local space of THIS RectTransform
        // Stars use center-anchors, so anchoredPosition IS the local offset from canvas centre.
        // We just need to map that into our rect's local space.
        var sp = new Vector2[_starRects.Length];
        for (int i = 0; i < _starRects.Length; i++)
        {
            if (_starRects[i] == null) continue;
            // anchoredPosition is relative to the star container's pivot (centre of canvas).
            // Since our graphic stretches the full canvas, the same offset applies directly.
            sp[i] = _starRects[i].anchoredPosition;
        }

        // Mouse → canvas local space
        Vector2 mouse;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, Input.mousePosition, null, out mouse);

        for (int i = 0; i < sp.Length; i++)
        {
            if (_starRects[i] == null) continue;

            // ── Star → cursor ────────────────────────────────────────────
            float dc = Vector2.Distance(sp[i], mouse);
            if (dc < cursorReach)
            {
                float a = Mathf.Pow(1f - dc / cursorReach, 1.6f);
                Color cA = new Color(cursorColor.r, cursorColor.g, cursorColor.b, a * 0.90f);
                Color cB = new Color(cursorColor.r, cursorColor.g, cursorColor.b, a * 0.04f);
                AddLine(vh, sp[i], mouse, cA, cB);
            }

            // ── Star → nearby stars ───────────────────────────────────────
            for (int j = i + 1; j < sp.Length; j++)
            {
                if (_starRects[j] == null) continue;
                float d = Vector2.Distance(sp[i], sp[j]);
                if (d < connectDist)
                {
                    float a = Mathf.Pow(1f - d / connectDist, 2f);
                    Color c = new Color(starToStarColor.r, starToStarColor.g,
                                        starToStarColor.b, a * 0.55f);
                    AddLine(vh, sp[i], sp[j], c, c);
                }
            }
        }
    }

    // Draws a quad between two points with per-endpoint colors
    void AddLine(VertexHelper vh, Vector2 a, Vector2 b, Color colA, Color colB)
    {
        Vector2 dir  = (b - a).normalized;
        Vector2 perp = new Vector2(-dir.y, dir.x) * (lineWidth * 0.5f);

        int idx = vh.currentVertCount;

        AddVert(vh, a + perp, colA);
        AddVert(vh, a - perp, colA);
        AddVert(vh, b - perp, colB);
        AddVert(vh, b + perp, colB);

        vh.AddTriangle(idx,     idx + 1, idx + 2);
        vh.AddTriangle(idx + 2, idx + 3, idx);
    }

    void AddVert(VertexHelper vh, Vector2 pos, Color col)
    {
        var vert  = UIVertex.simpleVert;
        vert.position = pos;
        vert.color    = col;
        vh.AddVert(vert);
    }
}
