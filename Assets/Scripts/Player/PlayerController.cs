using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float rollSpeed = 8f;
    public float rollDuration = 0.3f;
    
    [Header("Components")]
    public Rigidbody2D rb;
    public Animator animator;
    public PlayerClass playerClass;
    
    private Vector2 moveInput;
    private bool isRolling = false;
    private float rollTimer;
    private TouchJoystick touchJoystick;
    private MobileControls mobileControls;
    
    void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (playerClass == null) playerClass = GetComponent<PlayerClass>();
        
        // Find mobile input components
        touchJoystick = FindFirstObjectByType<TouchJoystick>();
        mobileControls = FindFirstObjectByType<MobileControls>();
    }
    
    void Update()
    {
        HandleInput();
        HandleRoll();
        UpdateAnimations();
    }
    
    void FixedUpdate()
    {
        HandleMovement();
    }
    
    void HandleInput()
    {
        // Get input from mobile joystick if available, otherwise use keyboard
        if (touchJoystick != null)
        {
            moveInput = touchJoystick.InputVector;
        }
        else if (mobileControls != null)
        {
            moveInput = mobileControls.GetMovementInput();
        }
        else
        {
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        }
        
        if (Input.GetKeyDown(KeyCode.Space) && !isRolling)
        {
            StartRoll();
        }
        
        if (Input.GetMouseButtonDown(0))
        {
            playerClass?.Attack();
        }
        
        if (Input.GetKeyDown(KeyCode.Q))
        {
            playerClass?.UseAbility();
        }
    }
    
    void HandleMovement()
    {
        if (isRolling)
        {
            rb.linearVelocity = transform.up * rollSpeed;
        }
        else
        {
            rb.linearVelocity = moveInput * moveSpeed;
        }
    }
    
    void StartRoll()
    {
        if (!isRolling)
        {
            isRolling = true;
            rollTimer = rollDuration;
            if (animator != null)
            {
                animator.SetTrigger("Roll");
            }
        }
    }
    
    public void TriggerRoll()
    {
        StartRoll();
    }
    
    void HandleRoll()
    {
        if (isRolling)
        {
            rollTimer -= Time.deltaTime;
            if (rollTimer <= 0)
            {
                isRolling = false;
            }
        }
    }
    
    void UpdateAnimations()
    {
        if (animator != null)
        {
            animator.SetFloat("Speed", moveInput.magnitude);
            animator.SetFloat("Horizontal", moveInput.x);
            animator.SetFloat("Vertical", moveInput.y);
        }
        
        if (moveInput != Vector2.zero)
        {
            transform.rotation = Quaternion.LookRotation(Vector3.forward, moveInput);
        }
    }
}