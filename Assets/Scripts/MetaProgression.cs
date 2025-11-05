using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class MetaUpgrade
{
    public string name;
    public string description;
    public int cost;
    public int currentLevel;
    public int maxLevel;
    public float effectValue;
}

public class MetaProgression : MonoBehaviour
{
    [Header("Meta Currency")]
    public int totalSouls = 0;
    
    [Header("Upgrades")]
    public List<MetaUpgrade> availableUpgrades = new List<MetaUpgrade>();
    
    void Start()
    {
        LoadMetaProgression();
        InitializeUpgrades();
    }
    
    void InitializeUpgrades()
    {
        if (availableUpgrades.Count == 0)
        {
            availableUpgrades.Add(new MetaUpgrade
            {
                name = "Health Boost",
                description = "Increase starting health by 10%",
                cost = 50,
                currentLevel = 0,
                maxLevel = 5,
                effectValue = 0.1f
            });
            
            availableUpgrades.Add(new MetaUpgrade
            {
                name = "Damage Boost",
                description = "Increase damage by 5%",
                cost = 75,
                currentLevel = 0,
                maxLevel = 10,
                effectValue = 0.05f
            });
            
            availableUpgrades.Add(new MetaUpgrade
            {
                name = "Speed Boost",
                description = "Increase movement speed by 8%",
                cost = 60,
                currentLevel = 0,
                maxLevel = 3,
                effectValue = 0.08f
            });
            
            availableUpgrades.Add(new MetaUpgrade
            {
                name = "Mana Efficiency",
                description = "Reduce mana costs by 10%",
                cost = 100,
                currentLevel = 0,
                maxLevel = 3,
                effectValue = 0.1f
            });
            
            availableUpgrades.Add(new MetaUpgrade
            {
                name = "Lucky Find",
                description = "Increase loot drop chance by 15%",
                cost = 80,
                currentLevel = 0,
                maxLevel = 4,
                effectValue = 0.15f
            });
        }
    }
    
    public void OnRunCompleted(int levelsReached, float timeAlive)
    {
        // Calculate souls earned based on performance
        int soulsEarned = levelsReached * 10 + Mathf.RoundToInt(timeAlive / 60f) * 5;
        totalSouls += soulsEarned;
        
        SaveMetaProgression();
        
        Debug.Log($"Run completed! Earned {soulsEarned} souls. Total: {totalSouls}");
    }
    
    public bool CanPurchaseUpgrade(MetaUpgrade upgrade)
    {
        return totalSouls >= upgrade.cost && upgrade.currentLevel < upgrade.maxLevel;
    }
    
    public void PurchaseUpgrade(MetaUpgrade upgrade)
    {
        if (CanPurchaseUpgrade(upgrade))
        {
            totalSouls -= upgrade.cost;
            upgrade.currentLevel++;
            upgrade.cost = Mathf.RoundToInt(upgrade.cost * 1.5f); // Increase cost for next level
            
            SaveMetaProgression();
        }
    }
    
    public float GetUpgradeMultiplier(string upgradeName)
    {
        MetaUpgrade upgrade = availableUpgrades.Find(u => u.name == upgradeName);
        if (upgrade != null)
        {
            return 1f + (upgrade.effectValue * upgrade.currentLevel);
        }
        return 1f;
    }
    
    void SaveMetaProgression()
    {
        PlayerPrefs.SetInt("TotalSouls", totalSouls);
        
        for (int i = 0; i < availableUpgrades.Count; i++)
        {
            PlayerPrefs.SetInt($"Upgrade_{i}_Level", availableUpgrades[i].currentLevel);
            PlayerPrefs.SetInt($"Upgrade_{i}_Cost", availableUpgrades[i].cost);
        }
        
        PlayerPrefs.Save();
    }
    
    void LoadMetaProgression()
    {
        totalSouls = PlayerPrefs.GetInt("TotalSouls", 0);
        
        for (int i = 0; i < availableUpgrades.Count; i++)
        {
            if (PlayerPrefs.HasKey($"Upgrade_{i}_Level"))
            {
                availableUpgrades[i].currentLevel = PlayerPrefs.GetInt($"Upgrade_{i}_Level");
                availableUpgrades[i].cost = PlayerPrefs.GetInt($"Upgrade_{i}_Cost");
            }
        }
    }
}