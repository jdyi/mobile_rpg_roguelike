using UnityEngine;

public class SimpleEnemy : MonoBehaviour
{
    public int health = 30;
    public float moveSpeed = 2f;
    
    private Transform player;
    private Rigidbody2D rb;
    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        player = FindFirstObjectByType<SimplePlayer>().transform;
    }
    
    void Update()
    {
        if (player != null)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = direction * moveSpeed;
        }
    }
    
    public void TakeDamage(int damage)
    {
        health -= damage;
        Debug.Log($"Enemy took {damage} damage, health now: {health}");
        
        if (health <= 0)
        {
            Debug.Log("Enemy died!");
            Destroy(gameObject);
        }
    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<SimplePlayer>() != null)
        {
            other.GetComponent<SimplePlayer>().TakeDamage(10);
        }
    }
}