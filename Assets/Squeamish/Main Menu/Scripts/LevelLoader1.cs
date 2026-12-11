using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LevelLoader1 : MonoBehaviour
{
    [SerializeField] int sceneIndex;
    [SerializeField] Slider slider;
    [SerializeField] TMP_Text progressText;

    void Start()
    {
        LoadLevel(sceneIndex);
    }

    public void LoadLevel (int sceneIndex)
    {
        StartCoroutine(LoadAsynchronously (sceneIndex));
    }

    IEnumerator LoadAsynchronously (int sceneIndex)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneIndex);

        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / .9f);
            
            slider.value = progress;
            progressText.text = "LOADING " + "SCENE - " + progress * 100f + "%";
            
            yield return null;
        }
    }
}
