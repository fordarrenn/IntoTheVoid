using UnityEngine;
using UnityEngine.Events;
public interface InteractableInterface
{
    string Prompt { get; }
    void Interact(GameObject interactor);
}

public class Interactable : MonoBehaviour, InteractableInterface
{
    [SerializeField] string prompt = "Press E to interact";
    [SerializeField] UnityEvent onInteract;

    public string Prompt => prompt;

    public void Interact(GameObject interactor) => onInteract.Invoke();
}