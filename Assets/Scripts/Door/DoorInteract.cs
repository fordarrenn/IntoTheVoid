using UnityEngine;
using UnityEngine.InputSystem;

/// Legacy door trigger zone — shows the same "[E] Open the door" prompt
/// as all other interactables by firing GameEvents.InteractPromptShown/Hidden.
public class DoorInteract : MonoBehaviour
{
    public DoorController targetDoor;

    [SerializeField] string promptText = "Open the door";

    private bool _isPlayerNear = false;
    private bool _doorOpen = false;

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
            if (targetDoor == null)
            {
                Debug.LogWarning("[DoorInteract] Target Door is not assigned!");
                return;
            }

            _doorOpen = true;
            targetDoor.ToggleDoor();
            GameEvents.InteractPromptHidden?.Invoke();
        }
    }
}