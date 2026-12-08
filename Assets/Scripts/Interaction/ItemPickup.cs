using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData item;

    void Awake()
    {
        if (inventory == null)
        {
            inventory = FindFirstObjectByType<PlayerInventory>();
        }
    }

    public void PickUp()
    {
        int added = inventory.Add(item);

        if (added > 0)
        {
            gameObject.SetActive(false);
        }
    }
}
