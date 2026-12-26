using UnityEngine;

public class LowHealthHealReminder : MonoBehaviour
{
    [Tooltip("Show the reminder when current health is at or below this fraction of max health.")]
    [Range(0f, 1f)]
    public float healthThreshold = 0.4f;

    public TMPro.TextMeshProUGUI reminderText;
    public string reminderMessage = "Low Health - Press E to heal (uses light)";

    PlayerStats player;
    WaveManager waves;
    GameObject gameOverScreen;
    GameObject victoryScreen;

    void Awake()
    {
        SetVisible(false);
    }

    void Update()
    {
        SetVisible(ShouldShow());
    }

    bool ShouldShow()
    {
        PlayerStats stats = Player();
        if (stats == null || stats.IsDead || stats.currentHealth <= 0f)
            return false;

        if (stats.maxHealth <= 0f)
            return false;

        if (stats.currentHealth / stats.maxHealth > healthThreshold)
            return false;

        // E only heals while the player still has light to spend.
        if (!stats.canHeal())
            return false;

        if (PauseMenu.BlocksGameplay || Time.timeScale <= 0f)
            return false;

        WaveManager manager = Waves();
        if (manager != null && manager.HasWon)
            return false;

        if (ScreenIsOpen(GameOver()) || ScreenIsOpen(Victory()))
            return false;

        return true;
    }

    void SetVisible(bool visible)
    {
        if (reminderText == null)
            return;

        if (visible)
            reminderText.text = reminderMessage;

        if (reminderText.gameObject.activeSelf != visible)
            reminderText.gameObject.SetActive(visible);
    }

    PlayerStats Player()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null)
                player = playerObject.GetComponent<PlayerStats>();
        }

        return player;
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

    GameObject GameOver()
    {
        if (gameOverScreen == null)
            gameOverScreen = GameObject.Find("Game Over Screen");

        return gameOverScreen;
    }

    GameObject Victory()
    {
        if (victoryScreen == null)
            victoryScreen = FindSceneObject("Victory Screen");

        return victoryScreen;
    }

    static bool ScreenIsOpen(GameObject screen)
    {
        return screen != null && screen.activeInHierarchy;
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
}
