using UnityEngine;

public class MageClass : PlayerClass
{
    [Header("Mage Specific")]
    public int maxMana = 100;
    public int currentMana;
    public float manaRegenRate = 10f;
    public GameObject fireballPrefab;
    public Transform castPoint;
    
    [Header("Spells")]
    public int fireballCost = 20;
    public int arcaneNovaCost = 50;
    public float arcaneNovaRadius = 5f;
    
    public override void Start()
    {
        base.Start();
        currentMana = maxMana;
        InvokeRepeating(nameof(RegenerateMana), 1f, 1f);
    }
    
    public override void PerformAttack()
    {
        if (currentMana >= fireballCost)
        {
            CastFireball();
            currentMana -= fireballCost;
        }
    }
    
    public override void UseAbility()
    {
        if (currentMana >= arcaneNovaCost)
        {
            CastArcaneNova();
            currentMana -= arcaneNovaCost;
        }
    }
    
    void CastFireball()
    {
        if (fireballPrefab == null || castPoint == null) return;
        
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        Vector2 direction = (mousePos - transform.position).normalized;
        
        GameObject fireball = Instantiate(fireballPrefab, castPoint.position, Quaternion.identity);
        Projectile proj = fireball.GetComponent<Projectile>();
        if (proj != null)
        {
            proj.Initialize(direction, attackDamage);
        }
        
        // Visual effect
        CreateSpellEffect(castPoint.position, new Color(1f, 0.5f, 0f));
    }
    
    void CastArcaneNova()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, arcaneNovaRadius, LayerMask.GetMask("Enemy"));
        
        foreach (Collider2D enemy in enemies)
        {
            Enemy enemyScript = enemy.GetComponent<Enemy>();
            if (enemyScript != null)
            {
                enemyScript.TakeDamage((int)(attackDamage * 1.5f));
            }
        }
        
        // Enhanced visual effect
        CreateSpellEffect(transform.position, new Color(0.5f, 0f, 0.5f));
        CreateNovaRing();
    }
    
    void CreateSpellEffect(Vector3 position, Color color)
    {
        GameObject effect = new GameObject("SpellEffect");
        effect.transform.position = position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = color;
        main.startLifetime = 1f;
        main.startSpeed = 5f;
        main.maxParticles = 50;
        
        var emission = particles.emission;
        emission.rateOverTime = 100;
        
        Destroy(effect, 2f);
    }
    
    void CreateNovaRing()
    {
        // Simple ring effect with particles
        GameObject ring = new GameObject("NovaRing");
        ring.transform.position = transform.position;
        
        ParticleSystem particles = ring.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = new Color(0.5f, 0f, 0.5f);
        main.startLifetime = 0.5f;
        main.startSpeed = 8f;
        main.maxParticles = 30;
        
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = arcaneNovaRadius;
        
        Destroy(ring, 1f);
    }
    
    void RegenerateMana()
    {
        if (currentMana < maxMana)
        {
            currentMana = Mathf.Min(maxMana, currentMana + (int)manaRegenRate);
        }
    }
}