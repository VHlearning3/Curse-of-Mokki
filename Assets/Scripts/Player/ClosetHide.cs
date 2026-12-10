using UnityEngine;

/// <summary>
/// "E: Hide" for a closet prefab (Closet_Hiding): the closet's Interactable calls Hide(), which finds the
/// player and hides it in this closet's HidingSpot. No scene reference needed, so the prefab works when dragged in.
/// </summary>
public class ClosetHide : MonoBehaviour
{
    [Tooltip("The closet's hiding spot. Empty = the first HidingSpot below this object.")]
    [SerializeField] HidingSpot spot;

    PlayerMovement player;

    void Reset() => spot = GetComponentInChildren<HidingSpot>(true);

    public void Hide()
    {
        if (spot == null) spot = GetComponentInChildren<HidingSpot>(true);
        if (player == null) player = FindFirstObjectByType<PlayerMovement>();
        if (player != null && spot != null) player.HideIn(spot);
    }
}
