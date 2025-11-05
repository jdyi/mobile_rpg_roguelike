using UnityEngine;

public abstract class PlayerClass : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 100;
    public int currentHealth;
    public float attackDamage = 20f;
    public float attackCooldown = 1f;
    
    protected float lastAttackTime;
    protected PlayerStats stats;
    
    public virtual void Start()
    {
        currentHealth = maxHealth;
        stats = GetComponent<PlayerStats>();
    }
    
    public virtual void Attack()
    {
        if (Time.time >= lastAttackTime + attackCooldown)
        {
            PerformAttack();
            lastAttackTime = Time.time;
        }
    }
    
    public abstract void PerformAttack();
    public abstract void UseAbility();
    
    public virtual void TakeDamage(int damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    protected virtual void Die()
    {
        GameManager.Instance.PlayerDied();
    }
}

