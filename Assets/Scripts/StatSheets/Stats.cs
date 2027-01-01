using UnityEngine;

public class Stats : MonoBehaviour
{
    public float maxHealth = 15f;
    public float currentHealth = 15f;
    public float energy = 1f;
    public bool killable;
    public float speed;
    public UnityEngine.Rendering.Universal.Light2D glow;
    public bool penalized;
    public float currentSpeed;

    // Not serialized. Stops ThisDies / game-over from running again every frame.
    protected bool isDead;

    public bool IsDead
    {
        get { return isDead; }
    }

    void Start()
    {
        if (glow == null)
            glow = GetComponent<UnityEngine.Rendering.Universal.Light2D>();
    }

    public virtual void Update()
    {
        if (isDead)
            return;

        if (currentHealth <= 0f && killable)
            ThisDies();

        if (isDead)
            return;

        CheckEnergy();
    }

    public virtual void ThisDies()
    {
        if (isDead)
            return;

        isDead = true;
        Destroy(gameObject);
    }

    public virtual void CheckEnergy()
    {
        //Depends.
        //Enemies: Meh, maybe die?
        //Torches: Animate their death?
        //Player: Slows down.

        penalized = energy <= 30f;
    }

    public virtual bool canHeal()
    {
        return currentHealth < maxHealth;
    }

    public void spendEnergy(float amount)
    {
        energy -= amount;
    }

    public void gainEnergy(float amount)
    {
        energy += amount;
    }

    public virtual void takeDamage(float amount)
    {
        currentHealth -= amount;
    }

    public void gainHealth(float amount)
    {
        currentHealth += amount;
    }

    public void gainMaxHealth(float amount)
    {
        maxHealth += amount;
        currentHealth += amount;
    }

    public void gainSpeed(float amount)
    {
        speed += amount;
    }

    public void loseSpeed(float amount)
    {
        speed -= amount;
    }
}
