using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Simple effect for UI elements: Moves them in a direction and fades them out.
/// destroyOnEnd = true by default.
/// </summary>
public class UIFloatingEffect : MonoBehaviour
{
    [Header("Movement")]
    public Vector2 moveDirection = Vector2.up;
    public float moveSpeed = 100f; // Pixels per second for UI

    [Header("Fade")]
    public float lifetime = 1.5f;
    public bool fadeOut = true;
    public float fadeDelay = 0.5f; // Wait before fading

    private float timer;
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI tmpText;
    private Image uiImage;
    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        
        // Try to find fade target
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) tmpText = GetComponent<TextMeshProUGUI>();
        if (canvasGroup == null && tmpText == null) uiImage = GetComponent<Image>();
    }

    void Update()
    {
        // 1. Move
        transform.position += (Vector3)(moveDirection.normalized * moveSpeed * Time.deltaTime);

        // 2. Timer
        timer += Time.deltaTime;

        // 3. Fade
        if (fadeOut && timer > fadeDelay)
        {
            float fadeDuration = lifetime - fadeDelay;
            float t = (timer - fadeDelay) / fadeDuration;
            float alpha = Mathf.Lerp(1f, 0f, t);

            SetAlpha(alpha);
        }

        // 4. Destroy
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    void SetAlpha(float a)
    {
        if (canvasGroup != null) canvasGroup.alpha = a;
        else if (tmpText != null)
        {
            Color c = tmpText.color;
            c.a = a;
            tmpText.color = c;
        }
        else if (uiImage != null)
        {
            Color c = uiImage.color;
            c.a = a;
            uiImage.color = c;
        }
    }

    public void Setup(Vector2 dir, float speed, float time)
    {
        moveDirection = dir;
        moveSpeed = speed;
        lifetime = time;
    }
}
