using UnityEngine;

/// <summary>
/// Unified interactable door supporting both standard toggle doors and key-locked doors.
/// </summary>
public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Lock Requirement")]
    [SerializeField] bool isLocked = false;
    [SerializeField] string requiredItemId = "RustyKey";
    [SerializeField] bool consumeKeyOnUnlock = true;

    [Header("Animation")]
    [SerializeField] Animator doorAnimator;
    [SerializeField] string openTriggerName = "Open";
    [SerializeField] string closeTriggerName = "Close";

    [Header("Fallback Rotation")]
    [SerializeField] Transform doorPivot;
    [SerializeField] float openAngle = 90f;
    [SerializeField] float openSpeed = 180f;
    [SerializeField] bool disableColliderWhenOpen = false;

    [Header("Audio")]
    [SerializeField] AudioClip doorSfx;
    [SerializeField] AudioClip lockedSfx;

    [Header("Prompts & Feedback")]
    [SerializeField] string openPrompt = "Open Door";
    [SerializeField] string closePrompt = "Close Door";
    [SerializeField] string openPopupText = "";
    [SerializeField] string closePopupText = "";
    [SerializeField] string unlockedPopup = "The key turns. The door opens.";
    [SerializeField] string lockedPopup = "It's locked. I need a key.";

    private bool _opened = false;
    private Quaternion _closedRotation;
    private Collider _doorCollider;

    void Awake()
    {
        if (doorPivot == null && doorAnimator == null)
            doorPivot = transform;

        if (doorPivot != null)
        {
            _closedRotation = doorPivot.localRotation;
            _doorCollider = doorPivot.GetComponentInChildren<Collider>();
        }

        if (doorSfx == null)
            doorSfx = AudioUtility.LoadClip("door_sfx");
        if (lockedSfx == null)
            lockedSfx = AudioUtility.LoadClip("click_sfx");
    }

    public string GetPrompt()
    {
        if (isLocked && _opened) return "";
        return _opened ? closePrompt : openPrompt;
    }

    public bool CanInteract(GameObject _)
    {
        if (isLocked && _opened) return false;
        return true;
    }

    public void Interact(GameObject interactor)
    {
        if (isLocked)
        {
            if (_opened) return;

            if (PlayerInventory.Instance != null && PlayerInventory.Instance.Has(requiredItemId))
            {
                _opened = true;
                if (consumeKeyOnUnlock)
                    PlayerInventory.Instance.Remove(requiredItemId);

                PlayDoorTransition();

                if (!string.IsNullOrEmpty(unlockedPopup))
                    GameEvents.ShowPopup?.Invoke("", unlockedPopup);
                GameEvents.SaveRequested?.Invoke();
            }
            else
            {
                AudioUtility.PlaySFX(lockedSfx, transform.position);
                GameEvents.ShowPopup?.Invoke("Locked", lockedPopup);
            }
            return;
        }

        _opened = !_opened;
        PlayDoorTransition();

        string popupText = _opened ? openPopupText : closePopupText;
        if (!string.IsNullOrEmpty(popupText))
            GameEvents.ShowPopup?.Invoke("", popupText);
    }

    void PlayDoorTransition()
    {
        AudioUtility.PlaySFX(doorSfx, transform.position);

        if (doorAnimator != null)
            doorAnimator.SetTrigger(_opened ? openTriggerName : closeTriggerName);

        if (disableColliderWhenOpen && _doorCollider != null)
            _doorCollider.enabled = !_opened;
    }

    void Update()
    {
        if (doorAnimator == null && doorPivot != null)
        {
            float targetAngle = _opened ? openAngle : 0f;
            Quaternion target = _closedRotation * Quaternion.Euler(0f, targetAngle, 0f);
            doorPivot.localRotation = Quaternion.RotateTowards(
                doorPivot.localRotation, target, openSpeed * Time.deltaTime);
        }
    }
}
