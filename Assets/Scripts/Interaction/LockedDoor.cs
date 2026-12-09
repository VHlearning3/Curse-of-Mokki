using UnityEngine;
using UnityEngine.Events;

public class LockedDoor : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData key;

    // ----- Events -----
    [SerializeField] private UnityEvent onOpened;

    public void TryOpen()
    {
        if (!inventory.Has(key))
        {
            return;
        }

        onOpened.Invoke();
    }
}
