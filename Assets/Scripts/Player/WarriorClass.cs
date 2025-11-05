using UnityEngine;

public class WarriorClass : PlayerClass
{
    [Header("Warrior Specific")]
    public float chargeDistance = 3f;
    public float battleRoarDuration = 5f;
    public float damageBoostMultiplier = 1.5f;
    public LayerMask enemyLayer;
    
    private bool isBattleRoarActive = false;
    private float battleRoarTimer;
    
    public override void Start()
    {
        base.Start();
        attackDamage = 35f; // Higher base damage
        attackCooldown = 1.2f; // Slower attacks
    }
    
    void Update()
    {
        if (isBattleRoarActive)
        {
            battleRoarTimer -= Time.deltaTime;
            if (battleRoarTimer <= 0)
            {
                isBattleRoarActive = false;
            }
        }
    }
    
    public override void PerformAttack()
    {
        // Melee attack in front of player
        Vector2 attackDirection = transform.up;
        RaycastHit2D hit = Physics2D.Raycast(transform.position, attackDirection, 1.5f, enemyLayer);
        
        if (hit.collider != null)
        {
            Enemy enemy = hit.collider.GetComponent<Enemy>();
            if (enemy != null)
            {
                float damage = attackDamage;
                if (isBattleRoarActive)
                    damage *= damageBoostMultiplier;
                
                enemy.TakeDamage((int)damage);
                
                // Knockback
                Rigidbody2D enemyRb = enemy.GetComponent<Rigidbody2D>();
                if (enemyRb != null)
                {
                    enemyRb.AddForce(attackDirection * 500f);
                }
            }
        }
    }
    
    public override void UseAbility()
    {
        if (!isBattleRoarActive)
        {
            ActivateBattleRoar();
        }
    }
    
    void ActivateBattleRoar()
    {
        isBattleRoarActive = true;
        battleRoarTimer = battleRoarDuration;
        
        // Visual/Audio feedback
        GameObject effect = new GameObject("BattleRoar");
        effect.transform.position = transform.position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = Color.red;
        main.startLifetime = 1f;
        
        Destroy(effect, 2f);
    }
}