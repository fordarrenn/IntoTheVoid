using UnityEngine;

public class DoorScript : MonoBehaviour
{
    public float openAngle = 90f;
    public float smooth = 2f;
    public bool isOpen = false;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private BoxCollider doorCollider;

    void Start()
    {
        closedRotation = transform.rotation;
        openRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(0, openAngle, 0));

        // Grab the collider automatically
        doorCollider = GetComponent<BoxCollider>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            isOpen = !isOpen;

            // Instantly turn off the collider when opening, turn it back on when closing
            if (doorCollider != null)
            {
                doorCollider.enabled = !isOpen;
            }
        }

        if (isOpen)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, openRotation, Time.deltaTime * smooth);
        }
        else
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, closedRotation, Time.deltaTime * smooth);
        }
    }
}