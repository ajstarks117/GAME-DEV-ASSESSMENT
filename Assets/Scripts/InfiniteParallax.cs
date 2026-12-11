using UnityEngine;

public class InfiniteParallax : MonoBehaviour
{
    public Transform cam;
    public bool followCamera = false;   // TRUE for background, FALSE for foreground
    public float parallaxSpeed = 0.5f;  // Only used when followCamera = true

    [Tooltip("Lock this layer to the bottom of the camera view (use for foreground trees/vegetation)")]
    public bool lockToBottom = false;
    [Tooltip("Offset from the bottom edge of the camera (negative = further down)")]
    public float bottomOffset = 0f;

    private Transform[] tiles;
    private float tileWidth;
    private Camera camComponent;

    void Start()
    {
        tiles = new Transform[transform.childCount];
        for (int i = 0; i < transform.childCount; i++)
            tiles[i] = transform.GetChild(i);

        tileWidth = tiles[0].GetComponent<SpriteRenderer>().bounds.size.x;
        camComponent = cam != null ? cam.GetComponent<Camera>() : Camera.main;
    }

    void LateUpdate()
    {
        // Background parallax
        if (followCamera)
        {
            transform.position = new Vector3(
                cam.position.x * parallaxSpeed,
                transform.position.y,
                transform.position.z
            );
        }

        // Lock to bottom of camera view
        if (lockToBottom && camComponent != null)
        {
            float bottomEdge = cam.position.y - camComponent.orthographicSize;
            transform.position = new Vector3(
                transform.position.x,
                bottomEdge + bottomOffset,
                transform.position.z
            );
        }

        // Tile looping
        foreach (Transform t in tiles)
        {
            if (t.position.x + tileWidth < cam.position.x - camComponent.orthographicSize * camComponent.aspect)
            {
                float rightMost = GetRightMostX();
                t.position = new Vector3(rightMost + tileWidth, t.position.y, t.position.z);
            }
        }
    }

    float GetRightMostX()
    {
        float max = tiles[0].position.x;
        foreach (Transform t in tiles)
            if (t.position.x > max)
                max = t.position.x;
        return max;
    }
}
