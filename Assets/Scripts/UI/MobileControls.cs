using UnityEngine;
using UnityEngine.UI;

public class MobileControls : MonoBehaviour
{
    [Header("Virtual Joystick")]
    public RectTransform joystickBackground;
    public RectTransform joystickHandle;
    public float joystickRange = 50f;
    
    [Header("Action Buttons")]
    public Button attackButton;
    public Button abilityButton;
    public Button rollButton;
    
    private Vector2 joystickInput;
    private bool isDragging = false;
    private PlayerController playerController;
    
    void Start()
    {
        playerController = FindFirstObjectByType<PlayerController>();
        
        // Setup button listeners
        if (attackButton != null)
            attackButton.onClick.AddListener(() => playerController?.GetComponent<PlayerClass>()?.Attack());
        
        if (abilityButton != null)
            abilityButton.onClick.AddListener(() => playerController?.GetComponent<PlayerClass>()?.UseAbility());
        
        if (rollButton != null)
            rollButton.onClick.AddListener(() => TriggerRoll());
    }
    
    void Update()
    {
        HandleJoystickInput();
        // Movement is now handled by PlayerController
    }
    
    void HandleJoystickInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Input.mousePosition;
            if (RectTransformUtility.RectangleContainsScreenPoint(joystickBackground, mousePos))
            {
                isDragging = true;
            }
        }
        
        if (isDragging)
        {
            Vector2 mousePos = Input.mousePosition;
            Vector2 localPoint;
            
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                joystickBackground, mousePos, null, out localPoint))
            {
                localPoint = Vector2.ClampMagnitude(localPoint, joystickRange);
                joystickHandle.localPosition = localPoint;
                joystickInput = localPoint / joystickRange;
            }
        }
        
        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            joystickHandle.localPosition = Vector2.zero;
            joystickInput = Vector2.zero;
        }
    }
    
    // Movement input is now provided to PlayerController via GetMovementInput()
    
    void TriggerRoll()
    {
        if (playerController != null)
        {
            playerController.TriggerRoll();
        }
    }
    
    public Vector2 GetMovementInput()
    {
        return joystickInput;
    }
}