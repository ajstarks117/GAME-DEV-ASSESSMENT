using UnityEngine;

/// <summary>
/// Attach to a secondary orthographic camera that renders to a RenderTexture for the minimap.
/// Follows the player and only renders specified layers.
/// </summary>
public class MinimapCamera : MonoBehaviour
{
    [Header("Follow")]
    [Tooltip("Auto-finds PlayerController if left empty.")]
    public Transform target;

    [Header("Zoom")]
    [Tooltip("Orthographic size of the minimap camera (higher = more zoomed out).")]
    public float zoomLevel = 30f;

    [Tooltip("Min / Max zoom when scrolling on the minimap.")]
    public float minZoom = 10f;
    public float maxZoom = 80f;

    [Header("Render Texture (auto-created if empty)")]
    public RenderTexture minimapRT;

    private Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = gameObject.AddComponent<Camera>();

        cam.orthographic = true;
        cam.orthographicSize = zoomLevel;
        cam.depth = -10; // render before main camera
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.08f, 0.18f, 1f); // dark purple to match theme

        // Create render texture if not assigned
        if (minimapRT == null)
        {
            minimapRT = new RenderTexture(512, 512, 0);
            minimapRT.name = "MinimapRT";
        }
        cam.targetTexture = minimapRT;

        // Disable audio listener if present
        var listener = GetComponent<AudioListener>();
        if (listener != null) listener.enabled = false;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) target = pc.transform;
            else return;
        }

        transform.position = new Vector3(target.position.x, target.position.y, -10f);
        cam.orthographicSize = zoomLevel;
    }

    /// <summary>
    /// Adjust zoom from the UI (minimap zoom buttons).
    /// </summary>
    public void AdjustZoom(float delta)
    {
        zoomLevel = Mathf.Clamp(zoomLevel + delta, minZoom, maxZoom);
    }

    public RenderTexture GetRenderTexture()
    {
        return minimapRT;
    }
}
