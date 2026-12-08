using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    // ----- Events -----
    [SerializeField] private UnityEvent onInteract;

    // ----- Settings -----
    [SerializeField] private string promptText = "E: Use";

    public string PromptText => promptText;

    public void Interact()
    {
        onInteract.Invoke();
    }
}
