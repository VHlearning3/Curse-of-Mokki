using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text promptLabel;
    [SerializeField] private PlayerMovement playerMovement;

    // ----- Settings -----
    [SerializeField] private float interactRange = 3f;

    Interactable FindTarget()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange, ~0, QueryTriggerInteraction.Ignore))
        {
            return null;
        }

        return hit.collider.GetComponent<Interactable>();
    }

    void ShowPrompt(Interactable target)
    {
        if (target == null)
        {
            promptLabel.gameObject.SetActive(false);
            return;
        }

        promptLabel.text = target.PromptText;
        promptLabel.gameObject.SetActive(true);
    }

    void HandleHidden()
    {
        ShowPrompt(null);

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            playerMovement.LeaveHiding();
        }
    }

    bool CanInteract()
    {
        if (MenuUtility.AnyMenuOpen)
        {
            return false;
        }

        return playerMovement.ControlEnabled;
    }

    void Update()
    {
        if (!CanInteract())
        {
            ShowPrompt(null);
            return;
        }

        if (playerMovement.IsHidden)
        {
            HandleHidden();
            return;
        }

        Interactable target = FindTarget();
        ShowPrompt(target);

        if (target != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            target.Interact();
        }
    }
}
