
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
    private int currentWaypointIndex = 0;

    [Header("Detection")]
    public float detectionRadius = 15f;

    [Range(0f, 360f)]
    public float fieldOfViewAngle = 180f;

    public float chaseSpeed = 3f;
    public float patrolSpeed = 1f;

    [Header("Chase Timeout")]
    [Tooltip("How long the enemy keeps chasing after losing sight")]
    public float lostSightMemory = 4f;

    [Tooltip("Maximum total chase and investigation time")]
    public float maxChaseTime = 15f;

    [Header("Patrol Stuck Detection")]
    public float waypointTimeout = 5f;
    private float _waypointTimer = 0f;

    [Header("Animation")]
    public string walkBoolName = "isWalking";
    private int walkBoolHash;

    [Header("Debug")]
    public bool showDebugRay = true;

    // Cached colliders
    private Collider[] _myColliders;
    private Collider[] _playerColliders;

    private enum State
    {
        Patrol,
        Chase,
        GoingToLastKnown
    }

    private State _state = State.Patrol;

    private Vector3 _lastKnownPlayerPos;

    private float _lostSightTimer = 0f;
    private float _totalChaseTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        walkBoolHash = Animator.StringToHash(walkBoolName);

        _myColliders = GetComponentsInChildren<Collider>();

        if (playerTarget == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null)
                playerTarget = p.transform;
        }

        if (playerTarget != null)
        {
            _playerColliders =
                playerTarget.GetComponentsInChildren<Collider>();
        }

        GoToNextWaypoint();
    }

    void Update()
    {
        if (PauseManager.Instance != null &&
            PauseManager.Instance.IsPaused)
            return;

        if (playerTarget == null)
            return;

        if (_playerColliders == null)
        {
            _playerColliders =
                playerTarget.GetComponentsInChildren<Collider>();
        }

        bool canSee = CanSeePlayer();

        // STATE TRANSITIONS
        switch (_state)
        {
            case State.Patrol:

                if (canSee)
                {
                    _state = State.Chase;

                    _lastKnownPlayerPos = playerTarget.position;

                    _lostSightTimer = lostSightMemory;
                    _totalChaseTimer = maxChaseTime;

                    Debug.Log("[EnemyAI] SPOTTED player -> Chase");
                }

                break;


            case State.Chase:

                _totalChaseTimer -= Time.deltaTime;

                if (_totalChaseTimer <= 0f)
                {
                    Debug.Log("[EnemyAI] Chase timed out -> Patrol");

                    ReturnToPatrol();
                    break;
                }

                if (canSee)
                {
                    _lastKnownPlayerPos = playerTarget.position;
                    _lostSightTimer = lostSightMemory;
                }
                else
                {
                    _lostSightTimer -= Time.deltaTime;

                    if (_lostSightTimer <= 0f)
                    {
                        _state = State.GoingToLastKnown;

                        if (NavMesh.SamplePosition(
                            _lastKnownPlayerPos,
                            out NavMeshHit hit,
                            3f,
                            NavMesh.AllAreas))
                        {
                            agent.SetDestination(hit.position);

                            Debug.Log(
                                "[EnemyAI] Lost sight -> Investigating last known position"
                            );
                        }
                        else
                        {
                            Debug.Log(
                                "[EnemyAI] Cannot find NavMesh near last known position -> Patrol"
                            );

                            ReturnToPatrol();
                        }
                    }
                }

                break;


            case State.GoingToLastKnown:

                _totalChaseTimer -= Time.deltaTime;

                if (_totalChaseTimer <= 0f)
                {
                    Debug.Log(
                        "[EnemyAI] Investigation timed out -> Patrol"
                    );

                    ReturnToPatrol();
                    break;
                }

                if (canSee)
                {
                    _state = State.Chase;

                    _lostSightTimer = lostSightMemory;
                    _totalChaseTimer = maxChaseTime;

                    Debug.Log("[EnemyAI] Spotted again -> Chase");
                }
                else if (!agent.pathPending)
                {
                    if (!agent.hasPath ||
                        agent.pathStatus != NavMeshPathStatus.PathComplete ||
                        agent.remainingDistance <=
                        Mathf.Max(agent.stoppingDistance, 0.5f))
                    {
                        Debug.Log(
                            "[EnemyAI] Investigation finished -> Patrol"
                        );

                        ReturnToPatrol();
                    }
                }

                break;
        }


        // BEHAVIOUR
        switch (_state)
        {
            case State.Patrol:

                agent.speed = patrolSpeed;

                _waypointTimer -= Time.deltaTime;

                if ((!agent.pathPending &&
                     agent.remainingDistance < 0.6f) ||
                    _waypointTimer <= 0f)
                {
                    GoToNextWaypoint();
                }

                break;


            case State.Chase:

                agent.speed = chaseSpeed;

                // Only update destination when player is visible.
                if (canSee)
                {
                    agent.SetDestination(playerTarget.position);

                    FaceTarget(playerTarget.position);
                }

                break;


            case State.GoingToLastKnown:

                agent.speed = chaseSpeed * 0.7f;

                // Keep moving toward the last known position.
                // Do not update destination using hidden player position.

                break;
        }


        // ANIMATION
        if (animator != null)
        {
            animator.SetBool(
                walkBoolHash,
                agent.velocity.magnitude > 0.1f
            );
        }
    }


    bool CanSeePlayer()
    {
        Vector3 eyePos =
            transform.position + Vector3.up * 1.4f;

        Vector3 playerChest =
            playerTarget.position + Vector3.up * 1.0f;

        float dist =
            Vector3.Distance(eyePos, playerChest);

        if (dist > detectionRadius)
        {
            if (showDebugRay)
                Debug.DrawLine(eyePos, playerChest, Color.grey);

            return false;
        }


        // FIELD OF VIEW
        if (fieldOfViewAngle < 360f)
        {
            Vector3 dir =
                (playerChest - eyePos).normalized;

            float angle =
                Vector3.Angle(transform.forward, dir);

            if (angle > fieldOfViewAngle * 0.5f)
            {
                if (showDebugRay)
                    Debug.DrawLine(
                        eyePos,
                        playerChest,
                        Color.blue
                    );

                return false;
            }
        }


        // TEMPORARILY DISABLE OWN COLLIDERS
        // AND PLAYER COLLIDERS

        for (int i = 0; i < _myColliders.Length; i++)
        {
            if (_myColliders[i] != null)
                _myColliders[i].enabled = false;
        }

        for (int i = 0; i < _playerColliders.Length; i++)
        {
            if (_playerColliders[i] != null)
                _playerColliders[i].enabled = false;
        }


        bool blocked =
            Physics.Linecast(eyePos, playerChest);


        // RE-ENABLE COLLIDERS

        for (int i = 0; i < _myColliders.Length; i++)
        {
            if (_myColliders[i] != null)
                _myColliders[i].enabled = true;
        }

        for (int i = 0; i < _playerColliders.Length; i++)
        {
            if (_playerColliders[i] != null)
                _playerColliders[i].enabled = true;
        }


        if (showDebugRay)
        {
            Debug.DrawLine(
                eyePos,
                playerChest,
                blocked ? Color.red : Color.green
            );
        }

        return !blocked;
    }


    void GoToNextWaypoint()
    {
        if (waypoints == null ||
            waypoints.Length == 0)
            return;

        currentWaypointIndex =
            (currentWaypointIndex + 1) % waypoints.Length;

        Transform wp =
            waypoints[currentWaypointIndex];

        if (wp == null)
            return;


        if (NavMesh.SamplePosition(
            wp.position,
            out NavMeshHit hit,
            3f,
            NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            agent.SetDestination(wp.position);
        }

        _waypointTimer = waypointTimeout;

        Debug.Log(
            $"[EnemyAI] Patrol -> Waypoint {currentWaypointIndex}"
        );
    }


    void ReturnToPatrol()
    {
        _state = State.Patrol;

        _lostSightTimer = 0f;
        _totalChaseTimer = 0f;

        agent.ResetPath();

        _waypointTimer = waypointTimeout;

        GoToNextWaypoint();

        Debug.Log("[EnemyAI] Returning to patrol");
    }


    void FaceTarget(Vector3 targetPos)
    {
        Vector3 dir =
            targetPos - transform.position;

        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f)
            return;

        Quaternion lookRot =
            Quaternion.LookRotation(dir);

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                lookRot,
                Time.deltaTime * 8f
            );
    }


    void OnDrawGizmosSelected()
    {
        Color col =
            _state == State.Chase ? Color.red :
            _state == State.GoingToLastKnown ? Color.magenta :
            Color.yellow;

        Gizmos.color = col;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );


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


        if (waypoints != null)
        {
            Gizmos.color = Color.green;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null)
                    continue;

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
