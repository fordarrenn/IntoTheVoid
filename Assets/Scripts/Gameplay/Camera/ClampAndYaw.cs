using UnityEngine;

public class ClampAndYaw : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Transform target;

    [Header("Rotation Limits")]
    [SerializeField] float maxYaw = 12f;
    [SerializeField] float maxPitch = 6f;

    [Header("Deadzone")]
    [SerializeField] float yawDeadzone = 8f;   
    [SerializeField] float pitchDeadzone = 5f; 

    [Header("Smoothing")]
    [SerializeField] float yawSmoothing = 1.5f;
    [SerializeField] float pitchSmoothing = 0.6f;

    [Header("Focus")]
    [SerializeField] Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Center Return")]
    [SerializeField] bool driftToCenter = true;
    [SerializeField] float centerReturnSmoothing = 0.5f; 

    Quaternion baseRotation;
    Vector3 baseFlatForward;
    Vector3 baseRight;
    float currentYaw;
    float currentPitch;

    void Awake()
    {
        baseRotation = transform.rotation;
        baseFlatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        baseRight = baseRotation * Vector3.right;

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
            else Debug.LogWarning($"[ClampAndYaw] Player not found for {name}.");
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 aimPoint = target.position + targetOffset;
        Vector3 desiredDir = (aimPoint - transform.position).normalized;
        Vector3 desiredFlat = Vector3.ProjectOnPlane(desiredDir, Vector3.up).normalized;

        float rawYaw = Vector3.SignedAngle(baseFlatForward, desiredFlat, Vector3.up);
        rawYaw = Mathf.Clamp(rawYaw, -maxYaw, maxYaw);

        float rawPitch = Vector3.SignedAngle(desiredFlat, desiredDir, baseRight);
        rawPitch = Mathf.Clamp(rawPitch, -maxPitch, maxPitch);

        float yawTarget = ApplyDeadzone(rawYaw, yawDeadzone);
        float pitchTarget = ApplyDeadzone(rawPitch, pitchDeadzone);

        float yT = yawSmoothing;
        float pT = pitchSmoothing;
        
        if (driftToCenter && Mathf.Abs(rawYaw) < yawDeadzone && Mathf.Abs(rawPitch) < pitchDeadzone)
        {
            yT = centerReturnSmoothing;
            pT = centerReturnSmoothing;
        }

        float yawLerpT = 1f - Mathf.Exp(-yT * Time.deltaTime);
        float pitchLerpT = 1f - Mathf.Exp(-pT * Time.deltaTime);

        currentYaw = Mathf.Lerp(currentYaw, yawTarget, yawLerpT);
        currentPitch = Mathf.Lerp(currentPitch, pitchTarget, pitchLerpT);

        Quaternion yawX = Quaternion.AngleAxis(currentYaw, Vector3.up);
        Quaternion pitchX = Quaternion.AngleAxis(-currentPitch, baseRight);
        transform.rotation = yawX * baseRotation * pitchX;
    }

    static float ApplyDeadzone(float angle, float deadzone)
    {
        if (Mathf.Abs(angle) < deadzone) return 0f;
        return angle - Mathf.Sign(angle) * deadzone;
    }
}
