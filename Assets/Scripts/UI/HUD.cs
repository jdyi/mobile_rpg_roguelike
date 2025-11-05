using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUD : MonoBehaviour
{
    [Header("Health")]
    public Slider healthBar;
    public TextMeshProUGUI healthText;
    
    [Header("Mana/Stamina")]
    public Slider resourceBar;
    public TextMeshProUGUI resourceText;
    
    [Header("Experience")]
    public Slider expBar;
    public TextMeshProUGUI levelText;
    
    [Header("Game Info")]
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI levelInfoText;
    
    private PlayerClass playerClass;
    private PlayerStats playerStats;
    
    void Start()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            playerClass = player.GetComponent<PlayerClass>();
            playerStats = player.GetComponent<PlayerStats>();
        }
    }
    
    void Update()
    {
        UpdateHealthBar();
        UpdateResourceBar();
        UpdateExperienceBar();
        UpdateGameInfo();
    }
    
    void UpdateHealthBar()
    {
        if (playerClass != null && healthBar != null)
        {
            healthBar.maxValue = playerClass.maxHealth;
            healthBar.value = playerClass.currentHealth;
            
            if (healthText != null)
            {
                healthText.text = $"{playerClass.currentHealth}/{playerClass.maxHealth}";
            }
        }
    }
    
    void UpdateResourceBar()
    {
        if (playerClass != null && resourceBar != null)
        {
            // Handle different resource types based on class
            if (playerClass is MageClass mage)
            {
                resourceBar.maxValue = mage.maxMana;
                resourceBar.value = mage.currentMana;
                
                if (resourceText != null)
                {
                    resourceText.text = $"Mana: {mage.currentMana}/{mage.maxMana}";
                }
            }
            else
            {
                // For non-mage classes, could show stamina or other resources
                resourceBar.gameObject.SetActive(false);
            }
        }
    }
    
    void UpdateExperienceBar()
    {
        if (playerStats != null && expBar != null)
        {
            expBar.maxValue = playerStats.experienceToNext;
            expBar.value = playerStats.experience;
            
            if (levelText != null)
            {
                levelText.text = $"Level {playerStats.level}";
            }
        }
    }
    
    void UpdateGameInfo()
    {
        if (GameManager.Instance != null)
        {
            if (timeText != null)
            {
                float time = GameManager.Instance.gameTime;
                int minutes = Mathf.FloorToInt(time / 60f);
                int seconds = Mathf.FloorToInt(time % 60f);
                timeText.text = $"{minutes:00}:{seconds:00}";
            }
            
            if (levelInfoText != null)
            {
                levelInfoText.text = $"Floor {GameManager.Instance.currentLevel}";
            }
        }
    }
}