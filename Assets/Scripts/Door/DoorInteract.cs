using UnityEngine;

public class DoorInteract : MonoBehaviour
{
    public DoorController targetDoor; // We will drag the door here!
    public KeyCode interactKey = KeyCode.E;

    private bool isPlayerNear = false;

    void OnTriggerEnter(Collider other)
    {
        // Check if the player entered the zone
        if (other.GetComponent<CharacterController>() != null || other.CompareTag("Player"))
        {
            isPlayerNear = true;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<CharacterController>() != null || other.CompareTag("Player"))
        {
            isPlayerNear = false;
        }
    }

    void Update()
    {
        // If the player is near AND presses E
        if (isPlayerNear && Input.GetKeyDown(interactKey))
        {
            if (targetDoor != null)
            {
                targetDoor.ToggleDoor();
            }
            else
            {
                Debug.LogWarning("Target Door is not assigned in the Inspector!");
            }
        }
    }
}