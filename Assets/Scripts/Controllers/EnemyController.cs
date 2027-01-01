using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public GameObject player;
    public Vector3 playerPos;

    [Header("Combat")]
    public float damage = 3f;
    [Tooltip("Seconds after a hit before this enemy can damage the player again.")]
    public float damageCooldown = 0.9f;
    [Tooltip("Brief spawn hold so a newly appeared enemy does not instantly collide.")]
    public float spawnGrace = 0.4f;
    [Tooltip("How long the enemy steps backward after landing a hit.")]
    public float recoilDuration = 0.22f;
    [Tooltip("Speed used during the short post-hit recoil.")]
    public float recoilSpeed = 5.5f;

    [Header("Movement")]
    [Tooltip("Arcade chase speed. WaveManager ramps this from the wave 1 value up to the final-wave value. Player base speed is 7, and low energy subtracts 3.")]
    public float speed = 3.5f;

    const float MaxPhysicsSpeed = 16f;

    Rigidbody2D rb;
    float spawnGraceRemaining;
    float damageCooldownRemaining;
    float recoilRemaining;
    float flashRepelRemaining;
    float flashKnockbackSpeed;
    float boltKnockbackRemaining;
    float boltKnockbackSpeed;

    void Reset()
    {
        damage = 3f;
        damageCooldown = 0.9f;
        spawnGrace = 0.4f;
        recoilDuration = 0.22f;
        recoilSpeed = 5.5f;
        speed = 3.5f;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spawnGraceRemaining = Mathf.Max(0f, spawnGrace);
    }

    void Start()
    {
        ResolvePlayer();
    }

    void ResolvePlayer()
    {
        if (player == null)
            player = GameObject.Find("Player");
    }

    public void SetChaseSpeed(float chaseSpeed)
    {
        speed = Mathf.Max(0f, chaseSpeed);
    }

    public void ApplyFlashRepel(float duration, float knockbackSpeed)
    {
        flashRepelRemaining = Mathf.Max(flashRepelRemaining, Mathf.Max(0f, duration));
        flashKnockbackSpeed = Mathf.Max(0f, knockbackSpeed);
        recoilRemaining = 0f;
        boltKnockbackRemaining = 0f;
    }

    // Smaller cousin of the flash repel. A bolt shoves this enemy away from
    // the player so sustained fire can hold a lane without matching the burst.
    public void ApplyBoltKnockback(float duration, float knockbackSpeed)
    {
        if (flashRepelRemaining > 0f)
            return;

        boltKnockbackRemaining = Mathf.Max(boltKnockbackRemaining, Mathf.Max(0f, duration));
        boltKnockbackSpeed = Mathf.Max(0f, knockbackSpeed);
        recoilRemaining = 0f;
    }

    void Update()
    {
        if (spawnGraceRemaining > 0f)
            spawnGraceRemaining -= Time.deltaTime;

        if (damageCooldownRemaining > 0f)
            damageCooldownRemaining -= Time.deltaTime;

        if (recoilRemaining > 0f)
            recoilRemaining -= Time.deltaTime;

        if (flashRepelRemaining > 0f)
            flashRepelRemaining -= Time.deltaTime;

        if (boltKnockbackRemaining > 0f)
            boltKnockbackRemaining -= Time.deltaTime;

        ResolvePlayer();
        if (player != null)
            playerPos = player.transform.position;
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        if (Time.timeScale <= 0f || PauseMenu.BlocksGameplay)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        ResolvePlayer();
        if (player == null)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2 target = player.transform.position;
        Vector2 offset = target - rb.position;
        float distance = offset.magnitude;
        Vector2 towardPlayer = distance > 0.0001f ? offset / distance : Vector2.right;
        Vector2 awayFromPlayer = -towardPlayer;

        float signedSpeed = 0f;
        Vector2 direction = towardPlayer;

        // Flash knockback wins over bolt shove, chase, spawn grace, and
        // post-hit recoil so the burst always opens a pocket around the player.
        if (flashRepelRemaining > 0f)
        {
            signedSpeed = flashKnockbackSpeed;
            direction = awayFromPlayer;
        }
        else if (boltKnockbackRemaining > 0f)
        {
            signedSpeed = boltKnockbackSpeed;
            direction = awayFromPlayer;
        }
        else if (recoilRemaining > 0f)
        {
            signedSpeed = recoilSpeed;
            direction = awayFromPlayer;
        }
        else if (spawnGraceRemaining > 0f)
        {
            signedSpeed = 0f;
        }
        else
        {
            signedSpeed = speed;
            direction = towardPlayer;
        }

        Vector2 velocity = Vector2.zero;
        if (Mathf.Abs(signedSpeed) > 0.0001f)
            velocity = direction * signedSpeed;

        // Drag is applied in the physics step as v / (1 + drag * dt).
        // Scale the commanded velocity so the inspector speed is the speed
        // that actually remains after that step.
        if (rb.drag > 0f)
            velocity *= 1f + rb.drag * Time.fixedDeltaTime;

        if (velocity.sqrMagnitude > MaxPhysicsSpeed * MaxPhysicsSpeed)
            velocity = velocity.normalized * MaxPhysicsSpeed;

        rb.velocity = velocity;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision);
    }

    void TryDamagePlayer(Collision2D collision)
    {
        if (collision == null)
            return;

        PlayerStats playerStats = collision.gameObject.GetComponent<PlayerStats>();
        if (playerStats == null)
            return;

        if (spawnGraceRemaining > 0f || damageCooldownRemaining > 0f || flashRepelRemaining > 0f || boltKnockbackRemaining > 0f)
            return;

        if (playerStats != null && playerStats.IsInvincible)
            return;

        playerStats.takeDamage(damage);
        damageCooldownRemaining = Mathf.Max(0f, damageCooldown);
        recoilRemaining = Mathf.Max(0f, recoilDuration);
    }
}
