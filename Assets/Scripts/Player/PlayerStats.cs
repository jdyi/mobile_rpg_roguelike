using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Level System")]
    public int level = 1;
    public int experience = 0;
    public int experienceToNext = 100;
    
    [Header("Stat Multipliers")]
    public float damageMultiplier = 1f;
    public float speedMultiplier = 1f;
    public float healthMultiplier = 1f;
    
    private PlayerClass playerClass;
    private PlayerController playerController;
    
    void Start()
    {
        playerClass = GetComponent<PlayerClass>();
        playerController = GetComponent<PlayerController>();
        
        ApplyMetaUpgrades();
    }
    
    public void GainExperience(int amount)
    {
        experience += amount;
        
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
        
        // Increase stats
        if (playerClass != null)
        {
            playerClass.maxHealth += 10;
            playerClass.currentHealth = playerClass.maxHealth;
            playerClass.attackDamage += 2f;
        }
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLevelUp();
        }
        
        CreateLevelUpEffect();
    }
    
    void ApplyMetaUpgrades()
    {
        MetaProgression meta = FindFirstObjectByType<MetaProgression>();
        if (meta != null)
        {
            healthMultiplier = meta.GetUpgradeMultiplier("Health Boost");
            damageMultiplier = meta.GetUpgradeMultiplier("Damage Boost");
            speedMultiplier = meta.GetUpgradeMultiplier("Speed Boost");
            
            // Apply multipliers
            if (playerClass != null)
            {
                playerClass.maxHealth = Mathf.RoundToInt(playerClass.maxHealth * healthMultiplier);
                playerClass.currentHealth = playerClass.maxHealth;
                playerClass.attackDamage *= damageMultiplier;
            }
            
            if (playerController != null)
            {
                playerController.moveSpeed *= speedMultiplier;
            }
        }
    }
    
    void CreateLevelUpEffect()
    {
        GameObject effect = new GameObject("LevelUpEffect");
        effect.transform.position = transform.position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = new Color(1f, 0.84f, 0f);
        main.startLifetime = 2f;
        main.startSpeed = 3f;
        
        Destroy(effect, 3f);
    }
}