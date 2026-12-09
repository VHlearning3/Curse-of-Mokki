using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData item;

    // ----- Settings -----
    [SerializeField] private string pickupSound = "";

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
            if (AudioManager.Instance.HasClip(pickupSound))
            {
                AudioManager.Instance.PlaySFX(pickupSound);
            }
        }
    }
}
