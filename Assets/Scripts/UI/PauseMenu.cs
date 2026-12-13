using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pauseMenuRoot;
    public GameObject gameOverScreen;
    public GameOverMenu gameOverMenu;

    static PauseMenu instance;
    static bool blocksGameplay;

    bool isPaused;
    int releaseGameplayFrame = -1;
    bool isLoading;
    PlayerStats playerStats;

    public static bool BlocksGameplay
    {
        get { return blocksGameplay; }
    }

    // Scene loads keep timeScale and this flag from leaking into the next scene.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ResetBetweenScenes()
    {
        blocksGameplay = false;
        instance = null;
    }

    void Awake()
    {
        instance = this;
        isPaused = false;
        blocksGameplay = false;
        releaseGameplayFrame = -1;

        if (gameOverScreen == null)
            gameOverScreen = GameObject.Find("Game Over Screen");

        if (gameOverMenu == null && gameOverScreen != null)
            gameOverMenu = gameOverScreen.GetComponent<GameOverMenu>();

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        // Resume restores timeScale immediately, but the click that did it is
        // still Fire1 for the rest of this frame. Drop the input block on the
        // following frame so that click cannot also shoot.
        if (!isPaused && blocksGameplay && releaseGameplayFrame >= 0 && Time.frameCount >= releaseGameplayFrame)
        {
            blocksGameplay = false;
            releaseGameplayFrame = -1;
        }

        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (isPaused)
            Resume();
        else if (CanPause())
            PauseGame();
    }

    // Death owns timeScale. Hide the pause UI so it cannot sit under Game Over
    // or accept a Resume that would unfreeze a dead player.
    public static void DismissForGameOver()
    {
        blocksGameplay = true;

        if (instance == null)
            return;

        instance.isPaused = false;
        instance.releaseGameplayFrame = -1;

        if (instance.pauseMenuRoot != null)
            instance.pauseMenuRoot.SetActive(false);
    }

    public void Resume()
    {
        if (!isPaused)
            return;

        if (GameOverBlocksPause())
        {
            DismissForGameOver();
            return;
        }

        isPaused = false;

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);

        Time.timeScale = 1f;
        releaseGameplayFrame = Time.frameCount + 1;
    }

    public void Restart()
    {
        Load(GameOverMenu.GameplaySceneName, true);
    }

    public void LoadMainMenu()
    {
        Load(GameOverMenu.MainMenuSceneName, false);
    }

    void PauseGame()
    {
        if (!CanPause())
            return;

        isPaused = true;
        blocksGameplay = true;
        releaseGameplayFrame = -1;
        Time.timeScale = 0f;

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(true);

        StopPlayerMotion();
    }

    void Load(string sceneName, bool gameplay)
    {
        if (isLoading)
            return;

        isLoading = true;
        isPaused = false;
        blocksGameplay = false;
        releaseGameplayFrame = -1;
        Time.timeScale = 1f;

        if (pauseMenuRoot != null)
            pauseMenuRoot.SetActive(false);

        if (gameOverMenu != null)
        {
            if (gameplay)
                gameOverMenu.Restart();
            else
                gameOverMenu.LoadMainMenu();
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    bool CanPause()
    {
        if (isPaused || isLoading)
            return false;

        // Death already freezes the clock before the Game Over object is shown.
        if (Time.timeScale <= 0f)
            return false;

        return !GameOverBlocksPause();
    }

    bool GameOverBlocksPause()
    {
        if (gameOverScreen != null && gameOverScreen.activeInHierarchy)
            return true;

        PlayerStats stats = Player();
        return stats != null && (stats.IsDead || stats.currentHealth <= 0f);
    }

    PlayerStats Player()
    {
        if (playerStats == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                playerStats = playerObject.GetComponent<PlayerStats>();
        }

        return playerStats;
    }

    void StopPlayerMotion()
    {
        PlayerStats stats = Player();
        if (stats == null)
            return;

        Rigidbody2D body = stats.GetComponent<Rigidbody2D>();
        if (body != null)
            body.velocity = Vector2.zero;
    }
}
