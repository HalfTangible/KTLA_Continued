using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightOrbPickup : MonoBehaviour
{
    [Tooltip("Energy restored when the player collects this orb.")]
    public float energyAmount = 30f;

    [Header("Visuals")]
    [Tooltip("Energy that maps to the largest and brightest orb look.")]
    public float visualReferenceEnergy = 30f;
    public float minScale = 0.34f;
    public float maxScale = 0.46f;
    public float minIntensity = 0.55f;
    public float maxIntensity = 1.15f;
    public float minOuterRadius = 2.1f;
    public float maxOuterRadius = 3.4f;
    public float pulseAmount = 0.06f;
    public float pulseSpeed = 4f;

    SpriteRenderer spriteRenderer;
    Light2D glow;
    Transform visual;
    Vector3 baseScale = Vector3.one;
    bool collected;

    void Awake()
    {
        visual = transform.Find("Visual");
        if (visual == null)
            visual = transform;

        spriteRenderer = visual.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        glow = visual.GetComponent<Light2D>();
        if (glow == null)
            glow = GetComponentInChildren<Light2D>();

        ApplyVisuals();
    }

    public void SetEnergy(float amount)
    {
        energyAmount = Mathf.Max(0f, amount);
        ApplyVisuals();
    }

    void Update()
    {
        if (collected || visual == null)
            return;

        // Keep a small pulse so late-wave orbs stay easy to spot in the dark.
        float pulse = 1f + pulseAmount * Mathf.Sin(Time.time * pulseSpeed);
        visual.localScale = baseScale * pulse;
    }

    void ApplyVisuals()
    {
        if (visual == null)
            visual = transform;

        float t = visualReferenceEnergy > 0f ? Mathf.Clamp01(energyAmount / visualReferenceEnergy) : 1f;

        // The built-in knob sprite is twice as tall as it is wide, so Y is halved
        // to keep the pickup circular while still scaling with remaining energy.
        float width = Mathf.Lerp(minScale, maxScale, t);
        baseScale = new Vector3(width, width * 0.5f, 1f);
        visual.localScale = baseScale;

        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = Mathf.Lerp(0.78f, 1f, t);
            spriteRenderer.color = color;
        }

        if (glow == null)
            glow = GetComponentInChildren<Light2D>();

        if (glow != null)
        {
            glow.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
            glow.pointLightOuterRadius = Mathf.Lerp(minOuterRadius, maxOuterRadius, t);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    void TryCollect(Collider2D other)
    {
        if (collected || other == null)
            return;

        PlayerStats player = other.GetComponent<PlayerStats>();
        if (player == null)
            player = other.GetComponentInParent<PlayerStats>();

        if (player == null || !CanCollect(player))
            return;

        collected = true;
        player.RestoreEnergy(energyAmount);
        Destroy(gameObject);
    }

    static bool CanCollect(PlayerStats player)
    {
        if (player.IsDead || player.currentHealth <= 0f)
            return false;

        if (PauseMenu.BlocksGameplay || Time.timeScale <= 0f)
            return false;

        GameObject waveObject = GameObject.Find("WaveManager");
        if (waveObject != null)
        {
            WaveManager waves = waveObject.GetComponent<WaveManager>();
            if (waves != null && waves.HasWon)
                return false;
        }

        return true;
    }
}
