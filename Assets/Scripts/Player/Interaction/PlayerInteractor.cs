using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("How far the player can reach.")]
    [SerializeField] float interactRange = 2.5f;

    [Tooltip("Which layers to check for interactables.")]
    [SerializeField] LayerMask interactLayer = ~0;

    [Tooltip("Optional: an empty child used as the ray origin (at chest height). " +
             "If empty, uses the player's transform with chestOffset applied.")]
    [SerializeField] Transform interactOrigin;

    [Tooltip("Height offset from the player's pivot when no interactOrigin is set.")]
    [SerializeField] float chestOffset = 1.2f;

    [Header("Audio Feedback")]
    [SerializeField] AudioClip clickSfx;
    [SerializeField] AudioClip doorSfx;
    [SerializeField] AudioClip letterSfx;
    [SerializeField] AudioClip keySfx;

    [Header("Debug")]
    [SerializeField] bool drawDebugRay = false;

    private IInteractable _currentTarget;
    private bool _uiBlocking = false;
    private int _justClosedUiFrame = -1;
    private float _justClosedUiTime = -999f;

    void Awake()
    {
        LoadAudio();
    }

    void LoadAudio()
    {
        if (clickSfx == null)
            clickSfx = Resources.Load<AudioClip>("Audio/SFX/click_sfx") ?? Resources.Load<AudioClip>("Audio/click_sfx");
        if (doorSfx == null)
            doorSfx = Resources.Load<AudioClip>("Audio/SFX/door_sfx") ?? Resources.Load<AudioClip>("Audio/door_sfx");
        if (letterSfx == null)
            letterSfx = Resources.Load<AudioClip>("Audio/SFX/letter_sfx") ?? Resources.Load<AudioClip>("Audio/letter_sfx");
        if (keySfx == null)
            keySfx = Resources.Load<AudioClip>("Audio/SFX/key_sfx") ?? Resources.Load<AudioClip>("Audio/key_sfx");

#if UNITY_EDITOR
        if (clickSfx == null)
            clickSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/click_sfx.MP3")
                      ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/click_sfx.MP3");
        if (doorSfx == null)
            doorSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/door_sfx.MP3")
                      ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/door_sfx.MP3");
        if (letterSfx == null)
            letterSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/letter_sfx.MP3")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/letter_sfx.MP3");
        if (keySfx == null)
            keySfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/key_sfx.mp3")
                      ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/key_sfx.mp3");
#endif
    }

    void OnEnable()
    {
        _uiBlocking = GameEvents.IsInputBlocked;
        GameEvents.UIBlockingInput += OnUIBlocking;
    }

    void OnDisable()
    {
        GameEvents.UIBlockingInput -= OnUIBlocking;
    }

    void OnUIBlocking(bool blocking)
    {
        _uiBlocking = blocking;
        if (!blocking)
        {
            // Ignore [E] interaction on the exact frame the UI is dismissed and for a short grace window
            _justClosedUiFrame = Time.frameCount;
            _justClosedUiTime = Time.unscaledTime;
        }
    }

    void Update()
    {
        if (_uiBlocking || GameEvents.IsInputBlocked) return;
        if (Time.frameCount <= _justClosedUiFrame + 1 || (Time.unscaledTime - _justClosedUiTime) < 0.25f) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

        IInteractable detected = FindInteractable();

        if (detected != _currentTarget)
        {
            _currentTarget = detected;

            if (_currentTarget != null)
                GameEvents.InteractPromptShown?.Invoke(_currentTarget.GetPrompt());
            else
                GameEvents.InteractPromptHidden?.Invoke();
        }

        if (_currentTarget != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            PlayInteractionAudio(_currentTarget);
            _currentTarget.Interact(gameObject);
        }
    }

    void PlayInteractionAudio(IInteractable target)
    {
        if (IsDoor(target))
        {
            if (doorSfx == null) LoadAudio();
            PlayClip(doorSfx);
        }
        else if (IsLetter(target))
        {
            if (letterSfx == null) LoadAudio();
            PlayClip(letterSfx != null ? letterSfx : clickSfx);
        }
        else if (IsKey(target))
        {
            if (keySfx == null) LoadAudio();
            PlayClip(keySfx != null ? keySfx : clickSfx);
        }
        else
        {
            if (clickSfx == null) LoadAudio();
            PlayClip(clickSfx);
        }
    }

    void PlayClip(AudioClip clip)
    {
        if (clip == null) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip);
        else
            AudioSource.PlayClipAtPoint(clip, transform.position);
    }

    bool IsDoor(IInteractable target)
    {
        if (target == null) return false;
        if (target is DoorInteractable || target is LockedDoorInteractable) return true;

        var comp = target as Component;
        if (comp != null)
        {
            if (comp.GetComponent<DoorController>() != null || comp.GetComponentInParent<DoorController>() != null)
                return true;
            if (comp.GetComponent<DoorInteract>() != null || comp.GetComponentInParent<DoorInteract>() != null)
                return true;
            if (comp.name.IndexOf("Door", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                comp.name.IndexOf("Elevator", System.StringComparison.OrdinalIgnoreCase) < 0)
                return true;
        }

        return false;
    }

    bool IsLetter(IInteractable target)
    {
        if (target == null) return false;
        if (target is LetterInteractable || target is NotePickup) return true;

        var comp = target as Component;
        if (comp != null)
        {
            if (comp.GetComponent<LetterInteractable>() != null || comp.GetComponentInParent<LetterInteractable>() != null)
                return true;
            if (comp.GetComponent<NotePickup>() != null || comp.GetComponentInParent<NotePickup>() != null)
                return true;
            if (comp.name.IndexOf("Letter", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                comp.name.IndexOf("Note", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    bool IsKey(IInteractable target)
    {
        if (target == null) return false;
        if (target is ItemPickup pickup)
        {
            if (pickup.name.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                pickup.GetPrompt().IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        var comp = target as Component;
        if (comp != null)
        {
            if (comp.name.IndexOf("key", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private IInteractable FindInteractable()
    {
        Vector3 origin;
        Vector3 direction;

        if (interactOrigin != null)
        {
            origin = interactOrigin.position;
            direction = interactOrigin.forward;
        }
        else
        {
            origin = transform.position + Vector3.up * chestOffset;
            direction = transform.forward;
        }

        Ray ray = new Ray(origin, direction);

        if (drawDebugRay)
            Debug.DrawRay(ray.origin, ray.direction * interactRange, Color.yellow);

        // 1. Direct forward raycast (QueryTriggerInteraction.Collide ensures trigger colliders like letters/keys are hit)
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayer, QueryTriggerInteraction.Collide))
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        // 2. Downward angled ray (desks and tables are lower than player chest height)
        Ray downRay = new Ray(origin, (direction - Vector3.up * 0.45f).normalized);
        if (Physics.Raycast(downRay, out RaycastHit downHit, interactRange, interactLayer, QueryTriggerInteraction.Collide))
        {
            var interactable = downHit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        // 3. Thick SphereCast forward (0.4m radius) in case ray slightly grazes the collider
        if (Physics.SphereCast(ray, 0.4f, out RaycastHit sphereHit, interactRange, interactLayer, QueryTriggerInteraction.Collide))
        {
            var interactable = sphereHit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        // 4. OverlapSphere proximity check right in front of the player (1.1m radius)
        Collider[] overlaps = Physics.OverlapSphere(origin + direction * 0.75f, 1.1f, interactLayer, QueryTriggerInteraction.Collide);
        for (int i = 0; i < overlaps.Length; i++)
        {
            var interactable = overlaps[i].GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        return null;
    }
}
