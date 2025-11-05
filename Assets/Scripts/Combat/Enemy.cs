using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 50;
    public int currentHealth;
    public float moveSpeed = 2f;
    public int damage = 10;
    public float attackRange = 1.5f;
    public float attackCooldown = 2f;
    
    [Header("Drops")]
    public GameObject[] lootPrefabs;
    public int experienceValue = 25;
    
    private Transform player;
    private float lastAttackTime;
    private Rigidbody2D rb;
    
    void Start()
    {
        currentHealth = maxHealth;
        player = FindFirstObjectByType<PlayerController>().transform;
        rb = GetComponent<Rigidbody2D>();
    }
    
    void Update()
    {
        if (player != null)
        {
            MoveTowardsPlayer();
            TryAttackPlayer();
        }
    }
    
    void MoveTowardsPlayer()
    {
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        
        if (distanceToPlayer > attackRange)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = direction * moveSpeed;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }
    
    void TryAttackPlayer()
    {
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        
        if (distanceToPlayer <= attackRange && Time.time >= lastAttackTime + attackCooldown)
        {
            AttackPlayer();
            lastAttackTime = Time.time;
        }
    }
    
    void AttackPlayer()
    {
        PlayerClass playerClass = player.GetComponent<PlayerClass>();
        if (playerClass != null)
        {
            playerClass.TakeDamage(damage);
        }
    }
    
    public void TakeDamage(int damageAmount)
    {
        Debug.Log($"Enemy taking {damageAmount} damage. Health: {currentHealth} -> {currentHealth - damageAmount}");
        currentHealth -= damageAmount;
        
        // Damage flash effect
        StartCoroutine(DamageFlash());
        
        if (currentHealth <= 0)
        {
            Debug.Log("Enemy dying!");
            Die();
        }
    }
    
    System.Collections.IEnumerator DamageFlash()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            sr.color = Color.white;
        }
    }
    
    void Die()
    {
        // Give experience to player
        if (player != null)
        {
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null)
            {
                playerStats.GainExperience(experienceValue);
            }
        }
        
        Destroy(gameObject);
    }
}