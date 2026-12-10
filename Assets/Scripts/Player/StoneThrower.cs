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
    // Vili's hand. Empty = the stone is thrown at once, without an animation.
    [SerializeField] private PlayerHand hand;

    // ----- Settings -----
    [SerializeField] private float throwSpeed = 15f;
    [SerializeField] private float spawnDistance = 0.8f;
    [SerializeField] private string throwSound = "SFX_StoneThrow";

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
            StartThrow();
        }
    }

    void StartThrow()
    {
        if (hand == null)
        {
            TryThrow();
            return;
        }

        if (!inventory.Has(stoneItem) || !hand.CanAct)
        {
            return;
        }

        // The throw animation calls ReleaseStone() when the stone leaves the hand
        hand.PlayThrow();
    }

    // Called by the hand's animation event (PlayerHand.ReleaseStone)
    public void ReleaseStone()
    {
        TryThrow();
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

        if (throwSound != "")
        {
            AudioManager.Instance.PlaySFX(throwSound);
        }
    }
}
