using UnityEngine;

public class FixedFollowCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Transform target;

    [Header("Position")]
    [SerializeField] float comfortRadius = 2.5f;
    [SerializeField] float maxApproachDistance = 4f;
    [SerializeField] float approachSmoothing = 1.5f;
    [SerializeField] float returnSmoothing = 0.8f; 
    [SerializeField] bool allowVerticalMovement = false;

    [Header("Rotation Limits")]
    [SerializeField] float maxYaw = 15f;
    [SerializeField] float maxPitch = 10f;
    [SerializeField] float closeRangePitchBonus = 6f;
    [SerializeField] float closeRangeDistance = 2f;

    [Header("Rotation Deadzone")]
    [SerializeField] float yawDeadzone = 5f;
    [SerializeField] float pitchDeadzone = 4f;

    [Header("Rotation Smoothing")]
    [SerializeField] float yawSmoothing = 2f;
    [SerializeField] float pitchSmoothing = 1f;

    [Header("Focus")]
    [SerializeField] Vector3 targetOffset = new Vector3(0f, 1.2f, 0f);

    Vector3 homePosition;
    Quaternion baseRotation;
    Vector3 baseForwardFlat;
    Vector3 baseRightFlat;

    Vector3 currentPosition;
    float currentYaw;
    float currentPitch;

    void Awake()
    {
        homePosition = transform.position;
        baseRotation = transform.rotation;

        baseForwardFlat = Vector3.ProjectOnPlane(baseRotation * Vector3.forward, Vector3.up).normalized;
        baseRightFlat   = Vector3.ProjectOnPlane(baseRotation * Vector3.right,   Vector3.up).normalized;

        currentPosition = homePosition;

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
            else Debug.LogWarning($"[FixedFollowCamera] Player not found for {name}.");
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        UpdatePosition();
        UpdateRotation();
    }

    void UpdatePosition()
    {
        Vector3 homeToPlayer = target.position - homePosition;
        if (!allowVerticalMovement) homeToPlayer.y = 0f;

        float distanceToPlayer = homeToPlayer.magnitude;
        Vector3 desiredPosition;

        if (distanceToPlayer <= comfortRadius)
        {
            desiredPosition = homePosition;
        }
        else
        {
            float overshoot = distanceToPlayer - comfortRadius;
            float moveAmount = Mathf.Min(overshoot, maxApproachDistance);
            Vector3 directionToPlayer = homeToPlayer.normalized;
            Vector3 newPos = homePosition + directionToPlayer * moveAmount;

            if (!allowVerticalMovement) newPos.y = homePosition.y;
            desiredPosition = newPos;
        }

        float distanceToDesired = Vector3.Distance(currentPosition, desiredPosition);
        bool returning = distanceToDesired > 0.01f &&
                         Vector3.Distance(desiredPosition, homePosition) < Vector3.Distance(currentPosition, homePosition);

        float speed = returning ? returnSmoothing : approachSmoothing;
        float t = 1f - Mathf.Exp(-speed * Time.deltaTime);

        currentPosition = Vector3.Lerp(currentPosition, desiredPosition, t);
        transform.position = currentPosition;
    }

    void UpdateRotation()
    {
        Vector3 homeToPlayer = target.position - homePosition;
        if (!allowVerticalMovement) homeToPlayer.y = 0f;
        float distanceToPlayer = homeToPlayer.magnitude;

        if (distanceToPlayer <= comfortRadius)
        {
            float t = 1f - Mathf.Exp(-returnSmoothing * Time.deltaTime);
            currentYaw = Mathf.Lerp(currentYaw, 0f, t);
            currentPitch = Mathf.Lerp(currentPitch, 0f, t);
        }
        else
        {
            Vector3 aimPoint = target.position + targetOffset;
            Vector3 toTarget = aimPoint - transform.position;
            Vector3 toTargetFlat = Vector3.ProjectOnPlane(toTarget, Vector3.up).normalized;

            float rawYaw = Vector3.SignedAngle(baseForwardFlat, toTargetFlat, Vector3.up);
            float rawPitch = Vector3.SignedAngle(toTargetFlat, toTarget.normalized, baseRightFlat);

            float distance = toTarget.magnitude;
            float proximity = Mathf.Clamp01(1f - (distance / closeRangeDistance));
            float pitchBonus = proximity * closeRangePitchBonus;

            float clampedYaw   = Mathf.Clamp(rawYaw,   -maxYaw,   maxYaw);
            float clampedPitch = Mathf.Clamp(rawPitch, -maxPitch, maxPitch) + pitchBonus;

            float yawTarget   = ApplyDeadzone(clampedYaw,   yawDeadzone);
            float pitchTarget = ApplyDeadzone(clampedPitch, pitchDeadzone);

            float yawT   = 1f - Mathf.Exp(-yawSmoothing   * Time.deltaTime);
            float pitchT = 1f - Mathf.Exp(-pitchSmoothing * Time.deltaTime);

            currentYaw   = Mathf.Lerp(currentYaw,   yawTarget,   yawT);
            currentPitch = Mathf.Lerp(currentPitch, pitchTarget, pitchT);
        }

        Quaternion yawQ = Quaternion.AngleAxis(currentYaw, Vector3.up);
        Quaternion pitchQ = Quaternion.AngleAxis(-currentPitch, baseRightFlat);
        transform.rotation = yawQ * pitchQ * baseRotation;
    }

    static float ApplyDeadzone(float angle, float deadzone)
    {
        if (Mathf.Abs(angle) < deadzone) return 0f;
        return angle - Mathf.Sign(angle) * deadzone;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 home = Application.isPlaying ? homePosition : transform.position;
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(home, comfortRadius);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
        Gizmos.DrawWireSphere(home, comfortRadius + maxApproachDistance);
    }
}
