using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text promptLabel;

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

    void Update()
    {
        Interactable target = FindTarget();
        ShowPrompt(target);

        if (target != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            target.Interact();
        }
    }
}
