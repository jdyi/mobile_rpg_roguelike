using UnityEngine;

public enum RogueliteClass { Mage, Warrior, Thief, Hunter }

public class RoguelitePlayer : MonoBehaviour
{
    [Header("Stats")]
    public RogueliteClass playerClass;
    public int maxHealth = 100;
    public int currentHealth;
    public int maxMana = 100;
    public int currentMana;
    public float moveSpeed = 4f;
    
    [Header("Level System")]
    public int level = 1;
    public int experience = 0;
    public int experienceToNext = 100;
    
    [Header("Combat")]
    public float attackCooldown = 1f;
    public int attackDamage = 25;
    
    [Header("Upgrades")]
    public bool hasVampire = false;
    public bool hasLuckyShot = false;
    public bool hasChainLightning = false;
    public bool hasBigFireballs = false;
    public bool hasExplosiveArrows = false;
    public bool hasWhirlwind = false;
    public int multiShotCount = 0;
    
    private Rigidbody2D rb;
    private float lastAttackTime;
    private Vector2 movementInput;
    
    void Start()
    {
        // Use selected class from character selection
        playerClass = SimpleSceneManager.selectedClass;
        
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
        }
        rb.gravityScale = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        
        // Initialize health and mana properly
        if (currentHealth <= 0) currentHealth = maxHealth;
        if (currentMana <= 0) currentMana = maxMana;
        
        // Set sprite based on class
        SetPlayerSprite();
        
        Debug.Log($"Player initialized: Health {currentHealth}/{maxHealth}, Mana {currentMana}/{maxMana}");
        
        // Start mana regeneration
        if (maxMana > 0)
            InvokeRepeating(nameof(RegenerateMana), 1f, 1f);
        
