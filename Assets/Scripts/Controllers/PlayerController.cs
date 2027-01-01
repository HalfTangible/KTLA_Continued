using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;

    [Header("Shooting")]
    public Transform firePoint;
    public GameObject bolt;                    // Your light bullet prefab
    public float fireRate = 5f;                // Shots per second
    public float bulletSpeed = 20f;

    [Header("Light Energy")]
    // We use PlayerStats for energy management
    private PlayerStats player;

    private Rigidbody2D rb;
    private Camera mainCamera;
    private Vector2 moveDirection;
    private float nextFireTime = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        player = GetComponent<PlayerStats>();
        mainCamera = Camera.main;

        // SampleScene already has LightFlash on the Player. Add it if a play
        // session starts from a scene that is missing the component.
        if (GetComponent<LightFlash>() == null)
            gameObject.AddComponent<LightFlash>();
    }

    void Update()
    {
        if (player == null)
            player = GetComponent<PlayerStats>();

        if (GameplayFrozen())
        {
            moveDirection = Vector2.zero;
            if (rb != null)
                rb.velocity = Vector2.zero;
            return;
        }

        // === MOVEMENT INPUT ===
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");
        moveDirection = new Vector2(moveX, moveY).normalized;

        // === AIMING (Mouse) ===
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null)
        {
            Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mouseWorldPos.z = 0f;

            Vector2 aimDirection = (mouseWorldPos - transform.position).normalized;
            float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        if (player == null)
            return;

        // === SHOOTING ===
        if (Input.GetButton("Fire1") && Time.time >= nextFireTime && player.energy > 3f)
        {
            Shoot();
        }

        // Optional: Hold E to heal (from your old code)
        if (Input.GetKey("e") && player.energy > 0 && player.canHeal())
        {
            float amount = Time.deltaTime * 10f;
            player.heal(amount);
        }

        // Arcade energy comes from light orbs. Q remains unused in this mode.

    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        if (GameplayFrozen())
        {
            rb.velocity = Vector2.zero;
            return;
        }

        float speed = moveSpeed;
        if (player != null)
            speed = player.EffectiveSpeed(moveSpeed);

        rb.velocity = moveDirection * speed;
    }

    void Shoot()
    {
        if (player == null || bolt == null)
            return;

        nextFireTime = Time.time + 1f / fireRate;
        player.spendEnergy(3f);

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Instantiate(bolt, spawnPos, transform.rotation);
    }

    bool GameplayFrozen()
    {
        // PauseMenu sets both. timeScale stops physics; the flag also covers
        // the frame a click resumes, while Fire1 is still down.
        if (PauseMenu.BlocksGameplay || Time.timeScale <= 0f)
            return true;

        return player != null && (player.IsDead || player.currentHealth <= 0f);
    }
}
