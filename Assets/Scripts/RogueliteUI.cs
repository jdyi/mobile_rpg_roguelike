using UnityEngine;
using UnityEngine.UI;

public class RogueliteUI : MonoBehaviour
{
    private RoguelitePlayer player;
    private Image hpFill;
    private Image mpFill;
    private Text levelText;
    
    void Start()
    {
        player = FindFirstObjectByType<RoguelitePlayer>();
        
        // Find UI elements
        Transform hpPanel = transform.Find("HPPanel");
        if (hpPanel != null)
            hpFill = hpPanel.Find("HPFill").GetComponent<Image>();
        
        Transform mpPanel = transform.Find("MPPanel");
        if (mpPanel != null)
            mpFill = mpPanel.Find("MPFill").GetComponent<Image>();
        
        levelText = transform.Find("LevelText").GetComponent<Text>();
    }
    
    void Update()
    {
        if (player == null) return;
        
        // Update health bar
        if (hpFill != null)
        {
            float hpPercent = (float)player.currentHealth / player.maxHealth;
            hpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            hpFill.transform.localScale = new Vector3(hpPercent, 1f, 1f);
        }
        
        // Update mana bar
        if (mpFill != null && player.maxMana > 0)
        {
            float mpPercent = (float)player.currentMana / player.maxMana;
            mpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            mpFill.transform.localScale = new Vector3(mpPercent, 1f, 1f);
        }
        
        // Update level text
        if (levelText != null)
        {
            levelText.text = $"Level {player.level} - XP: {player.experience}/{player.experienceToNext}";
        }
    }
}