using UnityEngine;
using UnityEngine.InputSystem;
using PlayerControls;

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
    [SerializeField] AudioClip[] walkClips;
    [Range(0f, 1f)][SerializeField] float footstepVolume = 0.7f;
    [SerializeField] float stepInterval = 0.48f;
    [Range(0.7f, 1.3f)][SerializeField] float footstepPitch = 0.92f;

    CharacterController controller;
    Animator animator;
    AudioSource footstepSource;
    InputSystem_Actions controls;
    Vector2 moveInput;
    float verticalVelocity;
    int walkBoolHash;

    int _currentStepIndex = 0;
    float _stepTimer = 0f;
    float _idleTime = 0f;
    float _groundedTimer = 0f;
    bool _wasIdle = true;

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
            footstepSource.spatialBlend = 0f;
            footstepSource.loop = false;
        }

        LoadWalkClips();
    }

    void LoadWalkClips()
    {
        if (walkClips != null && walkClips.Length > 0) return;

        walkClips = Resources.LoadAll<AudioClip>("Audio/SFX/walk_sfx");
        if (walkClips == null || walkClips.Length == 0)
            walkClips = Resources.LoadAll<AudioClip>("Audio/walk_sfx");

#if UNITY_EDITOR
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
        if (_uiBlocking || GameEvents.IsInputBlocked)
        {
            moveInput = Vector2.zero;
            animator.SetBool(walkBoolHash, false);
            _wasIdle = true;
            return;
        }

        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
        {
            moveInput = Vector2.zero;
            animator.SetBool(walkBoolHash, false);
            _wasIdle = true;
            return;
        }

        float forward = moveInput.y;
        float turn = moveInput.x;

        transform.Rotate(0f, turn * turnSpeed * Time.deltaTime, 0f);

        Vector3 move = transform.forward * (forward * moveSpeed);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStick;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);

        bool isWalking = Mathf.Abs(forward) > 0.1f;
        animator.SetBool(walkBoolHash, isWalking);

        UpdateFootsteps(isWalking);
    }

    void UpdateFootsteps(bool isWalking)
    {
        // Buffer grounded state to avoid micro-airborne flicker on mesh seams/slopes
        if (controller.isGrounded)
            _groundedTimer = 0.15f;
        else
            _groundedTimer -= Time.deltaTime;

        bool isMovingGrounded = isWalking && (_groundedTimer > 0f);

        if (isMovingGrounded)
        {
            if (_wasIdle)
            {
                // Initial step delay to match animation before first foot lands
                _stepTimer = stepInterval * 0.45f;
                _wasIdle = false;
            }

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
            if (_idleTime > 0.2f)
            {
                _wasIdle = true;
            }
            if (_idleTime > 1.5f)
            {
                _currentStepIndex = 0;
            }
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

        _stepTimer = stepInterval;
    }
}
