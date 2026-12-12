using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;


public class MenuScript : MonoBehaviour
{
    [SerializeField] private Button StartButton;
    [SerializeField] private Button QuitButton;
    // Start is called before the first frame update
    void Start()
    {
        if (StartButton != null)
        {
            StartButton.onClick.RemoveAllListeners();
            StartButton.onClick.AddListener(() =>
            {
                StartCoroutine(SwitchToBuildSceneCoroutine());
            });
        }

        if (QuitButton != null)
        {
            QuitButton.onClick.RemoveAllListeners();
            QuitButton.onClick.AddListener(() =>
            {
                Application.Quit();
            });
        }
    }

    private IEnumerator SwitchToBuildSceneCoroutine()
    {
        if (string.IsNullOrWhiteSpace("SampleScene"))
        {
            Debug.LogError("PlayerWait: buildSceneName is empty. Set the scene name in the Inspector.");
            yield break;
        }

        string menuName = string.IsNullOrWhiteSpace("") ? SceneManager.GetActiveScene().name : "";

        Debug.Log($"PlayerWait: Loading build scene 'Sample Scene' (single mode). This will unload other loaded scenes including '{menuName}'.");

        var loadOp = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
        yield return loadOp;

        if (!string.IsNullOrWhiteSpace(menuName) && SceneManager.GetSceneByName(menuName).isLoaded)
        {
            var unloadOp = SceneManager.UnloadSceneAsync(menuName);
            if (unloadOp != null)
                yield return unloadOp;
        }

        Debug.Log("PlayerWait: Scene transition complete.");
    }
}
