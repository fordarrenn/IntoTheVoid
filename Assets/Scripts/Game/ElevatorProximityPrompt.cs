using UnityEngine;

/// <summary>
/// Deprecated: Proximity-based dialogue has been disabled.
/// Elevator locked inner dialogue only appears when the player actually interacts ([E]) via ElevatorInteractable.
/// </summary>
public class ElevatorProximityPrompt : MonoBehaviour
{
    void Awake()
    {
        // Destroy this component immediately so proximity trigger never fires
        Destroy(this);
    }
}
