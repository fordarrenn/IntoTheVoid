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

    [Header("Debug")]
    [SerializeField] bool drawDebugRay = false;

    private IInteractable _currentTarget;

    private bool _uiBlocking = false;

    void OnEnable()
    {
        // Always start unblocked so a stale true from a previous scene load
        // doesn't permanently freeze interaction when Level_01 loads additively.
        _uiBlocking = false;

        GameEvents.UIBlockingInput += OnUIBlocking;
    }

    void OnDisable()
    {
        GameEvents.UIBlockingInput -= OnUIBlocking;
    }

    void OnUIBlocking(bool blocking) => _uiBlocking = blocking;

    void Update()
    {
        if (_uiBlocking) return;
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

        if (_currentTarget != null && Keyboard.current.eKey.wasPressedThisFrame)
            _currentTarget.Interact(gameObject);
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

        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayer))
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        return null;
    }
}
