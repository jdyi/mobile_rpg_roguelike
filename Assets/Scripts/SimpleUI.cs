using UnityEngine;
using UnityEngine.UI;

public class SimpleUI : MonoBehaviour
{
    private Text hpText;
    private SimplePlayer player;
    
    void Start()
    {
        hpText = GetComponentInChildren<Text>();
        player = FindFirstObjectByType<SimplePlayer>();
    }
    
    void Update()
    {
        if (player != null && hpText != null)
        {
            hpText.text = $"HP: {player.health}/{player.maxHealth}";
        }
    }
}