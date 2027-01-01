using System.Collections;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    const string HighScorePrefsKey = "HighScore";

    [Header("Enemy Setup")]
    public GameObject enemyPrefab;               // Drag your red hexagon enemy prefab here
    public Transform[] spawnPoints;              // Optional: empty GameObjects placed around the map
    public float spawnRadius = 14f;              // Used if you don't assign spawn points

    [Header("Wave Settings")]
    public int startingEnemyCount = 3;
    public int enemiesPerWaveIncrease = 1;
    public float timeBetweenWaves = 4.5f;
    public float spawnStagger = 1f;              // Delay between each enemy spawn
    [Tooltip("Most enemies that can be alive at once. Extra wave members wait until a slot opens.")]
    public int maxConcurrentEnemies = 7;
    [Tooltip("Clearing this many waves wins. 0 or less means the run never ends.")]
    public int maxWaves = 10;
    public int currentScore = 0;
    public int highScore = 0;

    [Header("Enemy Speed Ramp")]
    [Tooltip("Chase speed on wave 1. Kept below the player's low-energy speed of 4.")]
    public float enemySpeedWave1 = 3.5f;
    [Tooltip("Chase speed on the final wave. Endless runs reach this by wave 10.")]
    public float enemySpeedFinalWave = 5.5f;

    [Header("Light Orbs")]
    public GameObject lightOrbPrefab;
    [Tooltip("Energy in an orb dropped during wave 1.")]
    public float baseOrbEnergy = 30f;
    [Tooltip("Energy subtracted from each orb for every wave after the first.")]
    public float orbEnergyLostPerWave = 2f;
    [Tooltip("Lowest energy a dropped orb can hold.")]
    public float minOrbEnergy = 12f;

    [Header("Runtime Info (Read Only)")]
    public int currentWave = 0;
    public int enemiesAlive = 0;
    public int enemiesRemainingToSpawn = 0;

    [Header("UI References")]
    public TMPro.TextMeshProUGUI waveText;
    public TMPro.TextMeshProUGUI enemiesLeftText;
    public TMPro.TextMeshProUGUI scoreText;
    public TMPro.TextMeshProUGUI finalScoreText;
    public TMPro.TextMeshProUGUI highScoreText;
    public GameObject victoryScreen;
    public TMPro.TextMeshProUGUI victoryFinalScoreText;
    public TMPro.TextMeshProUGUI victoryHighScoreText;

    private bool isSpawning = false;
    private bool spawningStopped = false;
    private bool newHighScore = false;
    private GameObject player;

    public bool HasWon { get; private set; }

    void Awake()
    {
        // Death and victory set timeScale to 0. Restore it as soon as this scene
        // loads so the fade-in and the first wave are not stuck on a frozen clock.
        Time.timeScale = 1f;
        HasWon = false;
        LoadHighScore();
        ResolveVictoryScreen();

        if (victoryScreen != null)
            victoryScreen.SetActive(false);
    }

    void Start()
    {
        ResolvePlayer();
        ResolveVictoryScreen();

        if (victoryScreen != null)
            victoryScreen.SetActive(false);

        // Start the first wave after a short delay
        StartCoroutine(StartNextWave());
    }

    void ResolvePlayer()
    {
        if (player == null)
            player = GameObject.Find("Player");
    }

    void ResolveVictoryScreen()
    {
        if (victoryScreen == null)
            victoryScreen = FindSceneObject("Victory Screen");

        if (victoryScreen == null)
            return;

        if (victoryFinalScoreText == null)
        {
            Transform finalLine = victoryScreen.transform.Find("FinalScore");
            if (finalLine != null)
                victoryFinalScoreText = finalLine.GetComponent<TMPro.TextMeshProUGUI>();
        }

        if (victoryHighScoreText == null)
        {
            Transform highLine = victoryScreen.transform.Find("HighScore");
            if (highLine != null)
                victoryHighScoreText = highLine.GetComponent<TMPro.TextMeshProUGUI>();
        }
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

    void UpdateUI()
    {
        if (waveText != null)
        {
            if (maxWaves > 0)
                waveText.text = "Wave: " + currentWave + " / " + maxWaves;
            else
                waveText.text = "Wave: " + currentWave;
        }

        if (enemiesLeftText != null)
            enemiesLeftText.text = "Enemies: " + EnemiesRemainingInWave();

        if (scoreText != null)
            scoreText.text = "Score: " + currentScore;

        ApplyScoreReadout(finalScoreText, highScoreText);
        ApplyScoreReadout(victoryFinalScoreText, victoryHighScoreText);
    }

    void ApplyScoreReadout(TMPro.TextMeshProUGUI finalLine, TMPro.TextMeshProUGUI highLine)
    {
        if (highLine != null)
        {
            if (newHighScore)
                highLine.text = "New High Score!!: " + highScore;
            else
                highLine.text = "High Score: " + highScore;
        }

        if (finalLine != null)
            finalLine.text = "Final Score: " + currentScore;
    }

    public float OrbEnergyForCurrentWave()
    {
        int wave = Mathf.Max(1, currentWave);
        float energy = baseOrbEnergy - (wave - 1) * orbEnergyLostPerWave;
        return Mathf.Max(minOrbEnergy, energy);
    }

    public void DropLightOrb(Vector3 position)
    {
        if (lightOrbPrefab == null)
            return;

        GameObject orb = Instantiate(lightOrbPrefab, position, Quaternion.identity);
        LightOrbPickup pickup = orb.GetComponent<LightOrbPickup>();
        if (pickup != null)
            pickup.SetEnergy(OrbEnergyForCurrentWave());
    }

    // Called by EnemyStats when an enemy dies
    public void OnEnemyDied()
    {
        enemiesAlive = Mathf.Max(0, enemiesAlive - 1);

        UpdateUI();

        if (spawningStopped || HasWon)
            return;

        if (WaveCleared())
        {
            StartCoroutine(StartNextWave());
        }
    }

    public void StopSpawning()
    {
        spawningStopped = true;
        isSpawning = false;
        enemiesRemainingToSpawn = 0;
        StopAllCoroutines();
        UpdateUI();
    }

    public void IncreaseScoreBy(int points)
    {
        currentScore += points;
        if (highScore < currentScore)
        {
            newHighScore = true;
            highScore = currentScore;
            SaveHighScore();
        }
    }

    void LoadHighScore()
    {
        int saved = PlayerPrefs.GetInt(HighScorePrefsKey, 0);
        if (saved > highScore)
            highScore = saved;
    }

    void SaveHighScore()
    {
        PlayerPrefs.SetInt(HighScorePrefsKey, highScore);
        PlayerPrefs.Save();
    }

    IEnumerator StartNextWave()
    {
        if (spawningStopped || HasWon)
            yield break;

        // The final wave is already cleared. Win instead of spawning another.
        if (maxWaves > 0 && currentWave >= maxWaves)
        {
            if (WaveCleared())
                BeginVictory();
            yield break;
        }

        isSpawning = true;
        currentWave++;
        enemiesRemainingToSpawn = EnemiesForWave(currentWave);
        UpdateUI();

        // Wait a moment before spawning
        yield return new WaitForSeconds(timeBetweenWaves);

        if (spawningStopped || HasWon)
            yield break;

        float nextSpawnTime = Time.time;

        // Trickle the wave in: keep about spawnStagger between appearances, and
        // never exceed the concurrent cap. A wave ends only after every member
        // has spawned and died.
        while (enemiesRemainingToSpawn > 0)
        {
            if (spawningStopped || HasWon)
                yield break;

            // Pause, Game Over, and Victory freeze timeScale. Hold the trickle
            // so a frozen clock cannot still drop another enemy into the arena.
            if (Time.timeScale <= 0f || PauseMenu.BlocksGameplay)
            {
                yield return null;
                continue;
            }

            bool atCap = maxConcurrentEnemies > 0 && enemiesAlive >= maxConcurrentEnemies;
            if (atCap || Time.time < nextSpawnTime)
            {
                yield return null;
                continue;
            }

            if (!SpawnEnemy())
            {
                yield return null;
                continue;
            }

            enemiesRemainingToSpawn--;
            nextSpawnTime = Time.time + Mathf.Max(0f, spawnStagger);
            UpdateUI();
        }

        if (spawningStopped || HasWon)
            yield break;

        isSpawning = false;

        // Everything died before the last spawn finished, so no later death will advance the run.
        if (WaveCleared())
            StartCoroutine(StartNextWave());
    }

    int EnemiesForWave(int wave)
    {
        int count = startingEnemyCount + (Mathf.Max(1, wave) - 1) * enemiesPerWaveIncrease;
        return Mathf.Max(0, count);
    }

    int EnemiesRemainingInWave()
    {
        return Mathf.Max(0, enemiesAlive) + Mathf.Max(0, enemiesRemainingToSpawn);
    }

    bool WaveCleared()
    {
        return enemiesAlive <= 0 && enemiesRemainingToSpawn <= 0 && !isSpawning;
    }

    public float EnemySpeedForWave(int wave)
    {
        int rampEndWave = maxWaves > 1 ? maxWaves : 10;
        float t = 1f;
        if (rampEndWave > 1)
            t = Mathf.Clamp01((Mathf.Max(1, wave) - 1) / (float)(rampEndWave - 1));

        return Mathf.Lerp(enemySpeedWave1, enemySpeedFinalWave, t);
    }

    public void BeginVictory()
    {
        if (HasWon || spawningStopped || PlayerAlreadyLost())
            return;

        HasWon = true;
        SaveHighScore();
        StopSpawning();

        // Same freeze Game Over uses: timeScale stops physics, and the pause
        // flag blocks movement, shooting, healing, and MoveIndicator.
        Time.timeScale = 0f;
        PauseMenu.DismissForVictory();
        StopPlayerMotion();

        ShowVictoryScreen();
        UpdateUI();
    }

    void ShowVictoryScreen()
    {
        ResolveVictoryScreen();
        if (victoryScreen == null)
            return;

        // The canvas stays active so its scaler runs at load. A host saved at
        // scale 0 would otherwise stay invisible when this panel is shown.
        Transform host = victoryScreen.transform.parent;
        if (host != null && host.localScale.sqrMagnitude < 0.0001f)
            host.localScale = Vector3.one;

        victoryScreen.SetActive(true);
    }

    bool PlayerAlreadyLost()
    {
        ResolvePlayer();
        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            if (stats != null && (stats.IsDead || stats.currentHealth <= 0f))
                return true;
        }

        GameObject gameOver = FindSceneObject("Game Over Screen");
        return gameOver != null && gameOver.activeInHierarchy;
    }

    void StopPlayerMotion()
    {
        ResolvePlayer();
        if (player == null)
            return;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
            body.velocity = Vector2.zero;
    }

    bool SpawnEnemy()
    {
        if (spawningStopped || HasWon)
            return false;

        Vector3 spawnPosition = GetSafeSpawnPosition();
        if (spawnPosition == Vector3.zero)
            return false; // failed to find a spot

        GameObject newEnemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);

        EnemyStats stats = newEnemy.GetComponent<EnemyStats>();
        if (stats != null)
        {
            stats.waveManager = this;
        }

        EnemyController controller = newEnemy.GetComponent<EnemyController>();
        if (controller != null)
            controller.SetChaseSpeed(EnemySpeedForWave(currentWave));

        enemiesAlive++;
        UpdateUI();
        return true;
    }

    Vector3 GetSafeSpawnPosition()
    {
        ResolvePlayer();
        if (player == null) return Vector3.zero;

        float minDistance = 8f;
        int maxAttempts = 20;

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector3 candidate;

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
                if (point == null)
                    continue;

                candidate = point.position;
            }
            else
            {
                Vector2 offset = Random.insideUnitCircle.normalized * spawnRadius;
                candidate = player.transform.position + new Vector3(offset.x, offset.y, 0f);
            }

            if (Vector3.Distance(candidate, player.transform.position) >= minDistance)
            {
                return candidate;
            }
        }

        // Fallback – just spawn far away
        Vector2 fallback = Random.insideUnitCircle.normalized * (spawnRadius + 5f);
        return player.transform.position + new Vector3(fallback.x, fallback.y, 0f);
    }
}
