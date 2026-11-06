using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteract : MonoBehaviour
{
    public DoorController targetDoor;

    [SerializeField] string openPromptText = "Open the door";
    [SerializeField] string closePromptText = "Close the door";
    [SerializeField] AudioClip doorSfx;

    private bool _isPlayerNear = false;
    private bool _doorOpen = false;

    void Awake()
    {
        if (doorSfx == null)
            doorSfx = Resources.Load<AudioClip>("Audio/SFX/door_sfx") ?? Resources.Load<AudioClip>("Audio/door_sfx");
#if UNITY_EDITOR
        if (doorSfx == null)
            doorSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/door_sfx.MP3")
                      ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/door_sfx.MP3");
#endif
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<CharacterController>() != null || other.CompareTag("Player"))
        {
            _isPlayerNear = true;
            GameEvents.InteractPromptShown?.Invoke(_doorOpen ? closePromptText : openPromptText);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<CharacterController>() != null || other.CompareTag("Player"))
        {
            _isPlayerNear = false;
            GameEvents.InteractPromptHidden?.Invoke();
        }
    }

    void Update()
    {
        if (!_isPlayerNear) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (targetDoor == null) return;

            _doorOpen = !_doorOpen;
            PlayDoorSfx();
            targetDoor.ToggleDoor();

            // Update the prompt to reflect new state
            GameEvents.InteractPromptShown?.Invoke(_doorOpen ? closePromptText : openPromptText);
        }
    }

    void PlayDoorSfx()
    {
        if (doorSfx == null)
            doorSfx = Resources.Load<AudioClip>("Audio/SFX/door_sfx");

        if (doorSfx != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(doorSfx);
            else if (targetDoor != null)
                AudioSource.PlayClipAtPoint(doorSfx, targetDoor.transform.position);
            else
                AudioSource.PlayClipAtPoint(doorSfx, transform.position);
        }
    }
}
