using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightFlash : MonoBehaviour
{
    [Header("Cost and Timing")]
    [Tooltip("Light energy spent when the flash fires.")]
    public float energyCost = 18f;
    [Tooltip("Seconds before another flash can fire.")]
    public float cooldown = 1.4f;

    [Header("Repel")]
    [Tooltip("Enemies inside this radius are knocked back and briefly driven away.")]
    public float flashRadius = 6.5f;
    [Tooltip("How long enemies keep moving away from the player after a flash.")]
    public float repelDuration = 0.85f;
    [Tooltip("Speed enemies use while being pushed away from the player.")]
    public float knockbackSpeed = 9f;

    [Header("Visual")]
    [Tooltip("How long the white burst stays visible before it fades out.")]
    public float flashDuration = 0.28f;
    [Tooltip("Peak intensity of the white burst. The lantern stays warm yellow.")]
    public float flashIntensity = 8f;
    public Color flashColor = Color.white;

    static readonly FieldInfo ApplyToSortingLayersField =
        typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.Instance | BindingFlags.NonPublic);

    PlayerStats player;
    WaveManager waves;
    Light2D burstLight;
    GameObject burstObject;
    float nextFlashTime;
    float flashElapsed;
    bool flashing;

    void Reset()
    {
        energyCost = 18f;
        cooldown = 1.4f;
        flashRadius = 6.5f;
        repelDuration = 0.85f;
        knockbackSpeed = 9f;
        flashDuration = 0.28f;
        flashIntensity = 8f;
        flashColor = Color.white;
    }

    void Awake()
    {
        player = GetComponent<PlayerStats>();
    }

    void Update()
    {
        if (flashing)
            TickFlashVisual();

        if (GameplayFrozen())
            return;

        if (player == null)
            player = GetComponent<PlayerStats>();

        if (player == null)
            return;

        bool wantsFlash = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Space);
        if (!wantsFlash)
            return;

        TryFlash();
    }

    void TryFlash()
    {
        if (Time.time < nextFlashTime)
            return;

        if (player.energy < energyCost)
            return;

        player.spendEnergy(energyCost);
        nextFlashTime = Time.time + Mathf.Max(0f, cooldown);

        BeginFlashVisual();
        RepelEnemiesInRadius();
    }

    // Hit reaction: same burst and repel as the manual flash, but free and
    // independent of the Right-click/Space cooldown so a panic flash is still available.
    public void EmitAutomaticFlash()
    {
        if (player == null)
            player = GetComponent<PlayerStats>();

        if (GameplayFrozen())
            return;

        BeginFlashVisual();
        RepelEnemiesInRadius();
    }

    void RepelEnemiesInRadius()
    {
        EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        float radius = Mathf.Max(0f, flashRadius);
        Vector2 origin = transform.position;

        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyController enemy = enemies[i];
            if (enemy == null)
                continue;

            float distance = Vector2.Distance(origin, enemy.transform.position);
            if (distance > radius)
                continue;

            enemy.ApplyFlashRepel(repelDuration, knockbackSpeed);
        }
    }

    void BeginFlashVisual()
    {
        EnsureBurstLight();
        if (burstLight == null)
            return;

        flashing = true;
        flashElapsed = 0f;
        burstObject.SetActive(true);
        burstLight.color = flashColor;
        burstLight.intensity = flashIntensity;
        burstLight.pointLightOuterRadius = Mathf.Max(0.5f, flashRadius);
        burstLight.pointLightInnerRadius = 0.35f;
    }

    void TickFlashVisual()
    {
        if (burstLight == null)
        {
            flashing = false;
            return;
        }

        // Game Over and Victory freeze timeScale. Unscaled time still lets
        // an in-progress burst finish fading instead of hanging on screen.
        flashElapsed += Time.unscaledDeltaTime;
        float duration = Mathf.Max(0.01f, flashDuration);
        float t = Mathf.Clamp01(flashElapsed / duration);
        burstLight.intensity = Mathf.Lerp(flashIntensity, 0f, t);

        if (t < 1f)
            return;

        flashing = false;
        burstLight.intensity = 0f;
        if (burstObject != null)
            burstObject.SetActive(false);
    }

    void EnsureBurstLight()
    {
        if (burstLight != null)
            return;

        burstObject = new GameObject("LightFlashBurst");
        burstObject.SetActive(false);
        burstObject.transform.SetParent(transform, false);
        burstObject.transform.localPosition = Vector3.zero;
        burstObject.transform.localRotation = Quaternion.identity;

        burstLight = burstObject.AddComponent<Light2D>();
        burstLight.lightType = Light2D.LightType.Point;
        burstLight.color = flashColor;
        burstLight.intensity = 0f;
        burstLight.falloffIntensity = 0.45f;
        burstLight.pointLightInnerRadius = 0.35f;
        burstLight.pointLightOuterRadius = Mathf.Max(0.5f, flashRadius);
        burstLight.shadowsEnabled = false;
        ApplyLanternSortingLayers(burstLight);
    }

    void ApplyLanternSortingLayers(Light2D light)
    {
        if (light == null || ApplyToSortingLayersField == null)
            return;

        Light2D lantern = GetComponent<Light2D>();
        if (lantern != null)
            light.blendStyleIndex = lantern.blendStyleIndex;

        int[] layers = null;
        if (lantern != null)
            layers = ApplyToSortingLayersField.GetValue(lantern) as int[];

        if (layers == null || layers.Length == 0)
            layers = GameplaySortingLayers();

        ApplyToSortingLayersField.SetValue(light, layers);
    }

    static int[] GameplaySortingLayers()
    {
        SortingLayer[] sortingLayers = SortingLayer.layers;
        int[] ids = new int[sortingLayers.Length];
        for (int i = 0; i < sortingLayers.Length; i++)
            ids[i] = sortingLayers[i].id;
        return ids;
    }

    bool GameplayFrozen()
    {
        if (PauseMenu.BlocksGameplay || Time.timeScale <= 0f)
            return true;

        if (player != null && (player.IsDead || player.currentHealth <= 0f))
            return true;

        WaveManager manager = Waves();
        return manager != null && manager.HasWon;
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
}
