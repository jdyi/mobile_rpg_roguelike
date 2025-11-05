using UnityEngine;
using UnityEngine.UI;

public class LevelUpUI : MonoBehaviour
{
    private RoguelitePlayer player;
    private GameObject levelUpCanvas;
    
    public void ShowLevelUpChoices(RoguelitePlayer playerRef)
    {
        player = playerRef;
        Time.timeScale = 0f; // Pause game
        
        levelUpCanvas = new GameObject("LevelUpCanvas");
        Canvas canvasComp = levelUpCanvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasComp.sortingOrder = 200;
        levelUpCanvas.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        
        // Add EventSystem if missing
        if(FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        
        // Title
        CreateText(levelUpCanvas.transform, "LEVEL UP!", new Vector2(0.5f, 0.8f), 36);
        CreateText(levelUpCanvas.transform, "Choose your bonus:", new Vector2(0.5f, 0.7f), 24);
        
        // Get 3 random upgrades (mix of class-specific and universal)
        string[] upgrades = GetRandomUpgrades();
        CreateChoiceButton(levelUpCanvas.transform, upgrades[0], new Vector2(0.25f, 0.5f), () => ChooseUpgrade(GetUpgradeKey(upgrades[0])));
        CreateChoiceButton(levelUpCanvas.transform, upgrades[1], new Vector2(0.5f, 0.5f), () => ChooseUpgrade(GetUpgradeKey(upgrades[1])));
        CreateChoiceButton(levelUpCanvas.transform, upgrades[2], new Vector2(0.75f, 0.5f), () => ChooseUpgrade(GetUpgradeKey(upgrades[2])));
    }
    
    void CreateChoiceButton(Transform parent, string text, Vector2 anchor, System.Action onClick)
    {
        GameObject btn = new GameObject("ChoiceButton");
        btn.transform.SetParent(parent);
        
        Image img = btn.AddComponent<Image>();
        img.color = new Color(0.3f, 0.3f, 0.8f);
        
        Button button = btn.AddComponent<Button>();
        button.onClick.AddListener(() => onClick());
        
        RectTransform rect = btn.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(150, 60);
        
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btn.transform);
        Text textComp = textObj.AddComponent<Text>();
        textComp.text = text;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = 16;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
    
    void CreateText(Transform parent, string text, Vector2 anchor, int fontSize)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent);
        Text textComp = textObj.AddComponent<Text>();
        textComp.text = text;
        textComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textComp.fontSize = fontSize;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleCenter;
        
        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(400, 50);
    }
    
    string[] GetRandomUpgrades()
    {
        string[] classUpgrades = GetClassUpgrades();
        string[] universalUpgrades = {"VAMPIRE", "SPEED BOOST", "DAMAGE UP", "HEALTH UP", "LUCKY SHOT"};
        
        // Combine all available upgrades
        System.Collections.Generic.List<string> allUpgrades = new System.Collections.Generic.List<string>();
        allUpgrades.AddRange(classUpgrades);
        allUpgrades.AddRange(universalUpgrades);
        
        // Pick 3 unique upgrades
        string[] result = new string[3];
        for (int i = 0; i < 3; i++)
        {
            int randomIndex = Random.Range(0, allUpgrades.Count);
            result[i] = allUpgrades[randomIndex];
            allUpgrades.RemoveAt(randomIndex); // Remove to prevent duplicates
        }
        
        return result;
    }
    
    string[] GetClassUpgrades()
    {
        switch(player.playerClass)
        {
            case RogueliteClass.Mage:
                return new string[] {"CHAIN LIGHTNING", "BIGGER FIREBALLS", "MANA SHIELD", "TELEPORT"};
            case RogueliteClass.Warrior:
                return new string[] {"WHIRLWIND", "SHIELD BASH", "BERSERKER", "ARMOR UP"};
            case RogueliteClass.Thief:
                return new string[] {"POISON BLADE", "SHADOW CLONE", "BACKSTAB", "STEALTH"};
            case RogueliteClass.Hunter:
                return new string[] {"EXPLOSIVE ARROW", "MULTI-SHOT", "ANIMAL FRIEND", "PIERCING SHOT"};
            default:
                return new string[] {"DAMAGE UP", "SPEED UP", "HEALTH UP"};
        }
    }
    
    string GetUpgradeKey(string displayName)
    {
        switch(displayName)
        {
            case "CHAIN LIGHTNING": return "chainlightning";
            case "BIGGER FIREBALLS": return "bigfireballs";
            case "WHIRLWIND": return "whirlwind";
            case "POISON BLADE": return "poison";
            case "EXPLOSIVE ARROW": return "explosive";
            case "MULTI-SHOT": return "multishot";
            case "VAMPIRE": return "vampire";
            case "SPEED BOOST": return "speed";
            case "DAMAGE UP": return "damage";
            case "HEALTH UP": return "health";
            case "LUCKY SHOT": return "lucky";
            default: return "damage";
        }
    }
    
    void ChooseUpgrade(string upgradeType)
    {
        switch(upgradeType)
        {
            // Universal upgrades
            case "vampire":
                player.hasVampire = true;
                ShowUpgradeText("Heal 5 HP on each kill!");
                break;
            case "speed":
                player.moveSpeed += 1f;
                ShowUpgradeText("Movement speed increased!");
                break;
            case "damage":
                player.attackDamage += 10;
                ShowUpgradeText("Attack damage increased!");
                break;
            case "health":
                player.maxHealth += 30;
                player.currentHealth += 30;
                ShowUpgradeText("Max health increased!");
                break;
            case "lucky":
                player.hasLuckyShot = true;
                ShowUpgradeText("20% chance for double damage!");
                break;
            // Class-specific upgrades
            case "chainlightning":
                player.hasChainLightning = true;
                ShowUpgradeText("Lightning jumps between enemies!");
                break;
            case "bigfireballs":
                player.hasBigFireballs = true;
                ShowUpgradeText("Fireballs are now huge!");
                break;
            case "multishot":
                player.multiShotCount++;
                ShowUpgradeText($"Now shooting {player.multiShotCount + 1} arrows!");
                break;
            case "explosive":
                player.hasExplosiveArrows = true;
                ShowUpgradeText("Arrows explode on impact!");
                break;
            case "whirlwind":
                player.hasWhirlwind = true;
                ShowUpgradeText("Melee attacks hit all nearby enemies!");
                break;
        }
        
        Time.timeScale = 1f;
        Destroy(levelUpCanvas);
        Debug.Log($"Selected upgrade: {upgradeType}");
    }
    
    void ShowUpgradeText(string message)
    {
        Debug.Log(message);
        // Could add floating text effect here
    }
}