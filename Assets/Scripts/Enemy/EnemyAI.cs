
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    public Transform playerTarget;

    private NavMeshAgent agent;
    private Animator animator;

    [Header("Patrol Settings (Waypoints)")]
    public Transform[] waypoints;

    private int currentWaypointIndex = -1;
    private bool hasPatrolDestination = false;

    public float waypointReachDistance = 0.6f;

    [Header("Detection")]
    public float detectionRadius = 15f;

    [Range(0f, 360f)]
    public float fieldOfViewAngle = 180f;

    public float eyeHeight = 1.4f;
    public float playerChestHeight = 1f;

    [Tooltip("Layers that can block or be detected by enemy vision")]
    public LayerMask visionMask = ~0;

    [Header("Movement")]
    public float chaseSpeed = 3f;
    public float patrolSpeed = 1f;

    [Tooltip("How often the enemy updates its chase destination")]
    public float chaseRepathInterval = 0.15f;

    private float chaseDestinationTimer = 0f;

    [Header("Animation")]
    public string walkBoolName = "isWalking";

    private int walkBoolHash;

    [Header("Debug")]
    public bool showDebugRay = true;

    private enum State
    {
        Patrol,
        Chase
    }

    private State currentState = State.Patrol;


    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        walkBoolHash = Animator.StringToHash(walkBoolName);

        // Let the NavMeshAgent handle enemy rotation.
        agent.updateRotation = true;

        agent.isStopped = false;

        // Automatically find player if not assigned.
        if (playerTarget == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                playerTarget = player.transform;
            }
        }

        // Start from waypoint index 0.
        currentWaypointIndex = -1;

        // Begin patrol.
        GoToNextWaypoint();
    }


    void Update()
    {
        if (PauseManager.Instance != null &&
            PauseManager.Instance.IsPaused)
        {
            return;
        }

        if (!agent.isOnNavMesh)
        {
            return;
        }

        bool canSeePlayer =
            playerTarget != null && CanSeePlayer();


        // ==========================================
        // STATE TRANSITIONS
        // ==========================================

        // PATROL -> CHASE
        if (currentState == State.Patrol && canSeePlayer)
        {
            EnterChase();
        }

        // CHASE -> PATROL
        // Immediately stop chasing when player is no longer visible.
        else if (currentState == State.Chase && !canSeePlayer)
        {
            ReturnToPatrol();
        }


        // ==========================================
        // BEHAVIOUR
        // ==========================================

        switch (currentState)
        {
            case State.Patrol:

                agent.isStopped = false;
                agent.speed = patrolSpeed;

                // Only move to another waypoint when the
                // current waypoint has actually been reached.
                if (!hasPatrolDestination)
                {
                    GoToNextWaypoint();
                }
                else if (!agent.pathPending &&
                         agent.hasPath &&
                         agent.remainingDistance <=
                         Mathf.Max(agent.stoppingDistance,
                                   waypointReachDistance))
                {
                    GoToNextWaypoint();
                }

                break;


            case State.Chase:

                agent.isStopped = false;
                agent.speed = chaseSpeed;

                if (playerTarget != null)
                {
                    chaseDestinationTimer -= Time.deltaTime;

                    // Update destination periodically instead
                    // of recalculating the path every single frame.
                    if (chaseDestinationTimer <= 0f)
                    {
                        agent.SetDestination(playerTarget.position);

                        chaseDestinationTimer =
                            Mathf.Max(0.05f, chaseRepathInterval);
                    }
                }

                break;
        }


        // ==========================================
        // ANIMATION
        // ==========================================

        if (animator != null)
        {
            animator.SetBool(
                walkBoolHash,
                agent.velocity.magnitude > 0.1f
            );
        }
    }


    // ==========================================
    // ENTER CHASE
    // ==========================================

    void EnterChase()
    {
        currentState = State.Chase;

        agent.isStopped = false;
        agent.speed = chaseSpeed;

        // Update destination immediately.
        chaseDestinationTimer = 0f;

        if (playerTarget != null)
        {
            agent.SetDestination(playerTarget.position);
        }

        Debug.Log("[EnemyAI] Player spotted! Chasing.");
    }


    // ==========================================
    // RETURN TO PATROL
    // ==========================================

    void ReturnToPatrol()
    {
        currentState = State.Patrol;

        agent.isStopped = false;
        agent.speed = patrolSpeed;

        chaseDestinationTimer = 0f;

        // Stop the chase path.
        agent.ResetPath();

        Debug.Log("[EnemyAI] Player lost! Returning to patrol.");

        // Resume the waypoint that was interrupted
        // when the enemy started chasing.
        if (currentWaypointIndex >= 0 &&
            currentWaypointIndex < waypoints.Length &&
            SetWaypointDestination(currentWaypointIndex))
        {
            return;
        }

        GoToNextWaypoint();
    }


    // ==========================================
    // PLAYER DETECTION
    // ==========================================

    bool CanSeePlayer()
    {
        Vector3 eyePosition =
            transform.position + Vector3.up * eyeHeight;

        Vector3 playerChest =
            playerTarget.position +
            Vector3.up * playerChestHeight;

        Vector3 direction =
            playerChest - eyePosition;

        float distance = direction.magnitude;

        // Detection radius.
        if (distance > detectionRadius || distance <= 0.001f)
        {
            if (showDebugRay)
            {
                Debug.DrawLine(
                    eyePosition,
                    playerChest,
                    Color.grey
                );
            }

            return false;
        }

        direction.Normalize();


        // FIELD OF VIEW

        float angle =
            Vector3.Angle(transform.forward, direction);

        if (angle > fieldOfViewAngle * 0.5f)
        {
            if (showDebugRay)
            {
                Debug.DrawLine(
                    eyePosition,
                    playerChest,
                    Color.blue
                );
            }

            return false;
        }


        // LINE OF SIGHT
        // Find the first object between the enemy and player.
        // Walls and closed doors block vision.

        RaycastHit[] hits = Physics.RaycastAll(
            eyePosition,
            direction,
            distance,
            visionMask,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = Mathf.Infinity;

        Transform closestHit = null;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            Transform hitTransform =
                hit.collider.transform;

            // Ignore the enemy's own colliders.
            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
            {
                continue;
            }

            // Find the nearest object.
            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestHit = hitTransform;
            }
        }


        bool canSee = false;

        if (closestHit != null)
        {
            // Check whether the first object hit belongs
            // to the player.
            canSee =
                closestHit == playerTarget ||
                closestHit.IsChildOf(playerTarget) ||
                playerTarget.IsChildOf(closestHit);
        }


        if (showDebugRay)
        {
            Debug.DrawLine(
                eyePosition,
                playerChest,
                canSee ? Color.green : Color.red
            );
        }

        return canSee;
    }


    // ==========================================
    // WAYPOINT PATROL
    // ==========================================

    void GoToNextWaypoint()
    {
        if (waypoints == null ||
            waypoints.Length == 0)
        {
            hasPatrolDestination = false;
            return;
        }

        // Try the next waypoint.
        for (int i = 0; i < waypoints.Length; i++)
        {
            currentWaypointIndex =
                (currentWaypointIndex + 1) % waypoints.Length;

            if (SetWaypointDestination(currentWaypointIndex))
            {
                return;
            }
        }

        hasPatrolDestination = false;

        Debug.LogWarning(
            "[EnemyAI] No valid patrol waypoint found."
        );
    }


    bool SetWaypointDestination(int index)
    {
        if (waypoints == null ||
            index < 0 ||
            index >= waypoints.Length)
        {
            return false;
        }

        Transform waypoint = waypoints[index];

        if (waypoint == null)
        {
            return false;
        }

        // Find a valid NavMesh position near the waypoint.
        if (NavMesh.SamplePosition(
            waypoint.position,
            out NavMeshHit hit,
            3f,
            agent.areaMask))
        {
            hasPatrolDestination =
                agent.SetDestination(hit.position);

            if (hasPatrolDestination)
            {
                Debug.Log(
                    $"[EnemyAI] Moving to waypoint {index}"
                );

                return true;
            }
        }

        Debug.LogWarning(
            $"[EnemyAI] Could not reach waypoint {index}"
        );

        return false;
    }


    // ==========================================
    // GIZMOS
    // ==========================================

    void OnDrawGizmosSelected()
    {
        Gizmos.color =
            currentState == State.Chase
                ? Color.red
                : Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );


        // FIELD OF VIEW

        if (fieldOfViewAngle < 360f)
        {
            Vector3 left =
                Quaternion.Euler(
                    0,
                    -fieldOfViewAngle * 0.5f,
                    0
                ) * transform.forward * detectionRadius;

            Vector3 right =
                Quaternion.Euler(
                    0,
                    fieldOfViewAngle * 0.5f,
                    0
                ) * transform.forward * detectionRadius;

            Gizmos.color = Color.cyan;

            Gizmos.DrawLine(
                transform.position,
                transform.position + left
            );

            Gizmos.DrawLine(
                transform.position,
                transform.position + right
            );
        }


        // WAYPOINTS

        if (waypoints != null)
        {
            Gizmos.color = Color.green;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null)
                {
                    continue;
                }

                Gizmos.DrawSphere(
                    waypoints[i].position,
                    0.3f
                );

                int next =
                    (i + 1) % waypoints.Length;

                if (waypoints[next] != null)
                {
                    Gizmos.DrawLine(
                        waypoints[i].position,
                        waypoints[next].position
                    );
                }
            }
        }
    }
}
