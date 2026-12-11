using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads a specified scene when the assigned button is pressed.
/// Fully Inspector driven.
/// </summary>
public class SceneButtonLoader : MonoBehaviour
{
    [Header("UI Reference")]
    [Tooltip("Button that will trigger scene load")]
    [SerializeField] private Button loadButton;

    [Header("Scene Settings")]
    [Tooltip("Name of the scene to load")]
    private string sceneName = "Story Scene";

    [Tooltip("Use LoadSceneAsync (recommended)")]
    [SerializeField] private bool useAsyncLoad = true;
    private SkillTreeManager skillTreeManager;


    private void Awake()
    {

        skillTreeManager = FindFirstObjectByType<SkillTreeManager>();
        if (loadButton != null)
        {
            loadButton.onClick.AddListener(LoadScene);
        }
        else
        {
            Debug.LogWarning("SceneButtonLoader: Button not assigned", this);
        }
    }

    public void LoadScene()
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("SceneButtonLoader: Scene name is empty");
            return;
        }

        if (useAsyncLoad)
        {
            skillTreeManager.unlocked.Clear();
            skillTreeManager.Reset();
            SceneManager.LoadScene(sceneName);
            // StartCoroutine(LoadSceneAsync());
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private System.Collections.IEnumerator LoadSceneAsync()
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);

        while (!op.isDone)
        {
            yield return null;
        }
    }
}
