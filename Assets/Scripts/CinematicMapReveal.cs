using UnityEngine;
using System.Collections;
using UnityEngine.UI;

/// <summary>
/// Handles the cinematic map reveal sequence:
/// 1. Disables Player Input & Camera Follow.
/// 2. Zooms out the camera to reveal the large map.
/// 3. Fades a UI overlay to black (alpha 0 -> 1).
/// 
/// Usage: Attach to an empty object, assign references, call StartCinematic() via Event.
/// </summary>
public class CinematicMapReveal : MonoBehaviour
{
    [Header("Shake & Audio Settings")]
    public float initialShakeDuration = 2.5f; // Shake before zoom
    public float shakeMagnitude = 0.3f;
    public AudioClip cinematicAudio;
    public AudioSource audioSource; // Optional, will add if missing

    [Header("Camera Zoom Settings")]
    public Camera mainCamera;
    public MonoBehaviour cameraFollowScript; // Reference to CameraFollow to disable it
    public float targetOrthoSize = 40f;      // How far to zoom out
    public float zoomDuration = 5f;          // How long the zoom takes

    [Header("Fade Settings")]
    public float fadeDuration = 4f;          // How long the fade takes
    // fadeDelay is now relative to the START of the ZOOM (after shake)
    public float fadeDelay = 1f;             

    [Header("Scene Transition")]
    public string nextSceneName = "EndCredits"; // Name of the scene to load after fade

    [Header("Player Control")]
    public PlayerController player;

    private bool isPlaying = false;
    private float currentFadeAlpha = 0f;
    private Texture2D blackTexture;

    void Start()
    {
        // Create a 1x1 black texture for the fade effect
        blackTexture = new Texture2D(1, 1);
        blackTexture.SetPixel(0, 0, Color.black);
        blackTexture.Apply();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    // Use OnGUI to draw the fade over EVERYTHING (simplest script-only method)
    void OnGUI()
    {
        if (currentFadeAlpha > 0f)
        {
            GUI.color = new Color(0, 0, 0, currentFadeAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), blackTexture);
        }
    }

    // Call this via UnityEvent (e.g., from DialogueManager OnEnd or an Interaction Trigger)
    [ContextMenu("Test Cinematic")]
    public void StartCinematic()
    {
        if (isPlaying) return;
        StartCoroutine(RevealRoutine());
    }

    private IEnumerator RevealRoutine()
    {
        isPlaying = true;
        Debug.Log("CinematicMapReveal: Starting sequence...");

        // 1. Lock Player
        if (player != null)
        {
            player.inputLocked = true;
            if (player.GetComponent<Rigidbody2D>() != null)
                player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }

        // 2. Disable standard Camera Follow
        if (cameraFollowScript != null)
        {
            cameraFollowScript.enabled = false;
        }

        if (mainCamera == null) mainCamera = Camera.main;
        
        // Ensure background is black so empty space looks correct
        Color originalBG = mainCamera.backgroundColor;
        mainCamera.backgroundColor = Color.black; 

        // ---------------------------------------------------------
        // START CINEMATIC (Zoom + Shake + Audio -> Then Fade)
        // ---------------------------------------------------------

        // STOP Background Music
        if (MusicManager.instance != null)
        {
            MusicManager.instance.PauseMusic(); // or StopMusic() if available, but Pause is safer if we want to resume later (though here it's end game)
        }
        
        // Start Audio Immediately
        if (cinematicAudio != null && audioSource != null)
        {
            audioSource.PlayOneShot(cinematicAudio);
        }

        Vector3 startCamPos = mainCamera.transform.position;
        float startSize = mainCamera.orthographicSize;
        
        float timer = 0f;

        // We run the loop for the duration of the LONGEST effect (zoom or fade+delay)
        float totalTime = Mathf.Max(zoomDuration, fadeDelay + fadeDuration);

        while (timer < totalTime)
        {
            timer += Time.deltaTime;

            // --- Handle Shake ---
            // Shake happens during the initial phase (e.g. while zooming out)
            Vector3 shakeOffset = Vector3.zero;
            if (timer < initialShakeDuration)
            {
                float x = Random.Range(-1f, 1f) * shakeMagnitude;
                float y = Random.Range(-1f, 1f) * shakeMagnitude;
                shakeOffset = new Vector3(x, y, 0);
            }

            // --- Handle Zoom ---
            float currentOrthoSize = startSize;
            if (timer <= zoomDuration)
            {
                float t = timer / zoomDuration;
                // Use SmoothStep for nicer ease-in/out
                t = Mathf.SmoothStep(0f, 1f, t); 
                currentOrthoSize = Mathf.Lerp(startSize, targetOrthoSize, t);
            }
            else
            {
                currentOrthoSize = targetOrthoSize;
            }
            
            // Apply Zoom
            mainCamera.orthographicSize = currentOrthoSize;
            
            // Apply Shake (relative to start pos because camera follow is disabled)
            mainCamera.transform.position = startCamPos + shakeOffset;

            // --- Handle Fade ---
            // Calculate alpha based on time (starts after fadeDelay)
            if (timer > fadeDelay)
            {
                float fadeTimer = timer - fadeDelay;
                currentFadeAlpha = Mathf.Clamp01(fadeTimer / fadeDuration);
            }

            yield return null;
        }

        currentFadeAlpha = 1f; // Ensure fully black
        mainCamera.orthographicSize = targetOrthoSize;
        mainCamera.transform.position = startCamPos; // Reset position (remove shake offset)
        
        Debug.Log("CinematicMapReveal: Sequence Complete. Screen is Black.");
        
        // Transition to End Credits
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            Debug.Log($"CinematicMapReveal: Loading next scene '{nextSceneName}'...");
            if (LevelLoader.Instance != null)
                LevelLoader.Instance.LoadScene(nextSceneName);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
    }
}
