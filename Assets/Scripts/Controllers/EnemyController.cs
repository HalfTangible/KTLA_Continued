using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public GameObject player;
    public Vector3 playerPos;
    public float iframes = 3f;
    public float damage = 3f;
    public float speed = 4f;
    public float step;
    public float aggroDistance = 10f;

    const float MaxPhysicsSpeed = 8f;

    Rigidbody2D rb;

    void Reset()
    {
        iframes = 3f;
        damage = 3f;
        speed = 4f;
        aggroDistance = 10f;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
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

    void Update()
    {
        // Spawn grace and post-hit cooldown. Kept on Update so it stays
        // in real time rather than physics steps.
        if (iframes > 0f)
            iframes -= Time.deltaTime;

        ResolvePlayer();
        if (player != null)
            playerPos = player.transform.position;
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        ResolvePlayer();
        if (player == null)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        Vector2 target = player.transform.position;
        Vector2 offset = target - rb.position;
        float distance = offset.magnitude;

        // step stays 0 until the enemy has chased, so the opening iframe
        // window holds still. After a hit, retreat uses that last chase step.
        float signedSpeed = 0f;
        if (iframes > 0f)
        {
            if (Time.fixedDeltaTime > 0f)
                signedSpeed = -step / Time.fixedDeltaTime;
        }
        else if (distance < aggroDistance)
        {
            step = speed * Time.fixedDeltaTime;
            signedSpeed = speed;
        }

        Vector2 velocity = Vector2.zero;
        if (Mathf.Abs(signedSpeed) > 0.0001f && distance > 0.0001f)
            velocity = (offset / distance) * signedSpeed;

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
        PlayerStats playerStats = collision.gameObject.GetComponent<PlayerStats>();

        if (playerStats && iframes <= 0f)
        {
            playerStats.takeDamage(damage);
            iframes = 3f; //Hurts when hitting, but can only hit the player every three seconds.
        }
    }
}
