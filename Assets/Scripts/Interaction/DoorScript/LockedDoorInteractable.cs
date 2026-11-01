using UnityEngine;

public class LockedDoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Requirement")]
    [Tooltip("Change this after testing")]
    [SerializeField] string requiredItemId = "RustyKey"; // change this later
    [SerializeField] string requiredItemDisplayName = "Rusty Key";

    [Header("Animation / Rotation")]
    [SerializeField] Animator doorAnimator;
    [SerializeField] string openTriggerName = "Open";
    [SerializeField] Transform doorPivot;
    [SerializeField] float openAngle = 90f;
    [SerializeField] float openSpeed = 180f;

    [Header("Audio")]
    [SerializeField] AudioClip doorSfx;

    [Header("Feedback")]
    [SerializeField] string unlockedPopup = "The key turns. The door opens.";
    [SerializeField] string lockedPopup = "It's locked. I need a key.";

    private bool _opened = false;
    private float _targetAngle = 0f;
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

    public string GetPrompt() => _opened ? "" : "Open Door";
    public bool CanInteract(GameObject _) => !_opened;

    public void Interact(GameObject interactor)
    {
        if (_opened) return;

        if (PlayerInventory.Instance.Has(requiredItemId))
        {
            _opened = true;
            PlayerInventory.Instance.Remove(requiredItemId);

            if (doorSfx != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(doorSfx);
                else
                    AudioSource.PlayClipAtPoint(doorSfx, transform.position);
            }

            if (doorAnimator != null)
                doorAnimator.SetTrigger(openTriggerName);
            else if (doorPivot != null)
                _targetAngle = openAngle;

            GameEvents.ShowPopup?.Invoke("", unlockedPopup);
            GameEvents.SaveRequested?.Invoke();
        }
        else
        {
            GameEvents.ShowPopup?.Invoke("Locked", lockedPopup);
        }
    }

    void Update()
    {
        if (_opened && doorAnimator == null && doorPivot != null)
        {
            Quaternion target = _closedRotation * Quaternion.Euler(0f, _targetAngle, 0f);
            doorPivot.localRotation = Quaternion.RotateTowards(
                doorPivot.localRotation, target, openSpeed * Time.deltaTime);
        }
    }
}
