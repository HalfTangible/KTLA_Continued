using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    public const string GameplaySceneName = "SampleScene";
    public const string MainMenuSceneName = "MainMenu";

    bool isLoading;

    // Runs before any scene Awake, including a reload that was started while
    // the clock was frozen. Scene objects also restore time in WaveManager.Awake.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RestoreTimeScale()
    {
        Time.timeScale = 1f;
    }

    public void Restart()
    {
        LoadScene(GameplaySceneName);
    }

    public void LoadMainMenu()
    {
        LoadScene(MainMenuSceneName);
    }

    void LoadScene(string sceneName)
    {
        if (isLoading)
            return;

        isLoading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