        // Start auto-shooting with class-specific rates
        float attackRate = playerClass == RogueliteClass.Mage ? 2f : 1f;
        InvokeRepeating(nameof(AutoAttack), attackRate, attackRate);
    }
    
    void Update()
    {
        HandleMovement();
        HandleCombat();
    }
    
    void FixedUpdate()
    {
        // Also handle movement in FixedUpdate for physics
        if (rb != null && movementInput != Vector2.zero)
        {
            Vector2 velocity = movementInput * moveSpeed;
            rb.linearVelocity = velocity;
            Debug.Log($"FixedUpdate - Setting velocity: {velocity}");
        }
    }
    
    void HandleMovement()
    {
        if (rb == null) return;
        
        Vector2 velocity = movementInput * moveSpeed;
        rb.linearVelocity = velocity;
        
        if (movementInput != Vector2.zero)
        {
            Debug.Log($"Setting velocity: {velocity}, RB velocity: {rb.linearVelocity}, Position: {transform.position}");
            Debug.Log($"RB constraints: {rb.constraints}, Mass: {rb.mass}, Drag: {rb.linearDamping}");
        }
    }
    
    void HandleCombat()
    {
        // Combat is now handled by touch buttons via MobileUI
    }
    
    void AutoAttack()
    {
        PerformAttack();
    }
    
    void PerformAttack()
    {
        switch (playerClass)
        {
            case RogueliteClass.Mage:
                CastFirebolt();
                break;
            case RogueliteClass.Warrior:
                MeleeAttack();
                break;
            case RogueliteClass.Thief:
                DaggerAttack();
                break;
            case RogueliteClass.Hunter:
                ShootArrow();
                break;
        }
    }
    
    void CastFirebolt()
    {
        Vector2 direction = GetTargetDirection();
        if (direction != Vector2.zero)
        {
            Color fireColor = hasBigFireballs ? new Color(1f, 0.5f, 0f) : Color.red;
            float fireSize = hasBigFireballs ? 2f : 1f;
            CreateLimitedProjectile(direction, fireColor, 4f, 6f, fireSize);
        }
    }
    
    void MeleeAttack()
    {
        if (hasWhirlwind)
        {
            // Whirlwind attack hits all nearby enemies
            Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, 3f);
            foreach (Collider2D enemy in enemies)
            {
                RogueliteEnemy enemyScript = enemy.GetComponent<RogueliteEnemy>();
                if (enemyScript != null)
                {
                    enemyScript.TakeDamage(attackDamage + 15);
                }
            }
            CreateWhirlwindEffect();
        }
        else
        {
            Vector2 direction = GetTargetDirection();
            RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, 2f);
            if (hit.collider != null)
            {
                RogueliteEnemy enemy = hit.collider.GetComponent<RogueliteEnemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage(attackDamage + 10);
                }
            }
        }
    }
    
    void CreateWhirlwindEffect()
    {
        GameObject effect = new GameObject("Whirlwind");
        effect.transform.position = transform.position;
        
        SpriteRenderer sr = effect.AddComponent<SpriteRenderer>();
        sr.sprite = CreateProjectileSprite(new Color(0.8f, 0.8f, 0.8f, 0.5f));
        effect.transform.localScale = Vector3.one * 6f;
        
        Destroy(effect, 0.3f);
    }
    
    void DaggerAttack()
    {
        Vector2 direction = GetTargetDirection();
        CreateProjectile(direction, Color.gray, 6f);
    }
    
    void ShootArrow()
    {
        Vector2 baseDirection = GetTargetDirection();
        
        if (multiShotCount > 0)
        {
            // Multi-shot arrows
            for (int i = -multiShotCount; i <= multiShotCount; i++)
            {
                float angle = i * 15f;
                Vector2 direction = Quaternion.Euler(0, 0, angle) * baseDirection;
                CreateArrowProjectile(direction);
            }
        }
        else
        {
            CreateArrowProjectile(baseDirection);
        }
    }
    
    void CreateArrowProjectile(Vector2 direction)
    {
        Color arrowColor = hasExplosiveArrows ? Color.yellow : new Color(0.6f, 0.4f, 0.2f);
        CreateProjectile(direction, arrowColor, 10f);
    }
    
    Vector2 GetTargetDirection()
    {
        RogueliteEnemy[] enemies = FindObjectsByType<RogueliteEnemy>(FindObjectsSortMode.None);
        RogueliteEnemy nearestEnemy = null;
        float nearestDistance = float.MaxValue;
        float maxRange = playerClass == RogueliteClass.Mage ? 10f : float.MaxValue;
        
        foreach (RogueliteEnemy enemy in enemies)
        {
            float distance = Vector2.Distance(transform.position, enemy.transform.position);
            if (distance < nearestDistance && distance <= maxRange)
            {
                nearestDistance = distance;
                nearestEnemy = enemy;
            }
        }
        
        if (nearestEnemy != null)
        {
            return (nearestEnemy.transform.position - transform.position).normalized;
        }
        else
        {
            return Vector2.up;
        }
    }
    
    public void SetMovementInput(Vector2 input)
    {
        movementInput = input;
        if (input != Vector2.zero)
            Debug.Log($"Movement input: {input}");
    }
    
    public void UseAbility()
    {
        switch (playerClass)
        {
            case RogueliteClass.Mage:
                if (currentMana >= 50) ArcaneNova();
                break;
            case RogueliteClass.Warrior:
                BattleRoar();
                break;
            case RogueliteClass.Thief:
                if (currentMana >= 30) SmokeBomb();
                break;
            case RogueliteClass.Hunter:
                MultiShot();
                break;
        }
    }
    
    void ArcaneNova()
    {
        Debug.Log($"Using Arcane Nova! Mana: {currentMana} -> {currentMana - 50}");
        currentMana -= 50;
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, 4f);
        
        foreach (Collider2D enemy in enemies)
        {
            RogueliteEnemy enemyScript = enemy.GetComponent<RogueliteEnemy>();
            if (enemyScript != null)
            {
                enemyScript.TakeDamage(attackDamage * 2);
            }
        }
        
        CreateExplosionEffect();
    }
    
    void BattleRoar()
    {
        StartCoroutine(DamageBoost(1.5f, 5f));
    }
    
    void SmokeBomb()
    {
        currentMana -= 30;
        StartCoroutine(Invisibility(3f));
    }
    
    void MultiShot()
    {
        Vector2 baseDirection = GetTargetDirection();
        
        for (int i = -1; i <= 1; i++)
        {
            float angle = i * 15f;
            Vector2 direction = Quaternion.Euler(0, 0, angle) * baseDirection;
            CreateProjectile(direction, new Color(0.6f, 0.4f, 0.2f), 10f);
        }
    }
    
    void CreateProjectile(Vector2 direction, Color color, float speed)
    {
        GameObject projectile = new GameObject("Projectile");
        projectile.transform.position = transform.position;
        
        SpriteRenderer sr = projectile.AddComponent<SpriteRenderer>();
        sr.sprite = CreateProjectileSprite(color);
        
        Rigidbody2D projRb = projectile.AddComponent<Rigidbody2D>();
        projRb.gravityScale = 0;
        projRb.linearVelocity = direction * speed;
        
        CircleCollider2D col = projectile.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.1f;
        
        RogueliteProjectile projScript = projectile.AddComponent<RogueliteProjectile>();
        projScript.damage = attackDamage;
        projScript.hasExplosive = hasExplosiveArrows;
        projScript.player = this;
        
        Destroy(projectile, 3f);
    }
    
    void CreateLimitedProjectile(Vector2 direction, Color color, float speed, float maxDistance, float scale = 1f)
    {
        GameObject projectile = new GameObject("Projectile");
        projectile.transform.position = transform.position;
        projectile.transform.localScale = Vector3.one * scale;
        
        SpriteRenderer sr = projectile.AddComponent<SpriteRenderer>();
        sr.sprite = CreateProjectileSprite(color);
        
        Rigidbody2D projRb = projectile.AddComponent<Rigidbody2D>();
        projRb.gravityScale = 0;
        projRb.linearVelocity = direction * speed;
        
        CircleCollider2D col = projectile.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.1f * scale;
        
        RogueliteProjectile projScript = projectile.AddComponent<RogueliteProjectile>();
        int finalDamage = attackDamage;
        
        // Lucky shot double damage
        if (hasLuckyShot && Random.Range(0f, 1f) < 0.2f)
        {
            finalDamage *= 2;
            Debug.Log("LUCKY SHOT! Double damage!");
        }
        
        projScript.damage = finalDamage;
        projScript.hasChainLightning = hasChainLightning;
        projScript.player = this;
        
        // Destroy after traveling max distance
        float timeToTravel = maxDistance / speed;
        Destroy(projectile, timeToTravel);
    }
    
    void CreateExplosionEffect()
    {
        GameObject effect = new GameObject("Explosion");
        effect.transform.position = transform.position;
        
        SpriteRenderer sr = effect.AddComponent<SpriteRenderer>();
        sr.sprite = CreateProjectileSprite(new Color(1f, 0f, 1f, 0.5f));
        effect.transform.localScale = Vector3.one * 8f;
        
        Destroy(effect, 0.5f);
    }
    
    System.Collections.IEnumerator DodgeRoll()
    {
        float rollSpeed = moveSpeed * 2f;
        Vector2 rollDirection = rb.linearVelocity.normalized;
        
        if (rollDirection == Vector2.zero)
            rollDirection = Vector2.up;
        
        rb.linearVelocity = rollDirection * rollSpeed;
        yield return new WaitForSeconds(0.3f);
    }
    
    System.Collections.IEnumerator DamageBoost(float multiplier, float duration)
    {
        int originalDamage = attackDamage;
        attackDamage = Mathf.RoundToInt(attackDamage * multiplier);
        
        GetComponent<SpriteRenderer>().color = Color.yellow;
        
        yield return new WaitForSeconds(duration);
        
        attackDamage = originalDamage;
        GetComponent<SpriteRenderer>().color = Color.white;
    }
    
    System.Collections.IEnumerator Invisibility(float duration)
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color originalColor = sr.color;
        sr.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.3f);
        
        yield return new WaitForSeconds(duration);
        
        sr.color = originalColor;
    }
    
    void RegenerateMana()
    {
        if (currentMana < maxMana)
        {
            currentMana = Mathf.Min(maxMana, currentMana + 5);
        }
    }
    
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    public void GainExperience(int xp)
    {
        experience += xp;
        
        // Vampire healing on kill
        if (hasVampire)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + 5);
            Debug.Log("Vampire heal +5 HP!");
        }
        
        while (experience >= experienceToNext)
        {
            LevelUp();
        }
    }
    
    void LevelUp()
    {
        experience -= experienceToNext;
        level++;
        experienceToNext = Mathf.RoundToInt(experienceToNext * 1.2f);
        
        Debug.Log($"Level Up! Now level {level}");
        
        // Show level up choices
        GameObject levelUpUI = new GameObject("LevelUpUI");
        LevelUpUI levelUpScript = levelUpUI.AddComponent<LevelUpUI>();
        levelUpScript.ShowLevelUpChoices(this);
    }
    
    void Die()
    {
        Debug.Log("Player died! Game Over");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowGameOver();
        }
    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        RogueliteEnemy enemy = other.GetComponent<RogueliteEnemy>();
        if (enemy != null)
        {
            TakeDamage(enemy.damage);
        }
    }
    
    void SetPlayerSprite()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            sr = gameObject.AddComponent<SpriteRenderer>();
            
        switch (playerClass)
        {
            case RogueliteClass.Mage:
                sr.sprite = CreateBlackMageSprite();
                break;
            case RogueliteClass.Warrior:
                sr.sprite = CreateWarriorSprite();
                break;
            case RogueliteClass.Thief:
                sr.sprite = CreateThiefSprite();
                break;
            case RogueliteClass.Hunter:
                sr.sprite = CreateHunterSprite();
                break;
        }
    }
    
    Sprite CreateWarriorSprite()
    {
        Texture2D texture = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        
        Color red = Color.red;
        Color gray = Color.gray;
        
        // Simple warrior (red armor)
        for (int y = 4; y <= 12; y++)
        {
            for (int x = 6; x <= 9; x++)
            {
                pixels[y * 16 + x] = red;
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
    }
    
    Sprite CreateThiefSprite()
    {
        Texture2D texture = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        
        Color green = Color.green;
        
        // Simple thief (green cloak)
        for (int y = 4; y <= 12; y++)
        {
            for (int x = 6; x <= 9; x++)
            {
                pixels[y * 16 + x] = green;
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
    }
    
    Sprite CreateHunterSprite()
    {
        Texture2D texture = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        
        Color brown = new Color(0.6f, 0.4f, 0.2f);
        
        // Simple hunter (brown leather)
        for (int y = 4; y <= 12; y++)
        {
            for (int x = 6; x <= 9; x++)
            {
                pixels[y * 16 + x] = brown;
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
    }
    
    public Sprite CreateProjectileSprite(Color color)
    {
        Texture2D texture = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];
        
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = color;
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
    }
    
    Sprite CreateBlackMageSprite()
    {
        int size = 16;
        Texture2D texture = new Texture2D(size, size);
        Color[] pixels = new Color[size * size];
        
        // Fill with transparent
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;
        
        Color black = Color.black;
        Color blue = new Color(0.2f, 0.3f, 0.8f);
        Color yellow = new Color(1f, 0.9f, 0.2f);
        
        // Pointy wizard hat (properly centered)
        SetPixel(pixels, size, 8, 15, yellow); // Sharp centered point
        SetPixel(pixels, size, 6, 14, black);
        SetPixel(pixels, size, 7, 14, yellow);
        SetPixel(pixels, size, 8, 14, black);
        SetPixel(pixels, size, 5, 13, black);
        SetPixel(pixels, size, 6, 13, yellow);
        SetPixel(pixels, size, 7, 13, yellow);
        SetPixel(pixels, size, 8, 13, yellow);
        SetPixel(pixels, size, 9, 13, black);
        SetPixel(pixels, size, 5, 12, black);
        SetPixel(pixels, size, 6, 12, yellow);
        SetPixel(pixels, size, 7, 12, yellow);
        SetPixel(pixels, size, 8, 12, yellow);
        SetPixel(pixels, size, 9, 12, yellow);
        SetPixel(pixels, size, 10, 12, black);
        // Hat brim with yellow fill and black outline
        SetPixel(pixels, size, 4, 11, black);
        for (int x = 5; x <= 10; x++)
            SetPixel(pixels, size, x, 11, yellow);
        SetPixel(pixels, size, 11, 11, black);
        
        // Face (all black with glowing eyes)
        for (int y = 8; y <= 11; y++)
        {
            for (int x = 5; x <= 10; x++)
            {
                if (x == 5 || x == 10) SetPixel(pixels, size, x, y, black);
                else if ((x == 6 || x == 9) && y == 10) SetPixel(pixels, size, x, y, yellow); // glowing eyes
                else SetPixel(pixels, size, x, y, black);
            }
        }
        
        // Hands - one holding staff, one in front
        Color skin = new Color(0.8f, 0.6f, 0.4f);
        SetPixel(pixels, size, 6, 6, skin); // Left hand in front
        SetPixel(pixels, size, 12, 7, skin); // Right hand holding staff
        
        // Brown wooden staff with better filling
        Color darkBrown = new Color(0.4f, 0.2f, 0.1f);
        Color lightBrown = new Color(0.6f, 0.4f, 0.2f);
        
        // Staff shaft (straight and filled)
        for (int y = 1; y <= 9; y++)
        {
            SetPixel(pixels, size, 13, y, y % 2 == 0 ? darkBrown : lightBrown);
        }
        
        // Staff top completely filled
        SetPixel(pixels, size, 11, 10, lightBrown);
        SetPixel(pixels, size, 12, 10, darkBrown);
        SetPixel(pixels, size, 13, 10, lightBrown);
        SetPixel(pixels, size, 14, 10, darkBrown);
        SetPixel(pixels, size, 11, 11, darkBrown);
        SetPixel(pixels, size, 12, 11, lightBrown);
        SetPixel(pixels, size, 13, 11, darkBrown);
        SetPixel(pixels, size, 14, 11, lightBrown);
        SetPixel(pixels, size, 12, 12, lightBrown);
        SetPixel(pixels, size, 13, 12, darkBrown);
        
        // Blue robe body
        for (int y = 1; y <= 7; y++)
        {
            for (int x = 4; x <= 11; x++)
            {
                if (x == 4 || x == 11) SetPixel(pixels, size, x, y, black);
                else SetPixel(pixels, size, x, y, blue);
            }
        }
        
        // Bottom of robe
        for (int x = 5; x <= 10; x++)
            SetPixel(pixels, size, x, 0, black);
        
        texture.SetPixels(pixels);
        texture.filterMode = FilterMode.Point;
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
    
    void SetPixel(Color[] pixels, int size, int x, int y, Color color)
    {
        if (x >= 0 && x < size && y >= 0 && y < size)
            pixels[y * size + x] = color;
    }
}