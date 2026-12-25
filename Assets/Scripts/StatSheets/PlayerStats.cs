using UnityEngine;

public class PlayerStats : Stats
{
    [Tooltip("Subtracted from movement speed while energy is low. 0 disables the slowdown. PlayerController.moveSpeed is the base when Speed on this sheet is 0.")]
    public float speedPenalty = 3f;
    [Tooltip("Orb pickups restore energy up to this cap. Existing torch absorption is left uncapped for the future torch mode.")]
    public float maxEnergy = 100f;
    public GameObject gameOverScreen;

    void Reset()
    {
        maxHealth = 15f;
        currentHealth = maxHealth;
        energy = 100f;
        maxEnergy = 100f;
        killable = true;
        speedPenalty = 3f;
    }

    void Start()
    {
        if (glow == null)
            glow = GetComponent<UnityEngine.Rendering.Universal.Light2D>();

        if (gameOverScreen == null)
            gameOverScreen = GameObject.Find("Game Over Screen");

        if (gameOverScreen != null)
            gameOverScreen.SetActive(false);
    }

    public override void Update()
    {
        if (isDead)
            return;

        if (glow != null)
        {
            glow.intensity = energy * .01f; //The more energy you spend, the weaker your light becomes, but the more you gain, the brighter you shine.
            if (maxHealth > 0f)
                glow.falloffIntensity = 1f - (.6f * (currentHealth / maxHealth)); //As you get more injured, the falloff strength of the light increases.
        }

        CheckEnergy();

        if (currentHealth <= 0f)
            ThisDies();
    }

    public override void ThisDies()
    {
        if (isDead || WaveAlreadyWon())
            return;

        isDead = true;
        GameOver();
    }

    // Base speed comes from this sheet when it is set. Otherwise the caller
    // passes PlayerController.moveSpeed so that inspector tuning is kept.
    public float EffectiveSpeed(float fallbackBaseSpeed)
    {
        CheckEnergy();

        float baseSpeed = speed > 0f ? speed : fallbackBaseSpeed;
        currentSpeed = penalized ? Mathf.Max(0f, baseSpeed - speedPenalty) : baseSpeed;
        return currentSpeed;
    }

    public override bool canHeal()
    {
        if (base.canHeal() && energy > 0)
        {
            return true;
        }
        else
            return false;
    }

    public void heal(float amount)
    {
        gainHealth(amount);
        spendEnergy(amount);
    }

    // Arcade pickups refill the lantern without letting energy climb past the cap.
    public void RestoreEnergy(float amount)
    {
        if (amount <= 0f || isDead)
            return;

        gainEnergy(amount);
        if (maxEnergy > 0f && energy > maxEnergy)
            energy = maxEnergy;
    }

    bool WaveAlreadyWon()
    {
        GameObject waveObject = GameObject.Find("WaveManager");
        if (waveObject == null)
            return false;

        WaveManager waves = waveObject.GetComponent<WaveManager>();
        return waves != null && waves.HasWon;
    }

    void GameOver()
    {
        // A cleared final wave owns the end screen. Do not also show Game Over.
        if (WaveAlreadyWon())
            return;

        Time.timeScale = 0f;
        PauseMenu.DismissForGameOver();

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
            body.velocity = Vector2.zero;

        GameObject waveObject = GameObject.Find("WaveManager");
        if (waveObject != null)
        {
            WaveManager waves = waveObject.GetComponent<WaveManager>();
            if (waves != null)
                waves.StopSpawning();
        }

        if (gameOverScreen != null)
            gameOverScreen.SetActive(true);
    }
}
