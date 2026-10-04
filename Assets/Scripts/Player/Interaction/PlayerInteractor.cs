using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("How far the player can reach.")]
    [SerializeField] float interactRange = 2.5f;

    [Tooltip("Which layers to check for interactables. Set this to a 'Interactable' layer for efficiency.")]
    [SerializeField] LayerMask interactLayer = ~0;

    [Tooltip("Where the raycast originates. Usually the main camera.")]
    [SerializeField] Transform rayOrigin;

    [Header("Debug")]
    [SerializeField] bool drawDebugRay = false;

    private IInteractable _currentTarget;

    void Update()
    {
        // Pause check
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

        // Fall back to camera if not assigned
        if (rayOrigin == null && Camera.main != null)
            rayOrigin = Camera.main.transform;

        if (rayOrigin == null) return;

        IInteractable detected = FindInteractable();

        // Update HUD prompt
        if (detected != _currentTarget)
        {
            _currentTarget = detected;

            if (_currentTarget != null)
                GameEvents.InteractPromptShown?.Invoke(_currentTarget.GetPrompt());
            else
                GameEvents.InteractPromptHidden?.Invoke();
        }

        // Interact on E press
        if (_currentTarget != null && Keyboard.current.eKey.wasPressedThisFrame)
            _currentTarget.Interact(gameObject);
    }

    private IInteractable FindInteractable()
    {
        Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);

        if (drawDebugRay)
            Debug.DrawRay(ray.origin, ray.direction * interactRange, Color.yellow);

        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayer))
        {
            // GetComponentInParent so colliders on child objects work too
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
                return interactable;
        }

        return null;
    }
}