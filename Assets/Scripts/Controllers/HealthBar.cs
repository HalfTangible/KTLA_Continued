using UnityEngine;

public class HealthBar : MonoBehaviour
{
    PlayerStats playerStats;
    float maxHealth;
    float currentHealth;
    Vector2 startScale;

    void Start()
    {
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
            playerStats = playerObject.GetComponent<PlayerStats>();

        startScale = new Vector2(transform.localScale.x, transform.localScale.y);
    }

    void Update()
    {
        if (playerStats == null)
            return;

        currentHealth = playerStats.currentHealth;
        maxHealth = playerStats.maxHealth;

        float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        transform.localScale = new Vector3(startScale.x, ratio * startScale.y, 1f);
    }
}
