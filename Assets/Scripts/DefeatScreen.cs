using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class DefeatScreen : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI highScoreText;

    [Header("Scene Names")]
    public string gameSceneName = "SampleScene";   // Your main game scene
    public string mainMenuSceneName = "MainMenu";  // Optional

    void Start()
    {
        // Display the scores that were passed from the game
        if (scoreText != null)
            scoreText.text = "Score: " + WaveManager.FinalScore;

        if (highScoreText != null)
        {
            if (WaveManager.IfNewHighScore)
                highScoreText.text = "New High Score! ";
            else
                highScoreText.text = "High Score: " + WaveManager.FinalHighScore;
        }
    }

    // ----- Button Functions -----

    public void PlayAgain()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Optional – if you want a "Back to Menu" button later
    public void BackToMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
