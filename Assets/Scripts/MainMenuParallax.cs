using System.Collections.Generic;
using UnityEngine;

public class MainMenuParallax : MonoBehaviour
{
    [System.Serializable]
    public class ParallaxItem
    {
        public RectTransform rectTransform; // Explicitly use RectTransform for UI
        [Tooltip("Higher values mean more movement. Negative values move opposite to mouse.")]
        [Range(-10f, 10f)]
        public float speed = 1f;
        
        [HideInInspector] public Vector2 startAnchoredPos;
    }

    [Header("Settings")]
    public List<ParallaxItem> parallaxItems = new List<ParallaxItem>();
    
    [Tooltip("Smoothing speed for the movement.")]
    public float smoothing = 5f;
    
    [Tooltip("Global multiplier. For UI (1920x1080), try values like 50-300.")]
    public float globalMultiplier = 200f; 

    [Header("Debug")]
    public bool debug = false;

    private void Start()
    {
        // Cache start positions
        for (int i = 0; i < parallaxItems.Count; i++)
        {
            var item = parallaxItems[i];
            
            if (item.rectTransform != null)
            {
                item.startAnchoredPos = item.rectTransform.anchoredPosition;
            }
            else
            {
                Debug.LogWarning($"[MainMenuParallax] Item {i} has no RectTransform assigned!");
            }
        }
    }

    private void Update()
    {
        // 1. Get Mouse Position Normalized (-0.5 to 0.5)
        Vector3 mousePos = Input.mousePosition;
        float offsetX = (mousePos.x / Screen.width) - 0.5f;
        float offsetY = (mousePos.y / Screen.height) - 0.5f;

        // 2. Apply Multiplier
        Vector2 totalOffset = new Vector2(offsetX, offsetY) * globalMultiplier;

        if (debug)
        {
            Debug.Log($"[Parallax] Mouse: {mousePos}, Offset: {totalOffset}, Multiplier: {globalMultiplier}");
        }

        // 3. Apply to Items
        for (int i = 0; i < parallaxItems.Count; i++)
        {
            var item = parallaxItems[i];
            
            if (item.rectTransform != null)
            {
                // Calculate target anchored position
                Vector2 targetPos = item.startAnchoredPos + (totalOffset * item.speed);

                // Smoothly move towards target using UnscaledDeltaTime (works even if game is paused)
                item.rectTransform.anchoredPosition = Vector2.Lerp(
                    item.rectTransform.anchoredPosition, 
                    targetPos, 
                    Time.unscaledDeltaTime * smoothing
                );
            }
        }
    }

    [ContextMenu("Reset to Recommended Values")]
    public void ResetValues()
    {
        smoothing = 5f;
        globalMultiplier = 200f;
        Debug.Log("[MainMenuParallax] Reset values to defaults.");
    }
}
