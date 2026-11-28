using UnityEngine;

/// <summary>
/// Detects when the player touches the enemy and triggers death.
/// Attach to the Enemy GameObject (requires a trigger collider).
/// </summary>
[RequireComponent(typeof(Collider))]
public class EnemyKillZone : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Tag used to identify the player.")]
    [SerializeField] string playerTag = "Player";

    [Tooltip("If true, the enemy stops moving after killing the player.")]
    [SerializeField] bool freezeOnKill = true;

    private bool _hasKilled = false;

    void OnTriggerEnter(Collider other)
    {
        if (_hasKilled) return;
        if (!other.CompareTag(playerTag)) return;

        TriggerDeath(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_hasKilled) return;
        if (!collision.collider.CompareTag(playerTag)) return;

        TriggerDeath(collision.collider);
    }

    void TriggerDeath(Collider playerCollider)
    {
        _hasKilled = true;

        // Find PlayerDeath on the player (or use the singleton)
        var death = PlayerDeath.Instance;
        if (death == null)
            death = playerCollider.GetComponentInParent<PlayerDeath>();

        if (death != null && !death.IsDead && !death.IsInvulnerable)
        {
            death.Die();

            // Stop the enemy from moving after the kill
            if (freezeOnKill)
            {
                var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }

                var enemy = GetComponent<EnemyAI>();
                if (enemy != null)
                    enemy.enabled = false;
            }
        }
        else
        {
            Debug.LogWarning("[EnemyKillZone] PlayerDeath component not found on player!");
        }
    }
}
