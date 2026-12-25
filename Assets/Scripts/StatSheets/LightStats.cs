using UnityEngine;

public class LightStats : Stats
{
    PlayerStats playerStats;
    private Vector3 playerPos;
    private GameObject player;
    public float maxRange = 5f;

    void Reset()
    {
        energy = 300f;
        maxRange = 5f;
        killable = false;
    }

    void Start()
    {
        if (glow == null)
            glow = GetComponent<UnityEngine.Rendering.Universal.Light2D>();

        if (player == null)
            player = GameObject.Find("Player");

        if (player != null)
            playerStats = player.GetComponent<PlayerStats>();
    }

    public override void Update()
    {
        if (glow != null)
            glow.intensity = energy * .01f; //As you absorb light from light sources, they fade away.

        if (player == null)
            player = GameObject.Find("Player");

        if (player == null)
            return;

        if (playerStats == null)
            playerStats = player.GetComponent<PlayerStats>();

        playerPos = player.transform.position;

        //If this light has energy and the player is trying to absorb it, check range.
        // Arcade scenes can omit the torch entirely; this stays here for the future torch mode.
        if (energy > 0 && Input.GetKey("q") && playerIsInRange())
        {
            //the player gains a third of the energy drained from this target over time.
            float amount = Time.deltaTime * 15f;
            spendEnergy(amount * 3f);
            if (playerStats != null)
                playerStats.gainEnergy(amount);
        }
    }

    bool playerIsInRange()
    {
        float distance = Vector3.Distance(transform.position, playerPos);
        return distance <= maxRange;
    }
}
