using UnityEngine;
using UnityEngine.UI;

public class MobileUI : MonoBehaviour
{
    public TouchJoystick joystick;
    public Button abilityButton;
    
    private RoguelitePlayer player;
    
    void Start()
    {
        player = FindFirstObjectByType<RoguelitePlayer>();
        
        if (abilityButton != null)
        {
            abilityButton.onClick.AddListener(() => {
                if (player != null) player.UseAbility();
            });
        }
    }
    
    void Update()
    {
        if (player != null && joystick != null)
        {
            player.SetMovementInput(joystick.InputVector);
        }
    }
}