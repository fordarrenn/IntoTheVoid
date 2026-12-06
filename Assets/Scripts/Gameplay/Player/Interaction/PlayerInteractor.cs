using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] float interactRange = 2.5f;
    [SerializeField] LayerMask interactLayer = ~0;
    [SerializeField] Transform interactOrigin;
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
        if (clickSfx == null) clickSfx = AudioUtility.LoadClip("click_sfx");
        if (doorSfx == null) doorSfx = AudioUtility.LoadClip("door_sfx");
        if (letterSfx == null) letterSfx = AudioUtility.LoadClip("letter_sfx");
        if (keySfx == null) keySfx = AudioUtility.LoadClip("key_sfx");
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
        if (target is DoorInteractable || target is ItemPickup)
            return;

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

    void PlayClip(AudioClip clip) => AudioUtility.PlaySFX(clip, transform.position);

    bool IsDoor(IInteractable target)
    {
        if (target == null) return false;
        if (target is DoorInteractable) return true;

        var comp = target as Component;
        if (comp != null)
        {
            if (comp.name.IndexOf("Door", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                comp.name.IndexOf("Elevator", System.StringComparison.OrdinalIgnoreCase) < 0)
                return true;
        }

        return false;
    }

    bool IsLetter(IInteractable target)
    {
        if (target == null) return false;
        if (target is NotePickup) return true;

        var comp = target as Component;
        if (comp != null)
        {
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

        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayer, QueryTriggerInteraction.Collide))
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        Ray downRay = new Ray(origin, (direction - Vector3.up * 0.45f).normalized);
        if (Physics.Raycast(downRay, out RaycastHit downHit, interactRange, interactLayer, QueryTriggerInteraction.Collide))
        {
            var interactable = downHit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        if (Physics.SphereCast(ray, 0.4f, out RaycastHit sphereHit, interactRange, interactLayer, QueryTriggerInteraction.Collide))
        {
            var interactable = sphereHit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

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
