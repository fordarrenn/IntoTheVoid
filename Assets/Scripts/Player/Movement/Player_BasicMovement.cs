using UnityEngine;
using UnityEngine.InputSystem;
using PlayerControls;   // <-- namespace from the generated file

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class Player_BasicMovement : MonoBehaviour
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
    InputSystem_Actions controls;   // <-- the actual class name
    Vector2 moveInput;
    float verticalVelocity;
    int walkBoolHash;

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
    }

    void OnDisable()
    {
        controls.Player.Move.performed -= OnMove;
        controls.Player.Move.canceled -= OnMove;
        controls.Player.Disable();
    }

    void OnMove(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    void Update()
    {
        // Tank input
        float forward = moveInput.y;
        float turn = moveInput.x;

        // Rotate in place
        transform.Rotate(0f, turn * turnSpeed * Time.deltaTime, 0f);

        // Move forward along our own facing
        Vector3 move = transform.forward * (forward * moveSpeed);

        // Gravity
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStick;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        // Apply
        controller.Move(move * Time.deltaTime);

        // Animator
        animator.SetBool(walkBoolHash, Mathf.Abs(forward) > 0.1f);
    }
}