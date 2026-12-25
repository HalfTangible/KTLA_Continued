using UnityEngine;

public class EnemyStats : Stats
{
    public WaveManager waveManager;

    public int points = 10; //Points you score on killing this creature

    void Reset()
    {
        maxHealth = 15f;
        currentHealth = maxHealth;
        energy = 100f;
        killable = true;
        points = 10;
    }

    public override void Update()
    {
        base.Update();
    }

    public override void ThisDies()
    {
        if (isDead)
            return;

        // Notify the WaveManager before we get destroyed. Drop the orb first so
        // the last kill of wave 10 still leaves a pickup if the player wants it.
        if (waveManager != null)
        {
            waveManager.IncreaseScoreBy(points);
            waveManager.DropLightOrb(transform.position);
            waveManager.OnEnemyDied();
        }

        base.ThisDies();
    }
}
