using UnityEngine;

public class BoltScript : MonoBehaviour
{
    public float speed = 20f;
    public float lifetime = 3f;
    public float damage = 5f;

    private Rigidbody2D rb;

    // Reused across shots. Cleared automatically if the player is destroyed.
    static Collider2D cachedPlayerCollider;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        if (rb != null)
        {
            rb.velocity = transform.right * speed;
        }

        Collider2D playerCollider = PlayerCollider();
        Collider2D boltCollider = GetComponent<Collider2D>();
        if (playerCollider != null && boltCollider != null)
        {
            Physics2D.IgnoreCollision(boltCollider, playerCollider, true);
        }

        Destroy(gameObject, lifetime);
    }

    static Collider2D PlayerCollider()
    {
        if (cachedPlayerCollider != null)
            return cachedPlayerCollider;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return null;

        cachedPlayerCollider = player.GetComponent<Collider2D>();
        return cachedPlayerCollider;
    }

    void OnTriggerEnter2D(Collider2D hitInfo)
    {
        if (hitInfo.CompareTag("Player"))
            return;   // Extra safety

        // Light orbs are pickups, not targets. Let the bolt pass through them.
        if (hitInfo.GetComponent<LightOrbPickup>() != null || hitInfo.GetComponentInParent<LightOrbPickup>() != null)
            return;

        EnemyStats enemy = hitInfo.GetComponent<EnemyStats>();
        if (enemy != null)
        {
            enemy.takeDamage(damage);
        }

        Destroy(gameObject);
    }
}
