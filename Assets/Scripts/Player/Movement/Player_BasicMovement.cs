using UnityEngine;

public class Player_BasicMovement : MonoBehaviour
{
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float turnSpeed = 10f;

    Transform cam;

    void Awake()
    {
        cam = Camera.main.transform;
    }

    void Update()
    {
        float horizon  = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // cam
        Vector3 camForward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 camRight   = Vector3.ProjectOnPlane(cam.right,   Vector3.up).normalized;

        Vector3 moveDir = camForward * vertical + camRight * horizon;
        moveDir.y = 0f;

        if (moveDir.sqrMagnitude < 0.0001f) return;

        // move
        transform.position += moveDir.normalized * (moveSpeed * Time.deltaTime);

        // face
        Quaternion targetRot = Quaternion.LookRotation(moveDir);
        transform.rotation = Quaternion.Slerp(
            transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime)
        );
    }
}