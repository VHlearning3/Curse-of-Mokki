using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private Camera playerCamera;

    // ----- Settings -----
    [SerializeField] private float interactRange = 3f;

    void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    void TryInteract()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange, ~0, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        Interactable target = hit.collider.GetComponent<Interactable>();

        if (target == null)
        {
            return;
        }

        target.Interact();
    }
}
