using UnityEngine;

public class RogueliteEnemy : MonoBehaviour
{
    public int health = 50;
    public int damage = 15;
    public float moveSpeed = 2f;
    public int experienceValue = 25;
    
    private Transform player;
    private Rigidbody2D rb;
    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        RoguelitePlayer playerScript = FindFirstObjectByType<RoguelitePlayer>();
        if (playerScript != null)
            player = playerScript.transform;
    }
    
    void Update()
    {
        if (player != null)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = direction * moveSpeed;
        }
    }
    
    public void TakeDamage(int damageAmount)
    {
        health -= damageAmount;
        
        // Flash effect
        StartCoroutine(DamageFlash());
        
        if (health <= 0)
        {
            Die();
        }
    }
    
    System.Collections.IEnumerator DamageFlash()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color original = sr.color;
        sr.color = Color.white;
        yield return new WaitForSeconds(0.1f);
        sr.color = original;
    }
    
    void Die()
    {
        // Give experience to player
        if (player != null)
        {
            RoguelitePlayer playerScript = player.GetComponent<RoguelitePlayer>();
            if (playerScript != null)
            {
                playerScript.GainExperience(experienceValue);
            }
        }
        
        Destroy(gameObject);
    }
}