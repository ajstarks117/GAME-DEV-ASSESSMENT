using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class LevelLoader : MonoBehaviour
{
    public static LevelLoader Instance;

    [Header("Transition Settings")]
    public float fadeDuration = 1.0f;
    public Color fadeColor = Color.black;

    private Canvas transitionCanvas;
    private Image transitionImage;
    private CanvasGroup canvasGroup;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        InitializeCanvas(); // DontDestroyOnLoad is handled by PersistAcrossScenes on this GameObject
    }

    private void InitializeCanvas()
    {
        // 1. Create Canvas GameObject
        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform);
        
        transitionCanvas = canvasObj.AddComponent<Canvas>();
        transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        transitionCanvas.sortingOrder = 999; // Ensure it's on top

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();
        
        // 2. Add CanvasGroup for alpha control
        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f; // Start transparent
        canvasGroup.blocksRaycasts = false; // Don't block clicks when transparent

        // 3. Create Image
        GameObject imageObj = new GameObject("TransitionImage");
        imageObj.transform.SetParent(canvasObj.transform, false);
        
        transitionImage = imageObj.AddComponent<Image>();
        transitionImage.color = fadeColor;
        
        // Stretch to fill
        RectTransform rt = imageObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
    }

    public void LoadScene(string sceneName)
    {
        StartCoroutine(TransitionRoutine(sceneName));
    }

    public void ReloadScene()
    {
        StartCoroutine(TransitionRoutine(SceneManager.GetActiveScene().name));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        // Block raycasts during transition
        canvasGroup.blocksRaycasts = true;

        // FADE OUT (Transparent -> Black)
        yield return StartCoroutine(Fade(0f, 1f));

        // Load Scene
        yield return SceneManager.LoadSceneAsync(sceneName);

        // FADE IN (Black -> Transparent)
        yield return StartCoroutine(Fade(1f, 0f));

        // Unblock raycasts
        canvasGroup.blocksRaycasts = false;
    }

    private IEnumerator Fade(float startAlpha, float endAlpha)
    {
        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime; // Use unscaled so it works if game is paused
            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, timer / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = endAlpha;
    }
}
