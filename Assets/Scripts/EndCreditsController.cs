using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the End Credits scene.
/// 1. Plays a video full screen.
/// 2. Skips to Main Menu on key press or when video ends.
/// Requirement: Attach to the Camera in the EndCredits scene. Add a VideoPlayer component.
/// </summary>
[RequireComponent(typeof(VideoPlayer))]
public class EndCreditsController : MonoBehaviour
{
    [Header("Navigation")]
    [Tooltip("Scene to load after credits (usually MainMenu or Title)")]
    public string nextSceneName = "MainMenu";

    private VideoPlayer videoPlayer;
    private bool transitionStarted = false;

    void Awake()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        
        // Setup events
        videoPlayer.loopPointReached += OnVideoEnd;
        videoPlayer.errorReceived += OnVideoError;

        // Ensure settings are correct for fullscreen playback
        videoPlayer.renderMode = VideoRenderMode.CameraNearPlane;
        videoPlayer.targetCamera = GetComponent<Camera>();
        videoPlayer.isLooping = false; // Don't loop credits
        videoPlayer.playOnAwake = true;
    }

    void Update()
    {
        // Allow skipping with Interact or Jump keys (Space/E/Enter)
        if (!transitionStarted && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)))
        {
            LoadNextScene();
        }
    }

    void OnVideoEnd(VideoPlayer vp)
    {
        LoadNextScene();
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"[EndCredits] Video Error: {message}");
        LoadNextScene(); // Fail safe: go to menu
    }

    void LoadNextScene()
    {
        if (transitionStarted) return;
        transitionStarted = true;

        Debug.Log("[EndCredits] Transitioning to Main Menu...");

        // Use LevelLoader if available for smooth transition, otherwise SceneManager
        if (LevelLoader.Instance != null)
        {
            LevelLoader.Instance.LoadScene(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
