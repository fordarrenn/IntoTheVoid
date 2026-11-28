using UnityEngine;

/// <summary>
/// ScriptableObject configuration for EnemyAI detection, movement, and footstep audio.
/// </summary>
[CreateAssetMenu(fileName = "EnemyConfig", menuName = "Game/Enemy/Enemy Config")]
public class EnemyConfigSO : ScriptableObject
{
    [Header("Detection")]
    public float detectionRadius = 15f;
    [Range(0f, 360f)] public float fieldOfViewAngle = 180f;
    public float eyeHeight = 1.4f;
    public float playerChestHeight = 1f;
    public LayerMask visionMask = ~0;

    [Header("Movement")]
    public float patrolSpeed = 1f;
    public float chaseSpeed = 3f;
    public float chaseRepathInterval = 0.15f;
    public float waypointReachDistance = 0.6f;

    [Header("Animation")]
    public string walkBoolName = "isWalking";

    [Header("Footsteps Audio")]
    [Range(0f, 1f)] public float footstepMaxVolume = 0.7f;
    public float stepInterval = 0.48f;
    [Range(0.7f, 1.3f)] public float footstepPitch = 0.92f;
    public float minHearingDistance = 2f;
    public float maxHearingDistance = 22f;
}
