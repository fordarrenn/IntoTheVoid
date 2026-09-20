using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Transform playerTransform;
    [SerializeField] Vector3 lookOffset = new Vector3(0f, 1.6f, 0f); // test Altair

    [Header("Orbit")]
    [SerializeField] float distance = 2.5f; // back of Altair
    [SerializeField] float height = 1.8f; // pivot
    [SerializeField] float mouseSensitivity = 4f; // standardize 4-5f
    [SerializeField] float followSmooth = 12f;
    [SerializeField] float minPitch = -20f;
    [SerializeField] float maxPitch = 60f;

    [Header("Collision")]
    [SerializeField] LayerMask collisionMask = ~0; // all layers "NOT"
    [SerializeField] float collisionRadius = 0.25f; // camera thickness
    [SerializeField] float collisionBuffer = 0.1f; // buffer to walls

    float horizon; // horizontal angle
    float vertical; // vertical angle

    void Start()
    {
        if (playerTransform == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        horizon = playerTransform.eulerAngles.y;
        vertical = 15f; // down rot
        SnapToTarget();
    }

    void LateUpdate()
    {
        //mouse
        horizon   += Input.GetAxis("Mouse X") * mouseSensitivity;
        vertical -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        vertical  = Mathf.Clamp(vertical, minPitch, maxPitch);

        //orbit
        Quaternion rot = Quaternion.Euler(vertical, horizon, 0f);
        Vector3 focus = playerTransform.position + lookOffset;
        Vector3 desiredOffset = rot * new Vector3(0f, 0f, -distance) + Vector3.up * (height - lookOffset.y);
        Vector3 desiredPos = focus + desiredOffset;

        // collide
        Vector3 fromFocus = desiredPos - focus;
        float dist = fromFocus.magnitude;

        if (Physics.SphereCast(
                focus, collisionRadius, fromFocus.normalized,
                out RaycastHit hit, dist, collisionMask,
                QueryTriggerInteraction.Ignore))
        {
            desiredPos = focus + fromFocus.normalized * (hit.distance - collisionBuffer);
        }

        // follow
        float t = 1f - Mathf.Exp(-followSmooth * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPos, t);
        Quaternion lookRot = Quaternion.LookRotation(focus - transform.position);
        transform.rotation = Quaternion.Slerp(
            transform.rotation, lookRot, 1f - Mathf.Exp(-followSmooth * Time.deltaTime)
        );
    }

    void SnapToTarget()
    {
        Quaternion rot = Quaternion.Euler(vertical, horizon, 0f);
        Vector3 focus = playerTransform.position + lookOffset;
        transform.position = focus + rot * new Vector3(0f, 0f, -distance) + Vector3.up * (height - lookOffset.y);
        transform.rotation = Quaternion.LookRotation(focus - transform.position);
    }
}