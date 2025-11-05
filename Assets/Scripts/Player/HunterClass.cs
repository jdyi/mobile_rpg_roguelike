using UnityEngine;

public class HunterClass : PlayerClass
{
    [Header("Hunter Specific")]
    public GameObject arrowPrefab;
    public Transform bowPoint;
    public int multiShotCount = 3;
    public float spreadAngle = 30f;
    
    [Header("Pet System")]
    public GameObject hawkPrefab;
    private GameObject currentPet;
    
    public override void Start()
    {
        base.Start();
        attackDamage = 30f;
        attackCooldown = 0.8f;
        
        SpawnPet();
    }
    
    public override void PerformAttack()
    {
        ShootArrow();
    }
    
    public override void UseAbility()
    {
        MultiShot();
    }
    
    void ShootArrow()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        Vector2 direction = (mousePos - transform.position).normalized;
        
        GameObject arrow = Instantiate(arrowPrefab, bowPoint.position, Quaternion.identity);
        arrow.GetComponent<Projectile>().Initialize(direction, attackDamage);
        
        // Rotate bow to face target
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle - 90f, Vector3.forward);
    }
    
    void MultiShot()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        Vector2 baseDirection = (mousePos - transform.position).normalized;
        
        for (int i = 0; i < multiShotCount; i++)
        {
            float angleOffset = (i - (multiShotCount - 1) / 2f) * (spreadAngle / (multiShotCount - 1));
            Vector2 direction = Quaternion.Euler(0, 0, angleOffset) * baseDirection;
            
            GameObject arrow = Instantiate(arrowPrefab, bowPoint.position, Quaternion.identity);
            arrow.GetComponent<Projectile>().Initialize(direction, attackDamage * 0.8f); // Slightly reduced damage
        }
    }
    
    void SpawnPet()
    {
        if (hawkPrefab != null && currentPet == null)
        {
            currentPet = Instantiate(hawkPrefab, transform.position + Vector3.up * 2f, Quaternion.identity);
            HawkPet hawkScript = currentPet.GetComponent<HawkPet>();
            if (hawkScript != null)
            {
                hawkScript.SetOwner(transform);
            }
        }
    }
}

public class HawkPet : MonoBehaviour
{
    [Header("Pet Behavior")]
    public float followDistance = 3f;
    public float attackRange = 5f;
    public float moveSpeed = 4f;
    public int damage = 15;
    public float attackCooldown = 2f;
    
    private Transform owner;
    private Transform target;
    private float lastAttackTime;
    
    public void SetOwner(Transform ownerTransform)
    {
        owner = ownerTransform;
    }
    
    void Update()
    {
        if (owner == null) return;
        
        FindTarget();
        
        if (target != null)
        {
            AttackTarget();
        }
        else
        {
            FollowOwner();
        }
    }
    
    void FindTarget()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, attackRange, LayerMask.GetMask("Enemy"));
        
        if (enemies.Length > 0)
        {
            target = enemies[0].transform;
        }
        else
        {
            target = null;
        }
    }
    
    void AttackTarget()
    {
        if (target != null)
        {
            Vector2 direction = (target.position - transform.position).normalized;
            transform.position = Vector2.MoveTowards(transform.position, target.position, moveSpeed * Time.deltaTime);
            
            if (Vector2.Distance(transform.position, target.position) < 1f && Time.time >= lastAttackTime + attackCooldown)
            {
                Enemy enemy = target.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);
                    lastAttackTime = Time.time;
                }
            }
        }
    }
    
    void FollowOwner()
    {
        float distanceToOwner = Vector2.Distance(transform.position, owner.position);
        
        if (distanceToOwner > followDistance)
        {
            Vector2 direction = (owner.position - transform.position).normalized;
            transform.position = Vector2.MoveTowards(transform.position, owner.position, moveSpeed * Time.deltaTime);
        }
    }
}