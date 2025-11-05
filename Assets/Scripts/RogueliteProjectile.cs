using UnityEngine;

public class RogueliteProjectile : MonoBehaviour
{
    public int damage = 25;
    public bool hasChainLightning = false;
    public bool hasExplosive = false;
    public RoguelitePlayer player;
    
    void OnTriggerEnter2D(Collider2D other)
    {
        RogueliteEnemy enemy = other.GetComponent<RogueliteEnemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            
            // Chain lightning effect
            if (hasChainLightning)
            {
                ChainToNearbyEnemies(enemy.transform.position);
            }
            
            // Explosive effect
            if (hasExplosive)
            {
                ExplodeAtPosition(transform.position);
            }
            
            Destroy(gameObject);
        }
        
        // Destroy on wall hit
        if (other.gameObject.name == "Wall")
        {
            if (hasExplosive)
            {
                ExplodeAtPosition(transform.position);
            }
            Destroy(gameObject);
        }
    }
    
    void ChainToNearbyEnemies(Vector3 hitPosition)
    {
        RogueliteEnemy[] allEnemies = FindObjectsByType<RogueliteEnemy>(FindObjectsSortMode.None);
        int chainCount = 0;
        
        foreach (RogueliteEnemy enemy in allEnemies)
        {
            if (chainCount >= 3) break; // Max 3 chain targets
            
            float distance = Vector3.Distance(hitPosition, enemy.transform.position);
            if (distance <= 4f && distance > 0.1f) // Within range but not the original target
            {
                enemy.TakeDamage(damage / 2); // Half damage for chain
                CreateLightningEffect(hitPosition, enemy.transform.position);
                chainCount++;
            }
        }
    }
    
    void ExplodeAtPosition(Vector3 position)
    {
        // Damage all enemies in explosion radius
        Collider2D[] enemies = Physics2D.OverlapCircleAll(position, 2f);
        foreach (Collider2D enemy in enemies)
        {
            RogueliteEnemy enemyScript = enemy.GetComponent<RogueliteEnemy>();
            if (enemyScript != null)
            {
                enemyScript.TakeDamage(damage);
            }
        }
        
        // Create explosion effect
        GameObject explosion = new GameObject("Explosion");
        explosion.transform.position = position;
        
        SpriteRenderer sr = explosion.AddComponent<SpriteRenderer>();
        sr.sprite = player.CreateProjectileSprite(new Color(1f, 0.5f, 0f, 0.7f));
        explosion.transform.localScale = Vector3.one * 4f;
        
        Destroy(explosion, 0.5f);
    }
    
    void CreateLightningEffect(Vector3 start, Vector3 end)
    {
        // Create multiple lightning bolts for cooler effect
        for (int i = 0; i < 3; i++)
        {
            GameObject lightning = new GameObject("Lightning");
            
            // Add slight random offset for jagged lightning look
            Vector3 offset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0);
            lightning.transform.position = (start + end) / 2f + offset;
            
            SpriteRenderer sr = lightning.AddComponent<SpriteRenderer>();
            
            // Alternate between bright cyan and white for flickering
            Color lightningColor = i % 2 == 0 ? Color.cyan : Color.white;
            sr.sprite = player.CreateProjectileSprite(lightningColor);
            
            // Scale and rotate to connect points
            float distance = Vector3.Distance(start, end);
            lightning.transform.localScale = new Vector3(0.1f + i * 0.05f, distance, 1f);
            
            Vector3 direction = (end - start).normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f + Random.Range(-10f, 10f);
            lightning.transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            
            // Stagger destruction times for flickering effect
            Destroy(lightning, 0.1f + i * 0.05f);
        }
    }
}