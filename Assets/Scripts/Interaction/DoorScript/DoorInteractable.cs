using UnityEngine;

public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Animation")]
    [Tooltip("Optional Animator on the door. If empty, the pivot will rotate directly.")]
    [SerializeField] Animator doorAnimator;
    [SerializeField] string openTriggerName = "Open";

    [Header("Fallback Rotation (if no Animator)")]
    [Tooltip("Pivot that swings. Usually the door's hinge — a child empty.")]
    [SerializeField] Transform doorPivot;
    [SerializeField] float openAngle = 90f;
    [SerializeField] float openSpeed = 180f;

    [Header("Audio")]
    [SerializeField] AudioClip doorSfx;

    [Header("Feedback")]
    [SerializeField] string openPopupText = "The door creaks open.";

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

    public string GetPrompt() => "Open Door";
    public bool CanInteract(GameObject _) => !_opened;

    public void Interact(GameObject interactor)
    {
        if (_opened) return;
        _opened = true;

        if (doorSfx != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(doorSfx);
            else
                AudioSource.PlayClipAtPoint(doorSfx, transform.position);
        }

        if (doorAnimator != null)
        {
            doorAnimator.SetTrigger(openTriggerName);
        }
        else if (doorPivot != null)
        {
            _targetAngle = openAngle;
        }

        if (!string.IsNullOrEmpty(openPopupText))
            GameEvents.ShowPopup?.Invoke("", openPopupText);
    }

    void Update()
    {
        // fallback rotation, only runs if we used pivot instead of animator
        if (_opened && doorAnimator == null && doorPivot != null)
        {
            Quaternion target = _closedRotation * Quaternion.Euler(0f, _targetAngle, 0f);
            doorPivot.localRotation = Quaternion.RotateTowards(
                doorPivot.localRotation, target, openSpeed * Time.deltaTime);
        }
    }
}
