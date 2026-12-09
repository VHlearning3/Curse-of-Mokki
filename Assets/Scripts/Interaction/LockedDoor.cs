using UnityEngine;
using UnityEngine.Events;

public class LockedDoor : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData key;

    // ----- Events -----
    [SerializeField] private UnityEvent onOpened;

    // ----- Settings -----
    [SerializeField] private string lockedSound = "SFX_InteractionLock1";
    [SerializeField] private string interactionSound = "SFX_InteractionDoor";

    public void TryOpen()
    {
        if (!inventory.Has(key))
        {
            AudioManager.Instance.PlaySFX(lockedSound);
            return;
        }
        AudioManager.Instance.PlaySFX(interactionSound);
        onOpened.Invoke();
    }
}
