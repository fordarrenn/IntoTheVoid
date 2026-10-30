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
    public float detectionRadius = 10f;
    public float chaseSpeed = 1.5f;
    public float patrolSpeed = 0.5f;

    [Header("Animation")]
    public string walkBoolName = "isWalking";
    private int walkBoolHash;

    private bool isChasing = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        walkBoolHash = Animator.StringToHash(walkBoolName);

        if (playerTarget == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTarget = p.transform;
        }
    }

    void Update()
    {
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (playerTarget == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);

        // 1. Determine State (Chasing or Patrolling)
        if (distanceToPlayer <= detectionRadius)
        {
            isChasing = true;
        }
        else if (distanceToPlayer > detectionRadius + 5f) // Add a small buffer so it doesn't flicker states
        {
            isChasing = false;
        }

        // 2. Execute State
        if (isChasing)
        {
            agent.speed = chaseSpeed;
            agent.SetDestination(playerTarget.position);
        }
        else if (waypoints.Length > 0)
        {
            agent.speed = patrolSpeed;
            
            // If we don't have a path, go to the current waypoint
            if (!agent.hasPath || agent.remainingDistance < 0.5f)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }

        // 3. Animation
        // If the agent is moving at all, play walk animation
        if (animator != null)
        {
            animator.SetBool(walkBoolName, agent.velocity.magnitude > 0.1f);
        }
    }

    void OnDrawGizmosSelected()
    {
        // Draw detection sphere
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Draw waypoint paths
        if (waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    Gizmos.DrawSphere(waypoints[i].position, 0.3f);
                    int next = (i + 1) % waypoints.Length;
                    if (waypoints[next] != null)
                        Gizmos.DrawLine(waypoints[i].position, waypoints[next].position);
                }
            }
        }
    }
}