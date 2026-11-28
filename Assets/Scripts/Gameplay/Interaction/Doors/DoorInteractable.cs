using UnityEngine;

public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Animation")]
    [SerializeField] Animator doorAnimator;
    [SerializeField] string openTriggerName = "Open";
    [SerializeField] string closeTriggerName = "Close";

    [Header("Fallback Rotation")]
    [SerializeField] Transform doorPivot;
    [SerializeField] float openAngle = 90f;
    [SerializeField] float openSpeed = 180f;

    [Header("Audio")]
    [SerializeField] AudioClip doorSfx;

    [Header("Feedback")]
    [SerializeField] string openPopupText = "The door creaks open.";
    [SerializeField] string closePopupText = "The door closes.";

    private bool _opened = false;
    private Quaternion _closedRotation;

    void Awake()
    {
        if (doorPivot != null)
            _closedRotation = doorPivot.localRotation;

        if (doorSfx == null)
            doorSfx = Resources.Load<AudioClip>("Audio/SFX/door_sfx");
#if UNITY_EDITOR
        if (doorSfx == null)
            doorSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/door_sfx.MP3");
#endif
    }

    public string GetPrompt() => _opened ? "Close Door" : "Open Door";
    public bool CanInteract(GameObject _) => true;

    public void Interact(GameObject interactor)
    {
        _opened = !_opened;

        if (doorSfx != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(doorSfx);
            else
                AudioSource.PlayClipAtPoint(doorSfx, transform.position);
        }

        if (doorAnimator != null)
        {
            doorAnimator.SetTrigger(_opened ? openTriggerName : closeTriggerName);
        }

        string popupText = _opened ? openPopupText : closePopupText;
        if (!string.IsNullOrEmpty(popupText))
            GameEvents.ShowPopup?.Invoke("", popupText);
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
