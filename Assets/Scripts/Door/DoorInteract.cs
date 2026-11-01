using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteract : MonoBehaviour
{
    public DoorController targetDoor;

    [SerializeField] string promptText = "Open the door";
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
            if (!_doorOpen)
                GameEvents.InteractPromptShown?.Invoke(promptText);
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
        if (!_isPlayerNear || _doorOpen) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (targetDoor == null) return;

            _doorOpen = true;
            PlayDoorSfx();
            targetDoor.ToggleDoor();
            GameEvents.InteractPromptHidden?.Invoke();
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
