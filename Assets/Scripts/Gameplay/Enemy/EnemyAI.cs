using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Orchestrates Enemy state machine (Patrol / Chase), delegating vision, patrol,
/// and footstep audio to focused SRP helper components.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("Optional ScriptableObject Config")]
    [SerializeField] private EnemyConfigSO config;

    [Header("References")]
    public Transform playerTarget;

    [Header("Patrol Settings (Waypoints)")]
    public Transform[] waypoints;
    public float waypointReachDistance = 0.6f;

    [Header("Detection")]
    public float detectionRadius = 15f;
    [Range(0f, 360f)] public float fieldOfViewAngle = 180f;
    public float eyeHeight = 1.4f;
    public float playerChestHeight = 1f;
    [Tooltip("Layers that can block or be detected by enemy vision")]
    public LayerMask visionMask = ~0;

    [Header("Movement")]
    public float chaseSpeed = 3f;
    public float patrolSpeed = 1f;
    [Tooltip("How often the enemy updates its chase destination")]
    public float chaseRepathInterval = 0.15f;

    [Header("Animation")]
    public string walkBoolName = "isWalking";

    [Header("Footsteps Audio")]
    [SerializeField] private AudioClip[] walkClips;
    [Range(0f, 1f)][SerializeField] private float footstepMaxVolume = 0.7f;
    [SerializeField] private float stepInterval = 0.48f;
    [Range(0.7f, 1.3f)][SerializeField] private float footstepPitch = 0.92f;
    [SerializeField] private float minHearingDistance = 2f;
    [SerializeField] private float maxHearingDistance = 22f;

    [Header("Debug")]
    public bool showDebugRay = true;

    private enum State { Patrol, Chase }

    private NavMeshAgent _agent;
    private Animator _animator;
    private int _walkBoolHash;
    private float _chaseDestinationTimer = 0f;
    private State _currentState = State.Patrol;

    private readonly EnemyVisionSensor _vision = new();
    private readonly EnemyPatrolController _patrol = new();
    private readonly EnemyFootstepAudio _footsteps = new();

    void Awake()
    {
        ApplyConfigIfPresent();
    }

    void ApplyConfigIfPresent()
    {
        if (config == null) return;
        detectionRadius = config.detectionRadius;
        fieldOfViewAngle = config.fieldOfViewAngle;
        eyeHeight = config.eyeHeight;
        playerChestHeight = config.playerChestHeight;
        visionMask = config.visionMask;
        patrolSpeed = config.patrolSpeed;
        chaseSpeed = config.chaseSpeed;
        chaseRepathInterval = config.chaseRepathInterval;
        waypointReachDistance = config.waypointReachDistance;
        walkBoolName = config.walkBoolName;
        footstepMaxVolume = config.footstepMaxVolume;
        stepInterval = config.stepInterval;
        footstepPitch = config.footstepPitch;
        minHearingDistance = config.minHearingDistance;
        maxHearingDistance = config.maxHearingDistance;
    }

    void Start()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
        _walkBoolHash = Animator.StringToHash(walkBoolName);

        _agent.updateRotation = true;
        _agent.isStopped = false;

        if (playerTarget == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerTarget = player.transform;
        }

        _footsteps.Initialize(gameObject, walkClips);
        _patrol.GoToNextWaypoint(_agent, waypoints);
    }

    void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (!_agent.isOnNavMesh) return;

        bool canSeePlayer = _vision.CanSeeTarget(
            transform,
            playerTarget,
            detectionRadius,
            fieldOfViewAngle,
            eyeHeight,
            playerChestHeight,
            visionMask,
            showDebugRay);

        if (_currentState == State.Patrol && canSeePlayer)
            EnterChase();
        else if (_currentState == State.Chase && !canSeePlayer)
            ReturnToPatrol();

        switch (_currentState)
        {
            case State.Patrol:
                _agent.isStopped = false;
                _agent.speed = patrolSpeed;
                if (!_patrol.HasDestination || _patrol.HasReachedDestination(_agent, waypointReachDistance))
                    _patrol.GoToNextWaypoint(_agent, waypoints);
                break;

            case State.Chase:
                _agent.isStopped = false;
                _agent.speed = chaseSpeed;
                if (playerTarget != null)
                {
                    _chaseDestinationTimer -= Time.deltaTime;
                    if (_chaseDestinationTimer <= 0f)
                    {
                        _agent.SetDestination(playerTarget.position);
                        _chaseDestinationTimer = Mathf.Max(0.05f, chaseRepathInterval);
                    }
                }
                break;
        }

        bool isMoving = _agent.velocity.magnitude > 0.1f;
        if (_animator != null)
            _animator.SetBool(_walkBoolHash, isMoving);

        _footsteps.Update(
            isMoving,
            transform,
            playerTarget,
            stepInterval,
            footstepMaxVolume,
            footstepPitch,
            minHearingDistance,
            maxHearingDistance,
            Time.deltaTime);
    }

    void EnterChase()
    {
        _currentState = State.Chase;
        _agent.isStopped = false;
        _agent.speed = chaseSpeed;
        _chaseDestinationTimer = 0f;

        if (playerTarget != null)
            _agent.SetDestination(playerTarget.position);

        Debug.Log("[EnemyAI] Player spotted! Chasing.");
    }

    void ReturnToPatrol()
    {
        _currentState = State.Patrol;
        _agent.isStopped = false;
        _agent.speed = patrolSpeed;
        _chaseDestinationTimer = 0f;
        _agent.ResetPath();

        Debug.Log("[EnemyAI] Player lost! Returning to patrol.");
        _patrol.ResumeOrAdvance(_agent, waypoints);
    }

    void OnDrawGizmosSelected()
    {
        _vision.DrawGizmos(transform, detectionRadius, fieldOfViewAngle, _currentState == State.Chase);
        _patrol.DrawGizmos(waypoints);
    }
}
