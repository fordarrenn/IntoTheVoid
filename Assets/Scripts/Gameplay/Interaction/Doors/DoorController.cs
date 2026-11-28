using UnityEngine;

public class DoorController : MonoBehaviour
{
    [Header("Settings")]
    public float openAngle = 90f;
    public float smoothSpeed = 3f;

    private bool isOpen = false;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Collider doorCollider;

    void Start()
    {
        closedRotation = transform.rotation;
        openRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(0, openAngle, 0));

        // Find the collider on the door mesh
        doorCollider = GetComponentInChildren<Collider>();
    }

    void Update()
    {
        if (isOpen)
            transform.rotation = Quaternion.Slerp(transform.rotation, openRotation, Time.deltaTime * smoothSpeed);
        else
            transform.rotation = Quaternion.Slerp(transform.rotation, closedRotation, Time.deltaTime * smoothSpeed);
    }

    public void ToggleDoor()
    {
        isOpen = !isOpen;

        // Turn off the collider when open so the player can walk through
        if (doorCollider != null)
            doorCollider.enabled = !isOpen;
    }
}