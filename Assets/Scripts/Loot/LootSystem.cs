using UnityEngine;

public class LootSystem : MonoBehaviour
{
    [Header("Loot Settings")]
    public float pickupRange = 1.5f;
    public LayerMask playerLayer;
    
    [Header("Loot Type")]
    public LootType lootType;
    public int value = 1;
    public Sprite lootSprite;
    
    void Start()
    {
        GetComponent<SpriteRenderer>().sprite = lootSprite;
    }
    
    void Update()
    {
        CheckForPlayer();
    }
    
    void CheckForPlayer()
    {
        Collider2D player = Physics2D.OverlapCircle(transform.position, pickupRange, playerLayer);
        
        if (player != null)
        {
            PickupLoot(player.gameObject);
        }
    }
    
    void PickupLoot(GameObject player)
    {
        switch (lootType)
        {
            case LootType.HealthPotion:
                PlayerClass playerClass = player.GetComponent<PlayerClass>();
                if (playerClass != null)
                {
                    playerClass.currentHealth = Mathf.Min(playerClass.maxHealth, playerClass.currentHealth + value);
                }
                break;
                
            case LootType.ManaPotion:
                MageClass mage = player.GetComponent<MageClass>();
                if (mage != null)
                {
                    mage.currentMana = Mathf.Min(mage.maxMana, mage.currentMana + value);
                }
                break;
                
            case LootType.Experience:
                PlayerStats stats = player.GetComponent<PlayerStats>();
                if (stats != null)
                {
                    stats.GainExperience(value);
                }
                break;
        }
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLootPickup();
        }
        
        CreatePickupEffect();
        Destroy(gameObject);
    }
    
    void CreatePickupEffect()
    {
        GameObject effect = new GameObject("PickupEffect");
        effect.transform.position = transform.position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startColor = GetLootColor();
        main.startLifetime = 0.5f;
        
        Destroy(effect, 1f);
    }
    
    Color GetLootColor()
    {
        switch (lootType)
        {
            case LootType.HealthPotion: return Color.red;
            case LootType.ManaPotion: return Color.blue;
            case LootType.Experience: return Color.yellow;
            default: return Color.white;
        }
    }
}

public enum LootType
{
    HealthPotion,
    ManaPotion,
    Experience
}