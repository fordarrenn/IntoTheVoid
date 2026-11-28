using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Manages enemy waypoint patrol navigation and resumption (SRP).
/// </summary>
public class EnemyPatrolController
{
    public int CurrentWaypointIndex { get; private set; } = -1;
    public bool HasDestination { get; private set; } = false;

    public bool HasReachedDestination(NavMeshAgent agent, float reachDistance)
    {
        if (agent == null) return false;
        return !agent.pathPending &&
               agent.hasPath &&
               agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, reachDistance);
    }

    public void ResumeOrAdvance(NavMeshAgent agent, Transform[] waypoints)
    {
        if (waypoints != null &&
            CurrentWaypointIndex >= 0 &&
            CurrentWaypointIndex < waypoints.Length &&
            SetWaypointDestination(agent, waypoints, CurrentWaypointIndex))
        {
            return;
        }

        GoToNextWaypoint(agent, waypoints);
    }

    public void GoToNextWaypoint(NavMeshAgent agent, Transform[] waypoints)
    {
        if (agent == null || waypoints == null || waypoints.Length == 0)
        {
            HasDestination = false;
            return;
        }

        for (int i = 0; i < waypoints.Length; i++)
        {
            CurrentWaypointIndex = (CurrentWaypointIndex + 1) % waypoints.Length;
            if (SetWaypointDestination(agent, waypoints, CurrentWaypointIndex))
                return;
        }

        HasDestination = false;
        Debug.LogWarning("[EnemyAI] No valid patrol waypoint found.");
    }

    public bool SetWaypointDestination(NavMeshAgent agent, Transform[] waypoints, int index)
    {
        if (agent == null || waypoints == null || index < 0 || index >= waypoints.Length)
            return false;

        Transform waypoint = waypoints[index];
        if (waypoint == null) return false;

        if (NavMesh.SamplePosition(waypoint.position, out NavMeshHit hit, 3f, agent.areaMask))
        {
            HasDestination = agent.SetDestination(hit.position);
            if (HasDestination)
            {
                Debug.Log($"[EnemyAI] Moving to waypoint {index}");
                return true;
            }
        }

        Debug.LogWarning($"[EnemyAI] Could not reach waypoint {index}");
        return false;
    }

    public void DrawGizmos(Transform[] waypoints)
    {
        if (waypoints == null) return;

        Gizmos.color = Color.green;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawSphere(waypoints[i].position, 0.3f);

            int next = (i + 1) % waypoints.Length;
            if (waypoints[next] != null)
                Gizmos.DrawLine(waypoints[i].position, waypoints[next].position);
        }
    }
}
