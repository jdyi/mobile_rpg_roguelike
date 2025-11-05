using UnityEngine;

public class SimplePlayer : MonoBehaviour
{
    public float moveSpeed = 5f;
    public int health = 100;
    public int maxHealth = 100;
    
    private Rigidbody2D rb;
    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    
    void Update()
    {
        // Movement
        Vector2 input = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        rb.linearVelocity = input * moveSpeed;
        
        // Shoot
        if (Input.GetMouseButtonDown(0))
        {
            Shoot();
        }
    }
    
    void Shoot()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        Vector2 direction = (mousePos - transform.position).normalized;
        
        GameObject bullet = new GameObject("Bullet");
        bullet.transform.position = transform.position;
        
        // Visual
        SpriteRenderer sr = bullet.AddComponent<SpriteRenderer>();
        sr.sprite = CreateBulletSprite();
        
        // Physics
        Rigidbody2D bulletRb = bullet.AddComponent<Rigidbody2D>();
        bulletRb.gravityScale = 0;
        bulletRb.linearVelocity = direction * 10f;
        
        // Collider
        CircleCollider2D col = bullet.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.1f;
        
        // Bullet script
        bullet.AddComponent<SimpleBullet>();
        
        // Destroy after 3 seconds
        Destroy(bullet, 3f);
    }
    
    Sprite CreateBulletSprite()
    {
        Texture2D texture = new Texture2D(8, 8);
        Color[] pixels = new Color[8 * 8];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.yellow;
        texture.SetPixels(pixels);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));
    }
    
    public void TakeDamage(int damage)
    {
        health -= damage;
        if (health <= 0)
        {
            Debug.Log("Player died!");
        }
    }
}