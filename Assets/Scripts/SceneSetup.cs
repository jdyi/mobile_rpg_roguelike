using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneSetup : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadTitleScreen()
    {
        if (SceneManager.GetActiveScene().name == "SampleScene")
        {
            // Create title screen directly in current scene
            GameObject titleManager = new GameObject("TitleScreenManager");
            titleManager.AddComponent<TitleScreen>();
        }
    }
}