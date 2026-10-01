using UnityEngine;

public class ClampAndYaw : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Leave empty to auto-find the object tagged 'Player' at Awake.")]
    [SerializeField] Transform target;

    [Header("Rotation limits")]
    [SerializeField] float maxYaw = 12f;
    [SerializeField] float maxPitch = 6f;

    [Header("Deadzone (degrees)")]
    [Tooltip("Camera doesn't move until player is outside this angle. Kills micro-jitter.")]
    [SerializeField] float yawDeadzone = 4f;
    [SerializeField] float pitchDeadzone = 3f;

    [Header("Smoothing (lower = lazier, more RE)")]
    [Tooltip("Yaw smoothing. ~1.5 feels like classic RE. ~4 feels snappy.")]
    [SerializeField] float yawSmoothing = 1.8f;
    [Tooltip("Pitch smoothing. Should be much slower than yaw.")]
    [SerializeField] float pitchSmoothing = 0.8f;

    [Header("Target offset")]
    [SerializeField] Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

    Quaternion baseRotation;
    Vector3 baseFlatForward;
    float currentYaw;
    float currentPitch;

    void Awake()
    {
        baseRotation = transform.rotation;
        baseFlatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
            else Debug.LogWarning($"[CameraLookAt] No object tagged 'Player' for {name}.");
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 aimPoint = target.position + targetOffset;
        Vector3 desiredDir = (aimPoint - transform.position).normalized;

        Vector3 desiredFlat = Vector3.ProjectOnPlane(desiredDir, Vector3.up).normalized;

        // Raw yaw angle between base forward and desired direction
        float rawYaw = Vector3.SignedAngle(baseFlatForward, desiredFlat, Vector3.up);
        rawYaw = Mathf.Clamp(rawYaw, -maxYaw, maxYaw);

        // Raw pitch (how much we'd need to tilt up/down)
        float rawPitch = Vector3.SignedAngle(desiredFlat, desiredDir, transform.right);
        rawPitch = Mathf.Clamp(rawPitch, -maxPitch, maxPitch);

        // --- Deadzone ---
        // Inside the deadzone, we pull the desired value toward 0,
        // so the camera drifts back to its rest position when the player is centered.
        float yawTarget = ApplyDeadzone(rawYaw, yawDeadzone);
        float pitchTarget = ApplyDeadzone(rawPitch, pitchDeadzone);

        // --- Smoothing with separate rates for yaw and pitch ---
        float yawT = 1f - Mathf.Exp(-yawSmoothing * Time.deltaTime);
        float pitchT = 1f - Mathf.Exp(-pitchSmoothing * Time.deltaTime);

        currentYaw = Mathf.Lerp(currentYaw, yawTarget, yawT);
        currentPitch = Mathf.Lerp(currentPitch, pitchTarget, pitchT);

        // --- Build rotation from base + smoothed offsets ---
        Quaternion yawQ = Quaternion.AngleAxis(currentYaw, Vector3.up);
        Quaternion pitchQ = Quaternion.AngleAxis(-currentPitch, transform.right);
        transform.rotation = yawQ * baseRotation * pitchQ;
    }

    // If |angle| < deadzone, return 0 (camera stays put).
    // Otherwise, subtract the deadzone so movement starts smoothly from the edge.
    static float ApplyDeadzone(float angle, float deadzone)
    {
        if (Mathf.Abs(angle) < deadzone) return 0f;
        return angle - Mathf.Sign(angle) * deadzone;
    }
}