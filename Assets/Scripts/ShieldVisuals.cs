using UnityEngine;

public class ShieldVisuals : MonoBehaviour
{
    [Header("Settings")]
    public float radius = 0.9f;
    public float yOffset = 0.75f; // Raises the shield center
    public Color coreColor = new Color(0f, 0.5f, 1f, 0.3f); // Cyan transparent
    public Color rimColor = new Color(0.5f, 0.8f, 1f, 0.8f); // Bright blue rim
    public float pulseSpeed = 2f;

    public float pulseAmount = 0.05f;

    [Header("VFX")]
    public GameObject breakVFXPrefab; // Assign particle effect here later

    private PlayerPowerupBuffer buffer;
    private GameObject visualRoot;
    private Transform coreTransform;
    private LineRenderer rimLine;

    void Start()
    {
        buffer = GetComponent<PlayerPowerupBuffer>();
        if (buffer == null)
        {
            Debug.LogError("ShieldVisuals requires PlayerPowerupBuffer!");
            enabled = false;
            return;
        }

        CreateVisuals();
    }

    void CreateVisuals()
    {
        // Root object to toggle
        visualRoot = new GameObject("ShieldVisualsRoot");
        visualRoot.transform.SetParent(transform);
        visualRoot.transform.localPosition = new Vector3(0, yOffset, 0);

        // 1. CORE (Soft radial gradient sprite)
        GameObject coreObj = new GameObject("Core");
        coreObj.transform.SetParent(visualRoot.transform);
        coreObj.transform.localPosition = Vector3.zero;
        coreTransform = coreObj.transform;

        SpriteRenderer sr = coreObj.AddComponent<SpriteRenderer>();
        sr.sprite = CreateCircleSprite(128);
        sr.color = coreColor;
        sr.sortingOrder = 5; // On top of player

        // Scale core to match radius (Sprite is 100px per unit usually, but we set it to 1 unit size)
        coreObj.transform.localScale = Vector3.one * (radius * 2f);

        // 2. RIM (LineRenderer circle)
        GameObject rimObj = new GameObject("Rim");
        rimObj.transform.SetParent(visualRoot.transform);
        rimObj.transform.localPosition = Vector3.zero;
        
        rimLine = rimObj.AddComponent<LineRenderer>();
        rimLine.useWorldSpace = false;
        rimLine.loop = true;
        rimLine.positionCount = 60;
        rimLine.startWidth = 0.05f;
        rimLine.endWidth = 0.05f;
        rimLine.material = new Material(Shader.Find("Sprites/Default")); // Basic white material
        rimLine.startColor = rimColor;
        rimLine.endColor = rimColor;
        rimLine.sortingOrder = 6;

        DrawCircle(rimLine, radius);

        visualRoot.SetActive(false);
    }

    private bool wasActive = false;
    private Coroutine breakCoroutine;

    void Update()
    {
        if (buffer == null || visualRoot == null) return;

        bool isActive = buffer.shieldActive;

        // ACTIVATION: Turned ON this frame
        if (isActive && !wasActive)
        {
            if (breakCoroutine != null) StopCoroutine(breakCoroutine);
            
            visualRoot.SetActive(true);
            visualRoot.transform.localScale = Vector3.one; // Reset scale
            ResetAlpha(1f); // Reset alpha
        }
        // DEACTIVATION: Turned OFF this frame (Broken)
        else if (!isActive && wasActive)
        {
            if (visualRoot.activeInHierarchy)
            {
                breakCoroutine = StartCoroutine(BreakAnimation());
            }
        }

        wasActive = isActive;

        if (isActive)
        {
            // Allow runtime adjustment of Y Offset
            visualRoot.transform.localPosition = new Vector3(0, yOffset, 0);

            Animate();
        }
    }

    void Animate()
    {
        // Pulse Effect (only if not breaking)
        float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        visualRoot.transform.localScale = Vector3.one * scale;

        // Rim Pulse
        float alpha = 0.6f + Mathf.Sin(Time.time * pulseSpeed * 1.5f) * 0.2f;
        SetRimAlpha(alpha);
    }

    System.Collections.IEnumerator BreakAnimation()
    {
        // 0. Placeholder for VFX
        if (breakVFXPrefab != null)
        {
            Instantiate(breakVFXPrefab, transform.position, Quaternion.identity);
        }

        float duration = 0.3f;
        float elapsed = 0f;
        Vector3 startScale = visualRoot.transform.localScale;
        Vector3 endScale = startScale * 1.5f; // Expand

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            
            // 1. Expand
            visualRoot.transform.localScale = Vector3.Lerp(startScale, endScale, t);

            // 2. Fade Out
            float alpha = Mathf.Lerp(1f, 0f, t);
            SetCoreAlpha(alpha);
            SetRimAlpha(alpha);

            yield return null;
            elapsed += Time.deltaTime;
        }

        visualRoot.SetActive(false);
    }

    void SetRimAlpha(float a)
    {
        if (rimLine == null) return;
        Color c = rimColor;
        c.a = a;
        rimLine.startColor = c;
        rimLine.endColor = c;
    }

    void SetCoreAlpha(float a)
    {
        // Core sprite alpha is multiplied by coreColor.a
        // To fade out, we scale the overall color alpha
        Transform core = visualRoot.transform.Find("Core");
        if (core != null)
        {
            SpriteRenderer sr = core.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color c = coreColor;
                c.a = coreColor.a * a; // Fade from base alpha to 0
                sr.color = c;
            }
        }
    }

    void ResetAlpha(float a)
    {
        SetCoreAlpha(a);
        SetRimAlpha(rimColor.a); // Restore rim base alpha logic handles it in Animate
    }

    void DrawCircle(LineRenderer line, float r)
    {
        float angleStep = 360f / line.positionCount;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * r;
            float y = Mathf.Sin(angle) * r;
            line.SetPosition(i, new Vector3(x, y, 0));
        }
    }

    // Generates a soft radial gradient texture
    Sprite CreateCircleSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size);
        Color[] colors = new Color[size * size];
        float center = size / 2f;
        float radiusPixels = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float t = Mathf.Clamp01(dist / radiusPixels);
                
                // Fresnel/Bubble Effect:
                // Transparent center, increasing opacity towards the edge.
                
                if (t >= 1f)
                {
                    colors[y * size + x] = Color.clear;
                }
                else
                {
                    // Alpha curve: starts at 0.1 (center), ramps up to 0.6 (edge)
                    // t^3 curve pushes the opacity change to the outer rim
                    float edgeBias = Mathf.Pow(t, 3f); 
                    float a = 0.1f + (edgeBias * 0.5f); 
                    
                    colors[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
        }

        texture.SetPixels(colors);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size); // 100 PPU -> size units
    }
}
