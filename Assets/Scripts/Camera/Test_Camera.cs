// USE THIS WHEN USING TEST_MOVEMENTS

using UnityEngine;

public class Test_Camera : MonoBehaviour
{
    [Header("Attach point")]
    [SerializeField] Transform cameraPivot;

    [Header("Offset from pivot")]
    [SerializeField] float distance = 2.5f;
    [SerializeField] float shoulderOffset = 0.4f;
    [SerializeField] Vector3 lookOffset = new Vector3(0f, 0f, 0f);

    [Header("Smoothing")]
    [SerializeField] float followSmooth = 20f;

    [Header("Collision")]
    [SerializeField] LayerMask collisionMask = ~0;
    [SerializeField] float collisionRadius = 0.2f;
    [SerializeField] float collisionBuffer = 0.05f;

    void LateUpdate()
    {
        if (cameraPivot == null) return;

        // Desired camera position: behind + slightly to the side of the pivot
        Vector3 back = -cameraPivot.forward * distance;
        Vector3 right = cameraPivot.right * shoulderOffset;
        Vector3 focus = cameraPivot.position + cameraPivot.forward * 0f;
        Vector3 desired = cameraPivot.position + back + right;

        // Collision: pull in if a wall is between pivot and camera
        Vector3 fromFocus = desired - cameraPivot.position;
        float dist = fromFocus.magnitude;
        if (Physics.SphereCast(
                cameraPivot.position, collisionRadius, fromFocus.normalized,
                out RaycastHit hit, dist, collisionMask,
                QueryTriggerInteraction.Ignore))
        {
            desired = cameraPivot.position + fromFocus.normalized * (hit.distance - collisionBuffer);
        }

        // Smooth follow
        float t = 1f - Mathf.Exp(-followSmooth * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, t);

        // Always look along the pivot's forward, plus a small lookOffset
        Vector3 lookTarget = cameraPivot.position + cameraPivot.forward * 5f + lookOffset;
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(lookTarget - transform.position),
            1f - Mathf.Exp(-followSmooth * Time.deltaTime)
        );
    }
}