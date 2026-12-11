using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(VideoPlayer))]
public class VideoEndLoadScene : MonoBehaviour
{
    private VideoPlayer videoPlayer;

    [Header("Scene to Load After Video Ends")]
    public string sceneName = "SampleScene";

    void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();

        // Subscribe to video end event
        videoPlayer.loopPointReached += OnVideoEnd;
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("Video skipped. Loading scene: " + sceneName);
            SceneManager.LoadScene(sceneName);
        }
    }

    void OnVideoEnd(VideoPlayer vp)
    {
        Debug.Log("Video finished. Loading scene: " + sceneName);

        SceneManager.LoadScene(sceneName);
    }
}
