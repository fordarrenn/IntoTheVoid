using UnityEngine;

public class Test_Movements : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 4f;

    [Header("Mouse Look")]
    [SerializeField] float mouseSensitivity = 3f;
    [SerializeField] bool invertY = false;

    [Header("Camera ref")]
    [SerializeField] Transform cameraPivot;   // child of Player, sits at shoulder height

    float pitch;   // accumulated vertical look, clamped

    void Start()
    {
        if (cameraPivot == null)
        {
            var found = transform.Find("CameraPivot");
            if (found != null) cameraPivot = found;
        }

        // start from current camera rotation
        pitch = 0f;
    }

    void Update()
    {
        // ---- 1. ROTATE THE CHARACTER (yaw) ----
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        transform.Rotate(0f, mouseX, 0f, Space.Self);

        // ---- 2. PITCH THE CAMERA PIVOT (up/down) ----
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        if (invertY) mouseY = -mouseY;
        pitch = Mathf.Clamp(pitch - mouseY, -30f, 45f);

        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        // ---- 3. MOVE relative to the character's own facing ----
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 move = new Vector3(h, 0f, v);
        if (move.sqrMagnitude > 0.0001f)
        {
            move = move.normalized * moveSpeed * Time.deltaTime;
            transform.Translate(move, Space.Self);   // local space = character's facing
        }
    }
}