using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] float range = 2.5f;
    [SerializeField] LayerMask interactMask = ~0;
    [SerializeField] TMP_Text promptText;

    InteractableInterface current;

    void Update()
    {
        FindTarget();

        if (current != null && promptText != null)
            promptText.text = current.Prompt;
        else if (promptText != null)
            promptText.text = "";

        // Replace with new Input System if you migrated:
        if (current != null && Input.GetKeyDown(KeyCode.E))
            current.Interact(gameObject);
    }

    void FindTarget()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, range, interactMask);
        InteractableInterface best = null;
        float bestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            var inter = hit.GetComponentInParent<InteractableInterface>();
            if (inter == null) continue;

            float d = Vector3.SqrMagnitude(hit.transform.position - transform.position);
            if (d < bestDist) { bestDist = d; best = inter; }
        }

        current = best;
    }
}