using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [Header("Health Bar")]
    public Slider healthBar;
    public Text healthText;
    
    [Header("Mana Bar")]
    public Slider manaBar;
    public Text manaText;
    
    private PlayerClass playerClass;
    private MageClass mageClass;
    
    void Start()
    {
        playerClass = FindFirstObjectByType<PlayerClass>();
        mageClass = FindFirstObjectByType<MageClass>();
        
        if (healthBar != null)
        {
            healthBar.maxValue = playerClass.maxHealth;
            healthBar.value = playerClass.currentHealth;
        }
        
        if (manaBar != null && mageClass != null)
        {
            manaBar.maxValue = mageClass.maxMana;
            manaBar.value = mageClass.currentMana;
        }
    }
    
    void Update()
    {
        UpdateHealthBar();
        UpdateManaBar();
    }
    
    void UpdateHealthBar()
    {
        if (playerClass != null && healthBar != null)
        {
            healthBar.value = playerClass.currentHealth;
            if (healthText != null)
                healthText.text = $"{playerClass.currentHealth}/{playerClass.maxHealth}";
        }
    }
    
    void UpdateManaBar()
    {
        if (mageClass != null && manaBar != null)
        {
            manaBar.value = mageClass.currentMana;
            if (manaText != null)
                manaText.text = $"{mageClass.currentMana}/{mageClass.maxMana}";
        }
    }
}