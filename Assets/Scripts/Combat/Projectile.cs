using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 10f;
    public float lifetime = 3f;
    public LayerMask enemyLayer;
    
    private Vector2 direction;
    private float damage;
    private Rigidbody2D rb;
    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        Destroy(gameObject, lifetime);
    }
    
    public void Initialize(Vector2 dir, float dmg)
    {
        direction = dir;
        damage = dmg;
        
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = direction * speed;
        }
        
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"Projectile hit: {other.name}");
        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy != null)
        {
            Debug.Log($"Hitting enemy with {damage} damage");
            enemy.TakeDamage((int)damage);
            CreateHitEffect();
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("No Enemy component found");
        }
    }
    
    void CreateHitEffect()
    {
        GameObject effect = new GameObject("HitEffect");
        effect.transform.position = transform.position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = new Color(1f, 0.5f, 0f);
        main.startLifetime = 0.5f;
        
        Destroy(effect, 1f);
    }
}