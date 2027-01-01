using UnityEngine;

public class PlayerStats : Stats
{
    [Tooltip("Subtracted from movement speed while energy is low. 0 disables the slowdown. PlayerController.moveSpeed is the base when Speed on this sheet is 0.")]
    public float speedPenalty = 3f;
    [Tooltip("Orb pickups restore energy up to this cap. Existing torch absorption is left uncapped for the future torch mode.")]
    public float maxEnergy = 100f;
    public GameObject gameOverScreen;

    [Header("Hit Invincibility")]
    [Tooltip("Seconds of invincibility after taking a hit. Nearby enemies are also pushed away by an automatic Light Flash.")]
    public float hitInvincibilityDuration = 0.75f;
    [Tooltip("Seconds between sprite blinks while invincible.")]
    public float hitBlinkInterval = 0.08f;
    [Tooltip("Sprite alpha used on the dim half of the invincibility blink.")]
    [Range(0.05f, 1f)]
    public float hitBlinkAlpha = 0.28f;

    SpriteRenderer spriteRenderer;
    LightFlash lightFlash;
    Color spriteBaseColor = Color.white;
    float invincibilityRemaining;
    float blinkTimer;
    bool blinkDimmed;

    public bool IsInvincible
    {
        get { return invincibilityRemaining > 0f; }
    }

    void Reset()
    {
        maxHealth = 15f;
        currentHealth = maxHealth;
        energy = 100f;
        maxEnergy = 100f;
        killable = true;
        speedPenalty = 3f;
        hitInvincibilityDuration = 0.75f;
        hitBlinkInterval = 0.08f;
        hitBlinkAlpha = 0.28f;
    }

    void Start()
    {
        if (glow == null)
            glow = GetComponent<UnityEngine.Rendering.Universal.Light2D>();

        CacheHitVisuals();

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
        TickHitInvincibility();

        if (currentHealth <= 0f)
            ThisDies();
    }

    public override void takeDamage(float amount)
    {
        if (amount <= 0f || isDead || invincibilityRemaining > 0f || currentHealth <= 0f)
            return;

        if (PauseMenu.BlocksGameplay || Time.timeScale <= 0f || WaveAlreadyWon())
            return;

        base.takeDamage(amount);

        // A killing blow ends the run. Skip i-frames and the automatic flash so
        // Game Over can freeze the scene without a leftover burst.
        if (currentHealth <= 0f)
            return;

        BeginHitReaction();
    }

    void BeginHitReaction()
    {
        invincibilityRemaining = Mathf.Max(0f, hitInvincibilityDuration);
        blinkTimer = 0f;
        blinkDimmed = true;
        ApplyBlinkVisual();

        CacheHitVisuals();
        if (lightFlash == null)
            lightFlash = gameObject.AddComponent<LightFlash>();

        if (lightFlash != null)
            lightFlash.EmitAutomaticFlash();
    }

    void TickHitInvincibility()
    {
        if (invincibilityRemaining <= 0f)
            return;

        invincibilityRemaining -= Time.deltaTime;
        if (invincibilityRemaining <= 0f)
        {
            invincibilityRemaining = 0f;
            RestoreSpriteVisual();
            return;
        }

        float interval = Mathf.Max(0.02f, hitBlinkInterval);
        blinkTimer += Time.deltaTime;
        if (blinkTimer < interval)
            return;

        blinkTimer = 0f;
        blinkDimmed = !blinkDimmed;
        ApplyBlinkVisual();
    }

    void CacheHitVisuals()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
                spriteBaseColor = spriteRenderer.color;
        }

        if (lightFlash == null)
            lightFlash = GetComponent<LightFlash>();
    }

    void ApplyBlinkVisual()
    {
        CacheHitVisuals();
        if (spriteRenderer == null)
            return;

        Color color = spriteBaseColor;
        if (blinkDimmed)
            color.a = spriteBaseColor.a * Mathf.Clamp01(hitBlinkAlpha);
        spriteRenderer.color = color;
    }

    void RestoreSpriteVisual()
    {
        blinkDimmed = false;
        blinkTimer = 0f;
        if (spriteRenderer != null)
            spriteRenderer.color = spriteBaseColor;
    }

    public override void ThisDies()
    {
        if (isDead || WaveAlreadyWon())
            return;

        isDead = true;
        invincibilityRemaining = 0f;
        RestoreSpriteVisual();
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
