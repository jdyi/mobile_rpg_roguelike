using UnityEngine;

public class ThiefClass : PlayerClass
{
    [Header("Thief Specific")]
    public float backstabMultiplier = 2f;
    public float smokeBombDuration = 3f;
    public LayerMask enemyLayer;
    
    private bool isInvisible = false;
    private float invisibilityTimer;
    
    public override void Start()
    {
        base.Start();
        attackDamage = 25f;
        attackCooldown = 0.6f; // Fast attacks
    }
    
    void Update()
    {
        if (isInvisible)
        {
            invisibilityTimer -= Time.deltaTime;
            if (invisibilityTimer <= 0)
            {
                EndInvisibility();
            }
        }
    }
    
    public override void PerformAttack()
    {
        // Dual dagger combo attack
        Vector2 attackDirection = transform.up;
        RaycastHit2D hit = Physics2D.Raycast(transform.position, attackDirection, 1.2f, enemyLayer);
        
        if (hit.collider != null)
        {
            Enemy enemy = hit.collider.GetComponent<Enemy>();
            if (enemy != null)
            {
                float damage = attackDamage;
                
                // Check for backstab
                Vector2 toEnemy = (enemy.transform.position - transform.position).normalized;
                Vector2 enemyForward = enemy.transform.up;
                
                if (Vector2.Dot(toEnemy, enemyForward) > 0.5f) // Behind enemy
                {
                    damage *= backstabMultiplier;
                    CreateBackstabEffect(enemy.transform.position);
                }
                
                enemy.TakeDamage((int)damage);
            }
        }
    }
    
    public override void UseAbility()
    {
        if (!isInvisible)
        {
            ActivateSmokeBomb();
        }
    }
    
    void ActivateSmokeBomb()
    {
        isInvisible = true;
        invisibilityTimer = smokeBombDuration;
        
        // Visual effect
        GameObject smokeEffect = new GameObject("SmokeEffect");
        smokeEffect.transform.position = transform.position;
        ParticleSystem particles = smokeEffect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = Color.gray;
        main.startLifetime = 1f;
        
        // Make player semi-transparent
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Color color = sr.color;
            color.a = 0.5f;
            sr.color = color;
        }
        
        Destroy(smokeEffect, 2f);
    }
    
    void EndInvisibility()
    {
        isInvisible = false;
        
        // Restore player visibility
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Color color = sr.color;
            color.a = 1f;
            sr.color = color;
        }
    }
    
    void CreateBackstabEffect(Vector3 position)
    {
        GameObject effect = new GameObject("BackstabEffect");
        effect.transform.position = position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = Color.red;
        main.startLifetime = 0.5f;
        
        Destroy(effect, 1f);
    }
}