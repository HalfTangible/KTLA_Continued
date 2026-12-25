using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pauseMenuRoot;
    public GameObject gameOverScreen;
    public GameObject victoryScreen;
    public GameOverMenu gameOverMenu;

    static PauseMenu instance;
    static bool blocksGameplay;

    bool isPaused;
    int releaseGameplayFrame = -1;
    bool isLoading;
    PlayerStats playerStats;
    WaveManager waves;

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

        if (victoryScreen == null)
            victoryScreen = FindSceneObject("Victory Screen");

        // Overlay canvases are often saved at scale 0. Canvas.scaleFactor
        // will not rewrite that when the computed factor is already 1, so a
        // canvas that was inactive at load stays invisible when shown.
        RectTransform canvasRect = transform as RectTransform;
        if (canvasRect != null && canvasRect.localScale.sqrMagnitude < 0.0001f)
            canvasRect.localScale = Vector3.one;

        // The scene ships Game Over active. Hide it while the player is alive
        // so that full-screen canvas cannot cover this menu or eat Escape.
        if (!PlayerIsDead() && gameOverScreen != null)
            gameOverScreen.SetActive(false);

        if (victoryScreen != null)
            victoryScreen.SetActive(false);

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
        DismissPause();
    }

    // Victory uses the same freeze. Hide pause so Escape cannot open it over the win screen.
    public static void DismissForVictory()
    {
        DismissPause();
    }

    static void DismissPause()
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

        if (EndScreenBlocksPause())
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

        // A frozen clock is death or victory. Game Over ships active in the
        // scene, so that object alone must not eat Escape before the player dies.
        if (Time.timeScale <= 0f)
            return false;

        return !EndScreenBlocksPause();
    }

    bool EndScreenBlocksPause()
    {
        if (ScreenIsOpen(victoryScreen))
            return true;

        WaveManager manager = Waves();
        if (manager != null && manager.HasWon)
            return true;

        return PlayerIsDead();
    }

    bool PlayerIsDead()
    {
        PlayerStats stats = Player();
        return stats != null && (stats.IsDead || stats.currentHealth <= 0f);
    }

    static bool ScreenIsOpen(GameObject screen)
    {
        return screen != null && screen.activeInHierarchy;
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

    WaveManager Waves()
    {
        if (waves == null)
        {
            GameObject waveObject = GameObject.Find("WaveManager");
            if (waveObject != null)
                waves = waveObject.GetComponent<WaveManager>();
        }

        return waves;
    }

    static GameObject FindSceneObject(string objectName)
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];
            if (candidate == null || candidate.name != objectName)
                continue;

            if (!candidate.gameObject.scene.IsValid())
                continue;

            return candidate.gameObject;
        }

        return null;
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
