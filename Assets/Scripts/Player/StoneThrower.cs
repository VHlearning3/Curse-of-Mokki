using UnityEngine;
using UnityEngine.InputSystem;

public class StoneThrower : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData stoneItem;
    [SerializeField] private Rigidbody stonePrefab;
    [SerializeField] private PlayerMovement playerMovement;

    // ----- Settings -----
    [SerializeField] private float throwSpeed = 15f;
    [SerializeField] private float spawnDistance = 0.8f;

    bool CanThrow()
    {
        if (MenuUtility.AnyMenuOpen)
        {
            return false;
        }

        if (playerMovement.IsHidden)
        {
            return false;
        }

        return playerMovement.ControlEnabled;
    }

    void Update()
    {
        if (CanThrow() && Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryThrow();
        }
    }

    void TryThrow()
    {
        if (!inventory.Remove(stoneItem))
        {
            return;
        }

        Vector3 forward = playerCamera.transform.forward;
        Vector3 spawnPoint = playerCamera.transform.position + forward * spawnDistance;

        Rigidbody stone = Instantiate(stonePrefab, spawnPoint, Quaternion.identity);
        stone.linearVelocity = forward * throwSpeed;
    }
}
