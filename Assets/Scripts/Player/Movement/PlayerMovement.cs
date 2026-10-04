using UnityEngine;
using UnityEngine.InputSystem;
using PlayerControls;   // namespace from the generated Input Actions file

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 3.5f;
    [SerializeField] float turnSpeed = 120f;

    [Header("Gravity")]
    [SerializeField] float gravity = -20f;
    [SerializeField] float groundedStick = -2f;

    [Header("Animation")]
    [SerializeField] string walkBoolName = "isWalking";

    CharacterController controller;
    Animator animator;
    InputSystem_Actions controls;
    Vector2 moveInput;
    float verticalVelocity;
    int walkBoolHash;

    // UI / pause gating
    private bool _uiBlocking = false;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        controls = new InputSystem_Actions();
        walkBoolHash = Animator.StringToHash(walkBoolName);
    }

    void OnEnable()
    {
        controls.Player.Enable();
        controls.Player.Move.performed += OnMove;
        controls.Player.Move.canceled += OnMove;

        // Subscribe to the UI blocking event
        GameEvents.UIBlockingInput += OnUIBlocking;
    }

    void OnDisable()
    {
        controls.Player.Move.performed -= OnMove;
        controls.Player.Move.canceled -= OnMove;
        controls.Player.Disable();

        GameEvents.UIBlockingInput -= OnUIBlocking;
    }

    void OnMove(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    void OnUIBlocking(bool blocking)
    {
        _uiBlocking = blocking;
    }

    void Update()
    {
        // ---- GATE 1: UI is open (inventory, notes, pause menu, etc.) ----
        if (_uiBlocking)
        {
            // Stop any residual input so the player doesn't keep moving
            moveInput = Vector2.zero;
            animator.SetBool(walkBoolHash, false);
            return;
        }

        // ---- GATE 2: Pause ----
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
        {
            moveInput = Vector2.zero;
            animator.SetBool(walkBoolHash, false);
            return;
        }

        // Read input
        float forward = moveInput.y;
        float turn = moveInput.x;

        // ---- Rotate in place ----
        transform.Rotate(0f, turn * turnSpeed * Time.deltaTime, 0f);

        // ---- Move forward along our facing ----
        Vector3 move = transform.forward * (forward * moveSpeed);

        // ---- Gravity ----
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStick;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        // ---- Apply ----
        controller.Move(move * Time.deltaTime);

        // ---- Animation ----
        animator.SetBool(walkBoolHash, Mathf.Abs(forward) > 0.1f);
    }
}