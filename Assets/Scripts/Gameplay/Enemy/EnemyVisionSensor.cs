using UnityEngine;

/// <summary>
/// Handles enemy line-of-sight and field-of-view detection (SRP).
/// </summary>
public class EnemyVisionSensor
{
    public bool CanSeeTarget(
        Transform self,
        Transform target,
        float detectionRadius,
        float fovAngle,
        float eyeHeight,
        float targetChestHeight,
        LayerMask visionMask,
        bool showDebugRay)
    {
        if (self == null || target == null) return false;

        Vector3 eyePosition = self.position + Vector3.up * eyeHeight;
        Vector3 targetChest = target.position + Vector3.up * targetChestHeight;
        Vector3 direction = targetChest - eyePosition;
        float distance = direction.magnitude;

        if (distance > detectionRadius || distance <= 0.001f)
        {
            if (showDebugRay) Debug.DrawLine(eyePosition, targetChest, Color.grey);
            return false;
        }

        direction.Normalize();

        float angle = Vector3.Angle(self.forward, direction);
        if (angle > fovAngle * 0.5f)
        {
            if (showDebugRay) Debug.DrawLine(eyePosition, targetChest, Color.blue);
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            eyePosition,
            direction,
            distance,
            visionMask,
            QueryTriggerInteraction.Ignore);

        float closestDistance = Mathf.Infinity;
        Transform closestHit = null;

        for (int i = 0; i < hits.Length; i++)
        {
            var hit = hits[i];
            if (hit.collider == null) continue;

            Transform hitTransform = hit.collider.transform;
            if (hitTransform == self || hitTransform.IsChildOf(self)) continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestHit = hitTransform;
            }
        }

        bool canSee = closestHit != null &&
                      (closestHit == target || closestHit.IsChildOf(target) || target.IsChildOf(closestHit));

        if (showDebugRay)
            Debug.DrawLine(eyePosition, targetChest, canSee ? Color.green : Color.red);

        return canSee;
    }

    public void DrawGizmos(Transform self, float detectionRadius, float fovAngle, bool isChasing)
    {
        if (self == null) return;

        Gizmos.color = isChasing ? Color.red : Color.yellow;
        Gizmos.DrawWireSphere(self.position, detectionRadius);

        if (fovAngle < 360f)
        {
            Vector3 left = Quaternion.Euler(0f, -fovAngle * 0.5f, 0f) * self.forward * detectionRadius;
            Vector3 right = Quaternion.Euler(0f, fovAngle * 0.5f, 0f) * self.forward * detectionRadius;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(self.position, self.position + left);
            Gizmos.DrawLine(self.position, self.position + right);
        }
    }
}
