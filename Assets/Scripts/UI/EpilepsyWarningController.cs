using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EpilepsyWarningController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup contentCanvasGroup;

    [Header("Settings")]
    [Tooltip("Time in seconds to fade in/out.")]
    [SerializeField] private float fadeDuration = 1.5f;

    [Tooltip("Time in seconds to keep the warning fully visible.")]
    [SerializeField] private float displayDuration = 3.0f;

    [Tooltip("Name of the scene to load after the warning.")]
    [SerializeField] private string nextSceneName = "MainMenu";

    [Tooltip("Allow the user to skip the warning by pressing any key?")]
    [SerializeField] private bool allowSkip = true;

    private bool _isSkipping = false;

    private void Start()
    {
        // Ensure alpha starts at 0
        if (contentCanvasGroup != null)
        {
            contentCanvasGroup.alpha = 0f;
        }

        StartCoroutine(WarningSequence());
    }

    private void Update()
    {
        if (allowSkip && !_isSkipping && Input.anyKeyDown)
        {
            _isSkipping = true;
            Debug.Log("Skipping Epilepsy Warning...");
            // Stop the sequence and immediately go to fade out or load
            StopAllCoroutines();
            StartCoroutine(SkipSequence());
        }
    }

    private IEnumerator WarningSequence()
    {
        // Fade In
        yield return StartCoroutine(FadeGroup(0f, 1f, fadeDuration));

        // Hold
        yield return new WaitForSeconds(displayDuration);

        // Fade Out
        yield return StartCoroutine(FadeGroup(1f, 0f, fadeDuration));

        // Load Next Scene
        LoadNextScene();
    }

    private IEnumerator SkipSequence()
    {
        // Fade out quickly if skipping
        if (contentCanvasGroup != null)
        {
            float currentAlpha = contentCanvasGroup.alpha;
            yield return StartCoroutine(FadeGroup(currentAlpha, 0f, 0.5f));
        }
        
        LoadNextScene();
    }

    private IEnumerator FadeGroup(float start, float end, float duration)
    {
        if (contentCanvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            contentCanvasGroup.alpha = Mathf.Lerp(start, end, elapsed / duration);
            yield return null;
        }
        contentCanvasGroup.alpha = end;
    }

    private void LoadNextScene()
    {
        Debug.Log($"Loading scene: {nextSceneName}");
        // Check if scene exists in build settings to avoid crash/error
        if (Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogError($"Scene '{nextSceneName}' cannot be loaded. Check Build Settings!");
            // Fallback to index 1 if possible, or just stay here
            if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1); // Usually MainMenu is index 1
            }
        }
    }
}
