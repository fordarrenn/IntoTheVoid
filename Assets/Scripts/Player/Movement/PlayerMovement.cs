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

    [Header("Footsteps Audio")]
    [Tooltip("Clips played in ascending sequential order while walking.")]
    [SerializeField] AudioClip[] walkClips;
    [Range(0f, 1f)][SerializeField] float footstepVolume = 0.7f;
    [Tooltip("Time in seconds between each footstep. Natural walking cadence is 0.45s - 0.52s.")]
    [SerializeField] float stepInterval = 0.48f;
    [Tooltip("Base pitch for footsteps. Values around 0.90 - 0.95 make footsteps sound heavier and deeper.")]
    [Range(0.7f, 1.3f)][SerializeField] float footstepPitch = 0.92f;

    CharacterController controller;
    Animator animator;
    AudioSource footstepSource;
    InputSystem_Actions controls;
    Vector2 moveInput;
    float verticalVelocity;
    int walkBoolHash;

    // Footstep sequence state
    int _currentStepIndex = 0;
    float _stepTimer = 0f;
    float _idleTime = 0f;

    // UI / pause gating
    private bool _uiBlocking = false;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        if (controls == null)
            controls = new InputSystem_Actions();
        walkBoolHash = Animator.StringToHash(walkBoolName);

        SetupFootstepAudio();
    }

    void SetupFootstepAudio()
    {
        footstepSource = GetComponent<AudioSource>();
        if (footstepSource == null)
        {
            footstepSource = gameObject.AddComponent<AudioSource>();
            footstepSource.playOnAwake = false;
            footstepSource.spatialBlend = 0f; // Crisp 2D sound on local player
            footstepSource.loop = false;
        }

        LoadWalkClips();
    }

    void LoadWalkClips()
    {
        if (walkClips != null && walkClips.Length > 0) return;

        // 1. Try Resources.LoadAll
        walkClips = Resources.LoadAll<AudioClip>("Audio/SFX/walk_sfx");
        if (walkClips == null || walkClips.Length == 0)
            walkClips = Resources.LoadAll<AudioClip>("Audio/walk_sfx");

#if UNITY_EDITOR
        // 2. Fallback to AssetDatabase in Editor
        if (walkClips == null || walkClips.Length == 0)
        {
            var searchFolders = new[] { "Assets/Audio/SFX/walk_sfx", "Assets/Audio/walk_sfx", "Assets/Audio/SFX" };
            var guids = UnityEditor.AssetDatabase.FindAssets("t:AudioClip", searchFolders);
            if (guids != null && guids.Length > 0)
            {
                var list = new System.Collections.Generic.List<AudioClip>();
                foreach (var g in guids)
                {
                    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                    if (path.IndexOf("Steps_floor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var c = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                        if (c != null) list.Add(c);
                    }
                }
                if (list.Count > 0) walkClips = list.ToArray();
            }
        }
#endif

        // Ensure ascending order (001, 002, ..., 021)
        if (walkClips != null && walkClips.Length > 1)
        {
            System.Array.Sort(walkClips, (a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
        }
    }

    void OnEnable()
    {
        if (controls == null)
            controls = new InputSystem_Actions();

        controls.Player.Enable();
        controls.Player.Move.performed += OnMove;
        controls.Player.Move.canceled += OnMove;

        // Initialize state and subscribe to the UI blocking event
        _uiBlocking = GameEvents.IsInputBlocked;
        GameEvents.UIBlockingInput += OnUIBlocking;
    }

    void OnDisable()
    {
        if (controls != null)
        {
            controls.Player.Move.performed -= OnMove;
            controls.Player.Move.canceled -= OnMove;
            controls.Player.Disable();
        }

        GameEvents.UIBlockingInput -= OnUIBlocking;
    }

    void OnDestroy()
    {
        controls?.Dispose();
        controls = null;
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
        // ---- GATE 1: UI is open or input is blocked (dialogue, cutscene, inventory, etc.) ----
        if (_uiBlocking || GameEvents.IsInputBlocked)
        {
            // Stop any residual input so the player doesn't keep moving
            moveInput = Vector2.zero;
            animator.SetBool(walkBoolHash, false);
            _stepTimer = 0.08f;
            return;
        }

        // ---- GATE 2: Pause ----
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
        {
            moveInput = Vector2.zero;
            animator.SetBool(walkBoolHash, false);
            _stepTimer = 0.08f;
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
        bool isWalking = Mathf.Abs(forward) > 0.1f;
        animator.SetBool(walkBoolHash, isWalking);

        // ---- Footsteps in Ascending Order ----
        UpdateFootsteps(isWalking);
    }

    void UpdateFootsteps(bool isWalking)
    {
        bool isMovingGrounded = isWalking && controller.isGrounded;

        if (isMovingGrounded)
        {
            _idleTime = 0f;
            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                PlayNextFootstep();
            }
        }
        else
        {
            _idleTime += Time.deltaTime;
            if (_idleTime > 1.5f)
            {
                // Reset sequence to beginning (001) after standing still
                _currentStepIndex = 0;
            }

            // Keep timer primed for immediate footstep on resume
            if (_stepTimer > 0.08f)
                _stepTimer = 0.08f;
        }
    }

    void PlayNextFootstep()
    {
        if (walkClips == null || walkClips.Length == 0)
        {
            LoadWalkClips();
            if (walkClips == null || walkClips.Length == 0) return;
        }

        var clip = walkClips[_currentStepIndex];
        // Advance to next slice in ascending order
        _currentStepIndex = (_currentStepIndex + 1) % walkClips.Length;

        if (clip != null)
        {
            if (footstepSource != null)
            {
                footstepSource.pitch = footstepPitch * Random.Range(0.96f, 1.04f);
                footstepSource.PlayOneShot(clip, footstepVolume);
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(clip);
            }
        }

        // Natural cadence between footsteps
        _stepTimer = stepInterval;
    }
}
