using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyStats : Stats
{

    public WaveManager waveManager;

    public int points; //Points you score on killing this creature
    // Start is called before the first frame update
    void Start()
    {
        energy = 100;
        maxHealth = 15;
        currentHealth = 15;
        killable = true;
        points = 10;
    }

    // Update is called once per frame
    public override void Update()
    {
        base.Update();
    }

    // Override the death method
    public override void ThisDies()
    {
        // Notify the WaveManager before we get destroyed
        if (waveManager != null)
        {
            waveManager.IncreaseScoreBy(points);
            waveManager.OnEnemyDied();
        }

        // Call the original destroy logic
        base.ThisDies();

    }
}