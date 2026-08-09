using System.Collections;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public static int FinalScore;
    public static int FinalHighScore;
    public static bool IfNewHighScore;

    [Header("Enemy Setup")]
    public GameObject enemyPrefab;               // Drag your red hexagon enemy prefab here
    public Transform[] spawnPoints;              // Optional: empty GameObjects placed around the map
    public float spawnRadius = 14f;              // Used if you don't assign spawn points

    [Header("Wave Settings")]
    public int startingEnemyCount = 3;
    public int enemiesPerWaveIncrease = 2;
    public float timeBetweenWaves = 2.5f;
    public float spawnStagger = 0.2f;            // Small delay between each enemy spawn
    public int currentScore = 0;
    public int highScore = 0;

    [Header("Runtime Info (Read Only)")]
    public int currentWave = 0;
    public int enemiesAlive = 0;

    [Header("UI References")]
    public TMPro.TextMeshProUGUI waveText;
    public TMPro.TextMeshProUGUI enemiesLeftText;
    public TMPro.TextMeshProUGUI scoreText;

    private bool isSpawning = false;
    private bool newHighScore = false;

    void Start()
    {
        currentScore = 0;
        currentWave = 0;
        // Start the first wave after a short delay
        StartCoroutine(StartNextWave());
    }

    void UpdateUI()
    {
        if (waveText != null)
            waveText.text = "Wave: " + currentWave;

        if (enemiesLeftText != null)
            enemiesLeftText.text = "Enemies: " + enemiesAlive;

        if (scoreText != null)
            scoreText.text = "Score: " + currentScore;

        if (highScoreText != null)
        {
            if (newHighScore)
                highScoreText.text = "New High Score!!: " + highScore;
            else if (!newHighScore)
                highScoreText.text = "High Score: " + highScore;
        }

        if (finalScoreText != null)
            finalScoreText.text = "Final Score: " + currentScore;

        // If you're handling score yourself, you can leave this out
        // or call your ScoreManager here
    }

    // Called by EnemyStats when an enemy dies
    public void OnEnemyDied()
    {
        enemiesAlive--;
        
        UpdateUI();
        
        if (enemiesAlive <= 0 && !isSpawning)
        {
            StartCoroutine(StartNextWave());
        }

    }

    public void IncreaseScoreBy(int points)
    {
        currentScore += points;
        if(highScore < currentScore)
        {
            newHighScore = true;
            highScore = currentScore;
        }
    }

    IEnumerator StartNextWave()
    {
        isSpawning = true;
        currentWave++;

        Debug.Log($"=== WAVE {currentWave} ===");

        // Wait a moment before spawning
        yield return new WaitForSeconds(timeBetweenWaves);

        int enemiesToSpawn = startingEnemyCount + (currentWave - 1) * enemiesPerWaveIncrease;

        for (int i = 0; i < enemiesToSpawn; i++)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(spawnStagger);
        }

        isSpawning = false;
    }

    void SpawnEnemy()
    {
        Vector3 spawnPosition = GetSafeSpawnPosition();
        if (spawnPosition == Vector3.zero) return; // failed to find a spot

        GameObject newEnemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);

        EnemyStats stats = newEnemy.GetComponent<EnemyStats>();
        if (stats != null)
        {
            stats.waveManager = this;
        }

        enemiesAlive++;
        UpdateUI();
    }

    Vector3 GetSafeSpawnPosition()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null) return Vector3.zero;

        float minDistance = 8f;
        int maxAttempts = 20;

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector3 candidate;

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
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

    public void EndGame()
    {
        WaveManager.FinalHighScore = highScore;
        WaveManager.FinalScore = currentScore;
        WaveManager.IfNewHighScore = newHighScore;
        SceneManager.LoadScene("DefeatScreen");
    }


}